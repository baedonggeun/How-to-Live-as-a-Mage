using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>섬 만들기 창 - 섬 전체: 섬 씬에 지형·나무·물·땅 지도를 깔고 저장. 다시 깔아도 씬에 있는 게임 오브젝트(정문·적 자리·하늘·화면)는 그대로. 길찾기 굽기와 섬 검사는 그 씬을 연 채로 따로 누름</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>섬 에셋을 두는 곳 (지형 장·바닥·물·나무 모양·땅 지도·길찾기)</summary>
        const string IslandRoot = "Assets/Scenes/Island";

        /// <summary>섬 씬 (현장)</summary>
        const string IslandScene = IslandRoot + "/Island.unity";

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
                    if (GUILayout.Button("자리 맞추기 (적 자리·차원문 후보를 도면 자리의 땅 위로)"))
                        Run("자리 맞추기", AlignSites);
                    if (GUILayout.Button("길찾기 굽기 (열린 섬 씬)"))
                        Run("길찾기 준비", () => BakePath(Plan.tiles, IslandRoot));
                    if (GUILayout.Button("섬 검사 (열린 섬 씬)"))
                        Run("섬 검사", CheckIsland);
                }
            }
        }
        #endregion

        #region LayIsland - 섬 씬(없으면 새 씬)에서 앞서 깐 것을 지우고 지형·나무·물·땅 지도를 다시 깔고 저장. 높이가 바뀌었으면 자리 맞추기와 길찾기 굽기를 다시 함
        void LayIsland()
        {
            CheckSaved();
            EnsureFolder(IslandRoot);
            // 섬 씬
            Scene scene = File.Exists(IslandScene) ? EditorSceneManager.OpenScene(IslandScene) : BlankScene();
            foreach (GameObject old in scene.GetRootGameObjects().Where(o => o.name == LandName))
                DestroyImmediate(old);
            // 깔기 전부터 있던 것 (게임 오브젝트)
            GameObject[] kept = scene.GetRootGameObjects();
            LayTiles(Plan.tiles, IslandRoot);
            LayWater(IslandRoot);
            LayMap();
            // 깐 것을 담을 뿌리
            Transform land = new GameObject(LandName).transform;
            foreach (GameObject laid in scene.GetRootGameObjects().Except(kept).Where(o => o.transform != land))
                laid.transform.SetParent(land, true);
            EditorSceneManager.SaveScene(scene, IslandScene);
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
