using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>풀 (씬에 둠): 눈 둘레의 땅을 네모 칸으로 나눠 칸마다 같은 풀 면을 그림. 땅 높이와 바닥 칠은 셰이더(Mage/Grass)가 지형이 가진 그림에서 바로 읽어 풀이 날 땅에만 세움. 풀잎은 드문 차례로 줄 서 있어, 먼 칸은 면의 앞부분만 그려 가벼움. 풀 면은 들어올 때 만들어 지형 파일이 안 커짐</summary>
    public sealed partial class GrassController : MonoBehaviour
    {
        /// <summary>칸 하나의 너비 (m. 지형 장의 너비가 이것으로 나눠떨어져야 칸이 두 장에 안 걸침)</summary>
        const float CellSize = 16f;

        /// <summary>칸이 위아래로 보이는 높이 (m. 비탈에 걸친 칸이 화면 밖으로 잘못 빠지지 않게 넉넉히)</summary>
        const float CellHeight = 30f;

        /// <summary>풀 면을 앞에서부터 잘라 그리는 토막 수</summary>
        const int Steps = 12;

        /// <summary>멀어질수록 듬성해지는 빠르기 (1m마다. 셰이더도 이 값을 받아 같은 식을 씀)</summary>
        const float Thinning = 0.1f;

        /// <summary>숲 바닥과 늪에서 가장 빽빽한 몫 (풀밭 = 1. 셰이더의 값과 맞춤)</summary>
        const float WoodsCover = 0.4f, SwampCover = 0.35f;

        /// <summary>지형 높이 그림의 값에 곱하는 수 (유니티는 높이를 반으로 줄여 담음)</summary>
        const float HeightScale = 65535f / 32766f;

        /// <summary>셰이더 값: 지형 장의 남서쪽 구석(동쪽, 북쪽), 너비, 바닥 높이</summary>
        static readonly int PlaceId = Shader.PropertyToID("_GrassPlace");

        /// <summary>셰이더 값: 높이 그림의 값 1이 몇 m인지, 풀이 보이는 거리, 듬성해지는 빠르기</summary>
        static readonly int ScaleId = Shader.PropertyToID("_GrassScale");

        /// <summary>셰이더 값: 높이 그림, 바닥 칠 그림 둘</summary>
        static readonly int HeightId = Shader.PropertyToID("_GrassHeights"), PaintAId = Shader.PropertyToID("_GrassPaintA"), PaintBId = Shader.PropertyToID("_GrassPaintB");

        /// <summary>셰이더 값: 풀밭·숲 바닥·늪이 칠 그림의 어느 색 칸인지 (칠 그림 둘씩)</summary>
        static readonly int[] MaskIds = new[] { "_MeadowA", "_MeadowB", "_WoodsA", "_WoodsB", "_SwampA", "_SwampB" }.Select(Shader.PropertyToID).ToArray();

        /// <summary>플레이어 눈</summary>
        [SerializeField] Camera _eye;

        /// <summary>풀 재질 (Mage/Grass)</summary>
        [SerializeField] Material _material;

        /// <summary>풀이 빽빽한 바닥, 듬성한 바닥, 갈대가 나는 바닥</summary>
        [SerializeField] TerrainLayer _meadow, _woods, _swamp;

        /// <summary>눈앞 한 칸의 풀잎 수</summary>
        [SerializeField, Min(Steps)] int _blades = 26000;

        /// <summary>휘는 마디가 하나 더 있는 고운 잎을 쓰는 거리와 풀이 보이는 거리 (m)</summary>
        [SerializeField, Min(1f)] float _fineReach = 9f, _reach = 64f;

        /// <summary>지형 장 (장 너비로 나눈 번호로 찾음)</summary>
        readonly Dictionary<Vector2Int, TileEntry> _tiles = new();

        /// <summary>화면에 보이는지 가르는 면 여섯</summary>
        readonly Plane[] _planes = new Plane[6];

        /// <summary>지형 장 번호를 세는 구석(동쪽, 북쪽)과 장 너비 (m)</summary>
        Vector3 _corner;

        /// <summary>고운 잎과 먼 잎의 풀 면</summary>
        Mesh _fine, _plain;

        /// <summary>눈이 땅속(던전 안)인지 묻는 함수</summary>
        Func<bool> _isUnderground;

        /// <summary>지형 장 하나</summary>
        sealed class TileEntry
        {
            /// <summary>지형</summary>
            public Terrain Terrain;

            /// <summary>이 장의 셰이더 값 (처음 볼 때 만듦)</summary>
            public MaterialPropertyBlock Block;

            /// <summary>칸마다 가장 빽빽한 몫 (0~1. 풀이 안 나는 칸은 0. 줄은 남→북)</summary>
            public float[] Cover;

            /// <summary>한 줄의 칸 수</summary>
            public int Cells;

            /// <summary>이번 프레임에 그릴 칸: 고운 잎의 토막마다, 이어서 먼 잎의 토막마다</summary>
            public readonly List<Matrix4x4>[] Spots = Enumerable.Range(0, Steps * 2).Select(_ => new List<Matrix4x4>()).ToArray();
        }

        #region Init - 지형과 땅속인지 묻는 함수를 받고 풀 면을 만듦
        /// <param name="terrains">풀을 세울 지형 (크기가 모두 같음)</param>
        /// <param name="isUnderground">눈이 땅속(던전 안)인지 묻는 함수</param>
        public void Init(IReadOnlyList<Terrain> terrains, Func<bool> isUnderground)
        {
            if (terrains == null || terrains.Count == 0) throw new ArgumentException("지형이 없음", nameof(terrains));
            _isUnderground = isUnderground ?? throw new ArgumentNullException(nameof(isUnderground));
            // 번호를 세는 첫 장의 구석과 너비
            Vector3 first = terrains[0].transform.position;
            _corner = new Vector3(first.x, first.z, terrains[0].terrainData.size.x);
            foreach (Terrain terrain in terrains)
                _tiles[TileAt(terrain.transform.position.x + CellSize, terrain.transform.position.z + CellSize)] = new TileEntry { Terrain = terrain };
            _fine = MakeBlades(_blades, 2);
            _plain = MakeBlades(_blades, 1);
        }
        #endregion

        #region LateUpdate - 눈 둘레의 보이는 칸에 풀을 그림 (땅속이면 안 그림)
        void LateUpdate()
        {
            if (_fine == null || _isUnderground()) return;
            // 눈 자리와, 둘레로 살필 칸 수
            Vector3 eye = _eye.transform.position;
            int around = Mathf.CeilToInt(_reach / CellSize);
            GeometryUtility.CalculateFrustumPlanes(_eye, _planes);
            for (int z = -around; z <= around; z++)
            for (int x = -around; x <= around; x++)
                Place(new Vector3((Mathf.Floor(eye.x / CellSize) + x + 0.5f) * CellSize, 0f, (Mathf.Floor(eye.z / CellSize) + z + 0.5f) * CellSize), eye);
            foreach (TileEntry tile in _tiles.Values) Draw(tile, eye);
        }
        #endregion

        #region OnDestroy - 만든 풀 면을 지움
        void OnDestroy()
        {
            Destroy(_fine);
            Destroy(_plain);
        }
        #endregion

        #region Place - 칸 하나가 보이면 그릴 목록에 넣음
        /// <param name="middle">칸의 가운데</param>
        /// <param name="eye">눈 자리</param>
        void Place(Vector3 middle, Vector3 eye)
        {
            // 칸의 가장 가까운 자리까지의 거리
            float away = new Vector2(Mathf.Max(0f, Mathf.Abs(eye.x - middle.x) - CellSize / 2f), Mathf.Max(0f, Mathf.Abs(eye.z - middle.z) - CellSize / 2f)).magnitude;
            if (away >= _reach || !_tiles.TryGetValue(TileAt(middle.x, middle.z), out TileEntry tile)) return;
            if (tile.Block == null) Prepare(tile);
            // 칸의 번호와, 이 칸에 필요한 풀잎의 몫
            Vector3 corner = tile.Terrain.transform.position;
            int cellX = Mathf.FloorToInt(middle.x / CellSize), cellZ = Mathf.FloorToInt(middle.z / CellSize);
            float share = Share(away) * tile.Cover[Mathf.FloorToInt((middle.z - corner.z) / CellSize) * tile.Cells + Mathf.FloorToInt((middle.x - corner.x) / CellSize)];
            if (share <= 0f) return;
            middle.y = corner.y + tile.Terrain.SampleHeight(middle);
            if (!GeometryUtility.TestPlanesAABB(_planes, new Bounds(middle, new Vector3(CellSize, CellHeight, CellSize)))) return;
            // 같은 면이 되풀이되는 것이 안 보이게 칸마다 네 방향 중 하나로 돌림
            var turn = Quaternion.Euler(0f, Mathf.Abs(cellX * 73 + cellZ * 151) % 4 * 90f, 0f);
            tile.Spots[Mathf.Clamp(Mathf.CeilToInt(share * Steps), 1, Steps) - 1 + (away < _fineReach ? 0 : Steps)].Add(Matrix4x4.TRS(middle, turn, Vector3.one));
        }
        #endregion

        #region Share - 그 거리에서 남는 풀잎의 몫 (셰이더의 식과 같음)
        /// <param name="away">눈에서의 거리 (m)</param>
        float Share(float away) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(_reach * 0.7f, _reach, away)) / (1f + away * Thinning);
        #endregion

        #region TileAt - 그 자리가 든 지형 장의 번호
        /// <param name="x">동쪽 (m)</param>
        /// <param name="z">북쪽 (m)</param>
        Vector2Int TileAt(float x, float z) => new(Mathf.FloorToInt((x - _corner.x) / _corner.z), Mathf.FloorToInt((z - _corner.y) / _corner.z));
        #endregion

        #region Draw - 장 하나의 칸을 그리고 비움
        /// <param name="tile">지형 장</param>
        /// <param name="eye">눈 자리</param>
        void Draw(TileEntry tile, Vector3 eye)
        {
            for (int i = 0; i < tile.Spots.Length; i++)
            {
                if (tile.Spots[i].Count == 0) continue;
                var look = new RenderParams(_material)
                {
                    camera = _eye,
                    matProps = tile.Block,
                    worldBounds = new Bounds(eye, Vector3.one * (_reach * 2f + CellSize * 2f)),
                    receiveShadows = true,
                    shadowCastingMode = ShadowCastingMode.Off,
                };
                Graphics.RenderMeshInstanced(look, i < Steps ? _fine : _plain, i % Steps, tile.Spots[i]);
                tile.Spots[i].Clear();
            }
        }
        #endregion

        #region Prepare - 장 하나의 높이와 바닥 칠을 셰이더 값으로 만들고, 칸마다 가장 빽빽한 몫을 셈
        /// <param name="tile">지형 장</param>
        void Prepare(TileEntry tile)
        {
            TerrainData data = tile.Terrain.terrainData;
            Texture2D[] paints = data.alphamapTextures;
            Vector3 corner = tile.Terrain.transform.position;
            tile.Block = new MaterialPropertyBlock();
            tile.Block.SetVector(PlaceId, new Vector4(corner.x, corner.z, data.size.x, corner.y));
            tile.Block.SetVector(ScaleId, new Vector4(data.size.y * HeightScale, _reach, Thinning));
            tile.Block.SetTexture(HeightId, data.heightmapTexture);
            tile.Block.SetTexture(PaintAId, paints[0]);
            tile.Block.SetTexture(PaintBId, paints.Length > 1 ? paints[1] : Texture2D.blackTexture);
            tile.Cells = Mathf.RoundToInt(data.size.x / CellSize);
            tile.Cover = new float[tile.Cells * tile.Cells];
            // 바닥마다 칠 그림의 색 칸 (이 장에 없는 바닥이면 빈 칸)과 가장 빽빽한 몫
            (TerrainLayer kind, float cover)[] kinds = { (_meadow, 1f), (_woods, WoodsCover), (_swamp, SwampCover) };
            for (int i = 0; i < kinds.Length; i++)
            {
                int layer = Array.IndexOf(data.terrainLayers, kinds[i].kind);
                tile.Block.SetVector(MaskIds[i * 2], layer is >= 0 and < 4 ? Channel(layer) : Vector4.zero);
                tile.Block.SetVector(MaskIds[i * 2 + 1], layer is >= 4 and < 8 ? Channel(layer - 4) : Vector4.zero);
                if (layer >= 0) AddCover(tile, paints[layer / 4], layer % 4, kinds[i].cover);
            }

            static Vector4 Channel(int index) => new(index == 0 ? 1f : 0f, index == 1 ? 1f : 0f, index == 2 ? 1f : 0f, index == 3 ? 1f : 0f);
        }
        #endregion

        #region AddCover - 바닥 하나의 칠을 읽어 칸마다 가장 빽빽한 몫에 더함
        /// <param name="tile">지형 장</param>
        /// <param name="paint">그 바닥이 든 칠 그림</param>
        /// <param name="channel">색 칸 (0 = 빨강 ~ 3 = 투명도)</param>
        /// <param name="cover">그 바닥에서 가장 빽빽한 몫</param>
        static void AddCover(TileEntry tile, Texture2D paint, int channel, float cover)
        {
            NativeArray<Color32> pixels = paint.GetPixelData<Color32>(0);
            // 칸 하나에 드는 칠의 점 수. 이웃 점과 섞어 읽으므로 한 점씩 더 봄
            int size = paint.width, step = size / tile.Cells;
            for (int z = 0; z < tile.Cells; z++)
            for (int x = 0; x < tile.Cells; x++)
            {
                byte most = 0;
                for (int j = Mathf.Max(0, z * step - 1); j < Mathf.Min(size, (z + 1) * step + 1); j++)
                for (int i = Mathf.Max(0, x * step - 1); i < Mathf.Min(size, (x + 1) * step + 1); i++)
                    most = Math.Max(most, pixels[j * size + i][channel]);
                int cell = z * tile.Cells + x;
                tile.Cover[cell] = Mathf.Min(1f, tile.Cover[cell] + most / 255f * cover);
            }
        }
        #endregion

        #region MakeBlades - 칸 하나에 흩은 풀잎 면. 점 = (뿌리 자리, 잎에서의 높이 0~1), 방향 = (잎의 너비 쪽, 잎의 차례 0~1). 토막마다 앞에서부터 그만큼의 잎
        /// <param name="count">풀잎 수</param>
        /// <param name="bends">잎 하나를 위아래로 나눈 마디 수</param>
        static Mesh MakeBlades(int count, int bends)
        {
            // 늘 같은 자리
            var random = new System.Random(count);
            var points = new List<Vector3>();
            var sides = new List<Vector3>();
            var corners = new List<int>();
            for (int i = 0; i < count; i++)
            {
                // 뿌리 자리와 잎의 너비 쪽 (칸 안에서 고르게)
                float x = ((float)random.NextDouble() - 0.5f) * CellSize, z = ((float)random.NextDouble() - 0.5f) * CellSize, turn = (float)random.NextDouble() * Mathf.PI * 2f;
                var side = new Vector3(Mathf.Cos(turn), (i + 0.5f) / count, Mathf.Sin(turn));
                int start = points.Count;
                for (int b = 0; b <= bends; b++)
                {
                    points.Add(new Vector3(x, (float)b / bends, z));
                    sides.Add(side);
                    if (b == bends) break;
                    points.Add(new Vector3(x, (float)b / bends, z));
                    sides.Add(new Vector3(-side.x, side.y, -side.z));
                    int at = start + b * 2;
                    corners.AddRange(b < bends - 1 ? new[] { at, at + 1, at + 2, at + 1, at + 3, at + 2 } : new[] { at, at + 1, at + 2 });
                }
            }

            var mesh = new Mesh { name = "Grass", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetNormals(sides);
            // 토막마다 잎 번호를 따로 가짐 (한 줄을 나눠 쓰면 Unity가 경고함)
            mesh.subMeshCount = Steps;
            for (int i = 0; i < Steps; i++)
                mesh.SetTriangles(corners, 0, corners.Count / count * (count * (i + 1) / Steps), i, i == Steps - 1);
            mesh.UploadMeshData(true);
            return mesh;
        }
        #endregion
    }
}
