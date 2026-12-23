using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>섬 만들기 창 - 섬 전체: 지형·나무·물을 새 씬에 깔고 저장. 길찾기 굽기와 섬 검사는 그 씬을 연 채로 따로 누름</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>섬 에셋을 두는 곳 (지형 장·바닥·물·나무 모양·길찾기)</summary>
        const string IslandRoot = "Assets/Scenes/Island";

        /// <summary>섬 씬</summary>
        const string IslandScene = IslandRoot + "/Island.unity";

        /// <summary>섬에서 나무가 가장 많이 보이는 자리 (동쪽, 북쪽 m)와 보는 쪽 (북쪽에서 시계 방향으로 잰 도). 프레임을 재려고 카메라를 여기 세움</summary>
        const float ThickX = 1568f, ThickZ = 2272f, ThickTurn = 157.5f;

        #region DrawIsland - 섬 전체 버튼 (굽기와 검사는 섬 씬이 열려 있을 때만)
        void DrawIsland()
        {
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || _bake != null))
            {
                if (GUILayout.Button("섬 깔기 (새 씬)"))
                    Run("섬 깔기", LayIsland);
                using (new EditorGUI.DisabledScope(SceneManager.GetActiveScene().path != IslandScene))
                {
                    if (GUILayout.Button("길찾기 굽기 (열린 섬 씬)"))
                        Run("길찾기 준비", () => BakePath(Plan.tiles, IslandRoot));
                    if (GUILayout.Button("섬 검사 (열린 섬 씬)"))
                        Run("섬 검사", CheckIsland);
                }
            }
        }
        #endregion

        #region LayIsland - 새 씬에 지형·나무·물을 깔고 저장 (있던 섬 씬은 덮음. 지금 숲 씬은 안 건드림)
        void LayIsland()
        {
            Scene scene = BlankScene();
            EnsureFolder(IslandRoot);
            LayTiles(Plan.tiles, IslandRoot);
            LayWater(IslandRoot);
            PlaceEye(ThickX, ThickZ, ThickTurn);
            EditorSceneManager.SaveScene(scene, IslandScene);
        }
        #endregion
    }
}
