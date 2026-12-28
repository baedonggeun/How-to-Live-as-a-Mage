#if UNITY_EDITOR
using UnityEngine;

namespace Mage
{
    /// <summary>공용 UI 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 메뉴 창 지도 탭에서 누른 섬 자리, 메뉴 창 닫기 (숲 상태의 '지도 눌러 이동'이 씀)</summary>
    public sealed partial class UIManager
    {
        #region DebugMapClicked - 이번 프레임에 메뉴 창 지도 탭의 지도를 왼쪽 클릭했으면 그 섬 자리 (높이는 0). 안 눌렀으면 null
        public Vector3? DebugMapClicked() => _menuMap != null ? _menuMap.DebugClicked() : null;
        #endregion

        #region DebugHideGameMenu - 메뉴 창을 닫고 게임을 다시 돌림 (닫기 버튼과 같은 길)
        public void DebugHideGameMenu() => HideGameMenu();
        #endregion
    }
}
#endif
