using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    // 펜·획: 마우스 이동량으로 펜 옮기기, 좌클릭으로 획 긋기·떼기, 칸 좌표로 바꾸기
    public sealed partial class SpellDrawController
    {
        /// <summary>이보다 가까운 점은 안 넣음 (마법진 단위. 점 수를 줄이려고)</summary>
        const float MinPointGap = 1.5f;

        /// <summary>펜이 칸 가장자리에서 떨어져 있는 거리 (칸 단위)</summary>
        const float PenMargin = 8f;

        /// <summary>칸 모서리 월드 좌표 (펜 속도 계산에 다시 씀)</summary>
        readonly Vector3[] _corners = new Vector3[4];

        #region UpdatePen - 마우스 이동량으로 펜을 옮기고 칸(양피지) 안으로 자름. 선을 긋는 중이면 점을 더함
        void UpdatePen()
        {
            if (_lookAction == null) return;
            // 이번 프레임 펜 이동 (칸 단위)
            Vector2 delta = _lookAction.ReadValue<Vector2>() * (_penSpeed / _pixelsPerUnit);
            if (delta == Vector2.zero) return;
            _pen = ClampPen(_pen + delta);
            if (_view != null && _view.Pen != null) _view.Pen.anchoredPosition = _pen;
            if (_penDown) PenMove(ToCircle(_pen));
        }
        #endregion

        #region OnPenPressed - 좌클릭: 그리는 중이면 펜 자리에서 새 획
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnPenPressed(InputAction.CallbackContext context)
        {
            if (!_casting) return;
            _penDown = true;
            BeginStroke(ToCircle(_pen));
        }
        #endregion

        #region OnPenReleased - 좌클릭을 뗌: 그리던 획을 끝내고 그 칸을 판정
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnPenReleased(InputAction.CallbackContext context)
        {
            if (!_casting || !_penDown) return;
            _penDown = false;
            EndStroke();
        }
        #endregion

        #region ClampPen - 펜 자리를 칸 안으로 자름 (가장자리 여백)
        /// <param name="pen">펜 자리 (칸 좌표)</param>
        Vector2 ClampPen(Vector2 pen)
        {
            // 칸 크기
            Rect area = ((RectTransform)transform).rect;
            return new Vector2(
                Mathf.Clamp(pen.x, area.xMin + PenMargin, area.xMax - PenMargin),
                Mathf.Clamp(pen.y, area.yMin + PenMargin, area.yMax - PenMargin));
        }
        #endregion

        #region ToCircle - 칸 좌표를 마법진 단위로 (칸 가운데 0,0, 짧은 변의 반 = 반지름 198)
        /// <param name="local">칸 좌표</param>
        Vector2 ToCircle(Vector2 local)
        {
            // 칸 크기
            Rect area = ((RectTransform)transform).rect;
            // 칸 짧은 변의 반
            float half = Mathf.Min(area.width, area.height) * 0.5f;
            return half > 0f ? (local - area.center) * (MagicCircleLayoutCalculator.Radius / half) : Vector2.zero;
        }
        #endregion

        #region PixelsPerUnit - 이 칸의 화면 픽셀 폭 / 칸 단위 폭 (오버레이 캔버스면 배율, 아니면 카메라에 비친 크기)
        float PixelsPerUnit()
        {
            // 이 칸
            var rect = (RectTransform)transform;
            if (_canvas == null || rect.rect.width <= 0f) return 1f;
            // 월드 좌표를 화면에 옮길 카메라 (오버레이면 없음)
            Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            rect.GetWorldCorners(_corners);
            // 왼쪽 아래~오른쪽 아래 화면 픽셀 거리
            float pixels = Vector2.Distance(RectTransformUtility.WorldToScreenPoint(cam, _corners[0]), RectTransformUtility.WorldToScreenPoint(cam, _corners[3]));
            return pixels > 0.01f ? pixels / rect.rect.width : 1f;
        }
        #endregion

        #region BeginStroke - 새 획 시작 (앞 획은 끝냄)
        /// <param name="point">마법진 단위 점</param>
        void BeginStroke(Vector2 point)
        {
            EndStroke();
            _stroke = new List<Vector2> { point };
            RefreshInk();
        }
        #endregion

        #region PenMove - 그리는 중이면 점을 더함 (앞 점과 너무 가까우면 뺌)
        /// <param name="point">마법진 단위 점</param>
        void PenMove(Vector2 point)
        {
            if (_stroke == null) return;
            if ((point - _stroke[_stroke.Count - 1]).sqrMagnitude < MinPointGap * MinPointGap) return;
            _stroke.Add(point);
            RefreshInk();
        }
        #endregion

        #region EndStroke - 그리던 획을 끝냄: 점 2개 이상이면 그 획에 가장 가까운 칸에 넣고 판정
        void EndStroke()
        {
            if (_stroke == null) return;
            // 끝난 획 (점 2개 미만이면 버림)
            Vector2[] stroke = _stroke.Count >= 2 ? _stroke.ToArray() : null;
            _stroke = null;
            if (stroke != null)
            {
                _drew = true;
                JudgeStroke(stroke);
            }
            RefreshInk();
        }
        #endregion
    }
}
