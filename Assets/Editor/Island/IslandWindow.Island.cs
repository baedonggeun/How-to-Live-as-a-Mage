using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>섬 만들기 창 - 섬 전체: 섬 씬에 지형·나무·물·바위·자원·땅 지도를 깔고 저장. 다시 깔아도 씬에 있는 게임 오브젝트(정문·적 자리·하늘·화면)는 그대로. 길찾기 굽기와 섬 검사는 그 씬을 연 채로 따로 누름</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>섬 에셋을 두는 곳 (지형 장·바닥·물·나무 모양·땅 지도·길찾기)</summary>
        const string IslandRoot = "Assets/Scenes/Island";

        /// <summary>섬 씬 (현장)</summary>
        const string IslandScene = "Assets/Scenes/Island.unity";

        /// <summary>깐 것(지형·물)을 담는 씬 뿌리 이름. 다시 깔 때 이것만 지우고 새로 만듦</summary>
        const string LandName = "Land";

        /// <summary>오르막에서 느려지는 땅 (도면 이름)</summary>
        const string MountainLand = "하늘섬 산";

        #region DrawIsland - 섬 전체 버튼 (자리 맞추기·굽기·검사는 섬 씬이 열려 있을 때만)
        void DrawIsland()
        {
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || _bake != null))
            {
                if (GUILayout.Button("섬 깔기 (섬 씬을 열고 지형·물·땅 지도를 새로 깖)"))
                    Run("섬 깔기", LayIsland);
                using (new EditorGUI.DisabledScope(SceneManager.GetActiveScene().path != IslandScene))
                {
                    if (GUILayout.Button("바뀐 장만 다시 깔기 (도면 파일과 높이나 나무 수가 다른 지형 장만. 다음에 겉모습·자리 맞추기·변이한 지역 재기·길찾기 굽기)"))
                        Run("바뀐 장 깔기", RelayTiles);
                    if (GUILayout.Button("겉모습 다시 (지형은 두고 바닥 재질·물·바위·자원만. 바위가 바뀌면 길찾기도 다시)"))
                        Run("겉모습", DressIsland);
                    if (GUILayout.Button("자원만 다시 놓기 (묶음 프리팹만 바뀜. 길찾기는 안 구워도 됨)"))
                        Run("자원", LayResources);
                    if (GUILayout.Button("자리 맞추기 (적 자리·차원문 후보를 도면 자리의 땅 위로)"))
                        Run("자리 맞추기", AlignSites);
                    if (GUILayout.Button("변이한 지역 재기 (열린 섬 씬. 땅을 고친 다음에 누르면 차원문 둘레의 땅 색, 안팎, 생태계가 같이 바뀜)"))
                        Run("변이한 지역 재기", SaveAreas);
                    if (GUILayout.Button("길찾기 굽기 (열린 섬 씬)"))
                        Run("길찾기 준비", () => BakePath(Plan.tiles, IslandRoot));
                    if (GUILayout.Button("새 자리 다시 놓기 (묶음 프리팹만 바뀜. 걸어서 닿는 데에 놓으니 길찾기를 구운 다음에)"))
                        Run("새 자리", LayBirds);
                    if (GUILayout.Button("섬 검사 (열린 섬 씬)"))
                        Run("섬 검사", CheckIsland);
                    if (GUILayout.Button("볼거리 재기 (열린 섬 씬. 걸을 때 새 볼거리까지의 시간, 높은 데서 보이는 수, 땅 사이)"))
                        Run("볼거리 재기", CheckSights);
                }
            }
        }
        #endregion

        #region LayIsland - 섬 씬(없으면 새 씬)에서 앞서 깐 것을 지우고 지형·나무·물·바위·자원·땅 지도를 다시 깔고 저장. 높이가 바뀌었으면 자리 맞추기, 변이한 지역 재기, 길찾기 굽기를 다시 함
        void LayIsland()
        {
            CheckSaved();
            EnsureFolder(IslandRoot);
            // 섬 씬
            Scene scene = File.Exists(IslandScene) ? EditorSceneManager.OpenScene(IslandScene) : BlankScene();
            foreach (GameObject old in scene.GetRootGameObjects().Where(o => o.name == LandName))
                DestroyImmediate(old);
            LayMap();
            // 깐 것을 담을 뿌리
            Transform land = new GameObject(LandName).transform;
            Gather(land, () =>
            {
                LayTiles(Plan.tiles, IslandRoot);
                LayWater(IslandRoot);
                LayRocks(IslandRoot);
            });
            LayResources();
            EditorSceneManager.SaveScene(scene, IslandScene);
        }
        #endregion

        #region RelayTiles - 열린 섬 씬에서 도면 파일과 높이나 나무 수가 다른 지형 장만 지우고 다시 깖
        void RelayTiles()
        {
            CheckSaved();
            // 씬의 지형: 이름 → 지형
            Dictionary<string, Terrain> laid = Terrain.activeTerrains.ToDictionary(t => t.name, StringComparer.Ordinal);
            // 장마다의 나무
            ILookup<TileEntry, TreeInstance> trees = ReadTrees();
            TileEntry[] changed = Plan.tiles.Where(t => laid[TileName(t.x, t.z)].terrainData is var data && (data.treeInstanceCount != trees[t].Count() || Differs(data, ReadHeights(t)))).ToArray();
            Note($"달라진 장: {(changed.Length == 0 ? "없음" : string.Join(", ", changed.Select(t => TileName(t.x, t.z))))}");
            if (changed.Length == 0)
                return;

            // 깐 것을 담은 뿌리
            Transform land = laid.Values.First().transform.parent;
            foreach (TileEntry tile in changed)
                DestroyImmediate(laid[TileName(tile.x, tile.z)].gameObject);
            LayMap();
            Gather(land, () => LayTiles(changed, IslandRoot));
            EditorSceneManager.SaveScene(land.gameObject.scene);

            // 높이가 10cm 넘게 다른 점이 있는지
            bool Differs(TerrainData data, float[,] heights)
            {
                float[,] now = data.GetHeights(0, 0, Plan.res, Plan.res);
                for (int z = 0; z < Plan.res; z++)
                for (int x = 0; x < Plan.res; x++)
                    if (Mathf.Abs(now[z, x] - heights[z, x]) * Plan.rangeY > 0.1f)
                        return true;
                return false;
            }
        }
        #endregion

        #region DressIsland - 지형은 그대로 두고 바닥 재질, 물, 바위, 자원만 다시 깔고 저장
        void DressIsland()
        {
            Scene scene = SceneManager.GetActiveScene();
            // 깐 것을 담은 뿌리
            Transform land = scene.GetRootGameObjects().First(o => o.name == LandName).transform;
            foreach (Transform old in land.Cast<Transform>().Where(t => t.GetComponent<Terrain>() == null).ToArray())
                DestroyImmediate(old.gameObject);
            Material ground = EnsureGroundMaterial(IslandRoot);
            foreach (Terrain terrain in land.GetComponentsInChildren<Terrain>())
            {
                terrain.materialTemplate = ground;
                terrain.basemapDistance = LayerReach;
            }

            Gather(land, () =>
            {
                LayWater(IslandRoot);
                LayRocks(IslandRoot);
            });
            LayResources();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        #endregion

        #region Gather - 일을 하면서 씬 뿌리에 새로 놓인 것을 한 뿌리 밑으로 모음
        /// <param name="land">모을 뿌리</param>
        /// <param name="lay">놓는 일</param>
        static void Gather(Transform land, Action lay)
        {
            // 전부터 있던 것 (게임 오브젝트)
            GameObject[] kept = land.gameObject.scene.GetRootGameObjects();
            lay();
            foreach (GameObject laid in land.gameObject.scene.GetRootGameObjects().Except(kept))
                laid.transform.SetParent(land, true);
        }
        #endregion

        #region LayMap - 땅 지도 데이터를 만듦 (칸 파일은 도면 파일 그대로. 있던 에셋은 값만 바꿔 씬 연결이 안 끊김)
        void LayMap()
        {
            // 칸 파일과 지도 데이터를 두는 곳
            string cells = IslandRoot + "/LandCells.bytes", path = IslandRoot + "/LandMap.asset";
            File.Copy(Path.Combine(_folder, "ground.bytes"), cells, true);
            AssetDatabase.ImportAsset(cells);
            // 지도 데이터
            var map = AssetDatabase.LoadAssetAtPath<LandMapSO>(path);
            if (map == null)
            {
                map = CreateInstance<LandMapSO>();
                AssetDatabase.CreateAsset(map, path);
            }

            map.Fill(AssetDatabase.LoadAssetAtPath<TextAsset>(cells), GroundCell,
                new Rect(Plan.originX, Plan.originZ, Plan.cols * Plan.tile, Plan.rows * Plan.tile),
                Plan.lands.Select(l => l.region).ToArray(), Array.FindIndex(Plan.lands, l => l.name == MountainLand), Plan.lands.Select(l => l.name).ToArray());
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssetIfDirty(map);
        }
        #endregion
    }
}
