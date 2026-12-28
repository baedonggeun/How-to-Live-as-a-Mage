#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    /// <summary>지도 칸 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 지도에서 누른 섬 자리 (UIManager가 메뉴 지도에만 물음)</summary>
    public sealed partial class MapUIBinder
    {
        #region DebugClicked - 이번 프레임에 지도 그림을 왼쪽 클릭했으면 그 섬 자리 (높이는 0). 안 눌렀거나 지도가 안 보이면 null
        public Vector3? DebugClicked()
        {
            // 마우스 (없으면 못 누름)
            Mouse mouse = Mouse.current;
            if (_fog == null || _view == null || !isActiveAndEnabled || mouse == null || !mouse.leftButton.wasPressedThisFrame) return null;
            // 누른 화면 자리와 그림 칸 (캔버스가 화면에 바로 그려서 카메라는 없음)
            Vector2 screen = mouse.position.ReadValue();
            RectTransform image = _view.Image.rectTransform;
            if (!RectTransformUtility.RectangleContainsScreenPoint(image, screen, null)) return null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(image, screen, null, out Vector2 local);
            // 그림 칸 안 자리 → 지역 비율 (그림이 보이는 범위 안) → 섬 자리 (x·z)
            Vector2 normalized = Rect.NormalizedToPoint(_view.Image.uvRect, Rect.PointToNormalized(image.rect, local));
            Vector2 ground = Rect.NormalizedToPoint(_fog.Area, normalized);
            return new Vector3(ground.x, 0f, ground.y);
        }
        #endregion
    }
}
#endif
