using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>섬 만들기 창 - 지형 장: 높이와 바닥 칠</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>이만큼도 안 쓰는 바닥은 그 장에서 뺌 (바닥 네 가지마다 칠 그림 한 장과 그리기 한 번이 더 듦)</summary>
        const float LayerShare = 0.003f;

        /// <summary>바닥 무늬 한 장이 덮는 너비 (m)</summary>
        const float LayerTiling = 6f;

        /// <summary>바닥 색 (도면 칠 파일의 차례: 풀, 숲 바닥, 바위, 모래, 진흙, 눈, 화산재, 달궈진 땅). 진짜 그림을 넣기 전까지 씀</summary>
        static readonly Color32[] LayerColors =
        {
            new(112, 140, 72, 255), new(82, 92, 54, 255), new(128, 122, 114, 255), new(196, 182, 142, 255),
            new(84, 74, 54, 255), new(232, 236, 242, 255), new(76, 70, 68, 255), new(206, 84, 34, 255),
        };

        #region LayTile - 지형 한 장을 에셋과 씬에 만듦 (나무와 먼 숲 덩어리까지)
        /// <param name="tile">장 번호</param>
        /// <param name="root">에셋을 둘 곳</param>
        /// <param name="layers">바닥 여덟 가지</param>
        /// <param name="kinds">나무 종류</param>
        /// <param name="trees">이 장의 나무</param>
        void LayTile(TileEntry tile, string root, TerrainLayer[] layers, TreePrototype[] kinds, TreeInstance[] trees)
        {
            // 지형 데이터 (칸 수를 먼저 정한 뒤에 크기를 넣어야 크기가 안 바뀜)
            var data = new TerrainData { heightmapResolution = Plan.res, alphamapResolution = Plan.paint, baseMapResolution = 256 };
            data.size = new Vector3(Plan.tile, Plan.rangeY, Plan.tile);
            // 칠 그림이 에셋 안에 같이 저장되게, 칠하기 전에 에셋부터 만듦
            Replace(data, $"{root}/{TileName(tile.x, tile.z)}.asset");
            data.SetHeights(0, 0, ReadHeights(tile));
            Paint(data, tile, layers);
            data.treePrototypes = kinds;
            data.RefreshPrototypes();
            data.SetTreeInstances(trees, true);

            // 씬에 놓는 지형
            Terrain terrain = Terrain.CreateTerrainGameObject(data).GetComponent<Terrain>();
            terrain.name = TileName(tile.x, tile.z);
            terrain.transform.position = new Vector3(Plan.originX + tile.x * Plan.tile, Plan.minY, Plan.originZ + tile.z * Plan.tile);
            terrain.materialTemplate = GraphicsSettings.currentRenderPipeline.defaultTerrainMaterial;
            terrain.allowAutoConnect = true;
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 6f;
            terrain.basemapDistance = 600f;
            // 나무가 꺼지는 거리는 나무 프리팹(LODGroup)이 정함. 여기는 그보다 넉넉하게
            terrain.treeDistance = 1000f;
            terrain.treeBillboardDistance = 1000f;
            terrain.treeMaximumFullLODCount = 10000;
            LayForest(terrain, root);
            // 바로 파일에 씀 (깐 뒤에 파일 크기를 잼)
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
        }
        #endregion

        #region TileName - 지형 장의 에셋·오브젝트 이름
        /// <param name="x">서쪽부터 센 번호</param>
        /// <param name="z">남쪽부터 센 번호</param>
        static string TileName(int x, int z) => $"Terrain_{x}_{z}";
        #endregion

        #region ReadHeights - 높이 파일 한 장 (줄은 남→북, 칸은 서→동)
        /// <param name="tile">장 번호</param>
        float[,] ReadHeights(TileEntry tile)
        {
            // 파일 내용 (16비트, 작은 자리부터)
            byte[] raw = File.ReadAllBytes(Path.Combine(_folder, "heights", $"{tile.x}_{tile.z}.raw"));
            // 한 줄의 점 수
            int res = Plan.res;
            if (raw.Length != res * res * 2)
                throw new InvalidDataException($"높이 파일 크기가 다름: {tile.x}_{tile.z}");

            // 0~1로 바꾼 높이 ([북쪽, 동쪽])
            var heights = new float[res, res];
            for (int z = 0, p = 0; z < res; z++)
            for (int x = 0; x < res; x++, p += 2)
                heights[z, x] = (raw[p] | raw[p + 1] << 8) / 65535f;
            return heights;
        }
        #endregion

        #region Paint - 바닥 칠 한 장. 거의 안 쓰는 바닥은 빼고 나머지를 다시 1로 맞춤
        /// <param name="data">칠할 지형</param>
        /// <param name="tile">장 번호</param>
        /// <param name="layers">바닥 여덟 가지</param>
        void Paint(TerrainData data, TileEntry tile, TerrainLayer[] layers)
        {
            // 칠 파일 (칸마다 바닥 여덟 가지의 비율, 더하면 255)
            byte[] raw = File.ReadAllBytes(Path.Combine(_folder, "paint", $"{tile.x}_{tile.z}.raw"));
            // 한 줄의 칸 수
            int n = Plan.paint;
            // 바닥마다 칠한 양
            var total = new long[layers.Length];
            for (int i = 0; i < raw.Length; i++)
                total[i % layers.Length] += raw[i];

            // 이 장에서 쓰는 바닥 번호
            int[] used = Enumerable.Range(0, layers.Length).Where(i => total[i] > LayerShare * 255f * n * n).ToArray();
            // 칠 ([북쪽, 동쪽, 쓰는 바닥])
            var map = new float[n, n, used.Length];
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                // 이 칸의 첫 값 자리
                int cell = (z * n + x) * layers.Length;
                // 남긴 바닥의 합 (뺀 바닥 몫을 나눠 줌)
                float sum = 0f;
                foreach (int layer in used)
                    sum += raw[cell + layer];
                for (int i = 0; i < used.Length; i++)
                    map[z, x, i] = sum > 0f ? raw[cell + used[i]] / sum : i == 0 ? 1f : 0f;
            }

            data.terrainLayers = Array.ConvertAll(used, i => layers[i]);
            data.SetAlphamaps(0, 0, map);
        }
        #endregion

        #region EnsureLayers - 바닥 여덟 가지 에셋 (있으면 그대로 씀: 나중에 진짜 그림으로 바꿔도 안 덮음)
        /// <param name="root">에셋을 둘 곳</param>
        TerrainLayer[] EnsureLayers(string root)
        {
            var layers = new TerrainLayer[LayerColors.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                // 바닥 에셋 자리
                string path = $"{root}/Ground_{i}.terrainlayer";
                layers[i] = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
                if (layers[i] != null)
                    continue;

                // 얼룩만 있는 작은 무늬 (걸을 때 움직임이 느껴지게)
                Texture2D texture = Replace(MakeGrain(LayerColors[i], i), $"{root}/Ground_{i}_Color.asset");
                // 매끈함은 그림의 투명도 말고 정한 값(0)을 씀 (기본값대로 두면 투명도 1을 읽어 땅이 거울처럼 번들거림)
                layers[i] = Replace(new TerrainLayer { diffuseTexture = texture, tileSize = Vector2.one * LayerTiling, smoothness = 0f, smoothnessSource = TerrainLayerSmoothnessSource.Constant }, path);
            }

            return layers;
        }
        #endregion

        #region MakeGrain - 한 가지 색에 얼룩을 섞은 무늬 (이어 붙여도 금이 안 보임)
        /// <param name="color">바탕색</param>
        /// <param name="seed">얼룩 씨앗</param>
        static Texture2D MakeGrain(Color32 color, int seed)
        {
            // 무늬 한 변의 점 수
            const int size = 64;
            // 얼룩을 정하는 격자 한 변의 칸 수
            const int grid = 8;
            // 얼룩 뽑기
            var random = new System.Random(seed);
            // 격자마다의 밝기
            float[] tone = Enumerable.Range(0, grid * grid).Select(_ => (float)random.NextDouble()).ToArray();
            // 점 색
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // 격자 자리와 그 안에서의 자리
                float u = (float)x / size * grid, v = (float)y / size * grid;
                int i = (int)u, j = (int)v;
                // 가로로 섞은 두 줄의 밝기
                float low = Mathf.SmoothStep(tone[j * grid + i], tone[j * grid + (i + 1) % grid], u - i);
                float high = Mathf.SmoothStep(tone[(j + 1) % grid * grid + i], tone[(j + 1) % grid * grid + (i + 1) % grid], u - i);
                // 밝기 배수 (0.82~1.18, 점마다 조금 더 흔듦)
                float scale = 0.82f + 0.3f * Mathf.SmoothStep(low, high, v - j) + 0.06f * (float)random.NextDouble();
                pixels[y * size + x] = (Color)color * new Color(scale, scale, scale, 1f);
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return texture;
        }
        #endregion
    }
}
