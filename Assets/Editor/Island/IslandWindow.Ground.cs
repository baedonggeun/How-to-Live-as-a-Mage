using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 지형 장: 높이와 바닥 칠</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>이만큼도 안 쓰는 바닥은 그 장에서 뺌 (바닥 네 가지마다 칠 그림 한 장과 그리기 한 번이 더 듦)</summary>
        const float LayerShare = 0.003f;

        /// <summary>바닥 무늬 한 장이 덮는 너비 (m)</summary>
        const float LayerTiling = 4f;

        /// <summary>여기부터는 바닥을 뭉쳐 둔 그림 한 장으로 그림 (m)</summary>
        const float LayerReach = 300f;

        /// <summary>바위 바닥의 번호 (LayerColors 차례)</summary>
        const int RockLayer = 2;

        /// <summary>분화구에서 여기까지는 바위가 검고, 그 밖으로 가며 옅어짐 (m)</summary>
        const float BurntNear = 900f, BurntFar = 1500f;

        /// <summary>바닥 바탕색 (도면 칠 파일의 차례: 풀, 숲 바닥, 바위, 모래, 진흙, 눈, 화산재, 달궈진 땅)</summary>
        static readonly Color32[] LayerColors =
        {
            new(112, 140, 72, 255), new(82, 92, 54, 255), new(128, 122, 114, 255), new(196, 182, 142, 255),
            new(84, 74, 54, 255), new(232, 236, 242, 255), new(76, 70, 68, 255), new(206, 84, 34, 255),
        };

        /// <summary>바닥마다 매끈한 정도 (진흙은 젖어 번들거리고 눈은 조금)</summary>
        static readonly float[] LayerShines = { 0f, 0f, 0.12f, 0.05f, 0.55f, 0.3f, 0.05f, 0.1f };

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
            terrain.materialTemplate = EnsureGroundMaterial(root);
            terrain.allowAutoConnect = true;
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 6f;
            terrain.basemapDistance = LayerReach;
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

        #region EnsureLayers - 바닥 여덟 가지 에셋. 결 그림이 아직 없는 바닥만 그려 넣음 (나중에 진짜 그림으로 바꿔도 안 덮음)
        /// <param name="root">에셋을 둘 곳</param>
        static TerrainLayer[] EnsureLayers(string root)
        {
            var layers = new TerrainLayer[LayerColors.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                // 바닥 에셋 자리
                string path = $"{root}/Ground_{i}.terrainlayer";
                layers[i] = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
                if (layers[i] == null)
                    layers[i] = Replace(new TerrainLayer(), path);
                if (layers[i].normalMapTexture != null)
                    continue;

                // 코드로 그린 그림
                PictureEntry picture = DrawGround(i);
                layers[i].diffuseTexture = SavePicture(picture.Colors, $"{root}/Ground_{i}_Color.png", TextureImporterType.Default, true);
                layers[i].normalMapTexture = SavePicture(picture.Bumps(LayerBumps[i]), $"{root}/Ground_{i}_Normal.png", TextureImporterType.NormalMap, false);
                layers[i].tileSize = Vector2.one * LayerTiling;
                // 매끈함은 그림의 투명도(높이) 말고 정한 값을 씀
                layers[i].smoothnessSource = TerrainLayerSmoothnessSource.Constant;
                layers[i].smoothness = LayerShines[i];
                EditorUtility.SetDirty(layers[i]);
                AssetDatabase.SaveAssetIfDirty(layers[i]);
            }

            return layers;
        }
        #endregion

        #region EnsureGroundMaterial - 모든 지형 장이 같이 쓰는 재질 (있으면 그대로 씀)
        /// <param name="root">에셋을 둘 곳</param>
        Material EnsureGroundMaterial(string root)
        {
            // 가파른 데에 드러나는 바위
            TerrainLayer rock = EnsureLayers(root)[RockLayer];
            return EnsureMaterial(root, "Ground", "Mage/Ground", material =>
            {
                material.enableInstancing = true;
                DressRock(material, root, rock);
            });
        }
        #endregion

        #region DressRock - 재질에 바위 무늬와 화산 자리를 넣음 (지형과 큰 바위가 같이 씀)
        /// <param name="material">재질</param>
        /// <param name="root">에셋을 둘 곳</param>
        /// <param name="rock">바위 바닥</param>
        void DressRock(Material material, string root, TerrainLayer rock)
        {
            material.SetTexture("_NoiseTex", EnsureNoise(root));
            material.SetTexture("_RockTex", rock.diffuseTexture);
            material.SetTexture("_RockNormal", rock.normalMapTexture);
            // 화산 가운데 = 분화구 용암의 가운데
            Vector2 crater = CraterMiddle();
            material.SetVector("_Volcano", new Vector4(crater.x, crater.y, BurntNear, BurntFar));
        }
        #endregion
    }
}
