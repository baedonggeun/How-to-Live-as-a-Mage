using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Mage
{
    /// <summary>메모라이즈 칸 하나의 입력 (EventSystem): 좌클릭으로 끌어 다른 칸에 놓기, 우클릭. 알림만 내고 칸 줄(MemorizeBarController)이 받아 바꿀 수 있을 때만 메모라이즈 캡슐에 넣음</summary>
    public sealed class MemorizeSlotHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler
    {
        /// <summary>칸 번호 (칸 줄이 만들 때 넣음)</summary>
        public int Index { get; set; }

        /// <summary>좌클릭으로 끌기 시작 (칸 번호)</summary>
        public event Action<int> DragStarted;

        /// <summary>끌기 끝 (놓은 곳과 상관없이)</summary>
        public event Action DragEnded;

        /// <summary>다른 칸을 끌어다 이 칸에 놓음 (끈 칸 번호, 이 칸 번호)</summary>
        public event Action<int, int> Dropped;

        /// <summary>우클릭 (칸 번호)</summary>
        public event Action<int> RightClicked;

        #region OnBeginDrag - 좌클릭 끌기 시작 알림
        /// <param name="eventData">포인터 정보 (누른 버튼)</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) DragStarted?.Invoke(Index);
        }
        #endregion

        #region OnDrag - 끄는 중 (끌기와 놓기를 받으려면 있어야 함. 모습은 칸 줄이 흐림으로)
        /// <param name="eventData">포인터 정보 (안 씀)</param>
        public void OnDrag(PointerEventData eventData)
        {
        }
        #endregion

        #region OnEndDrag - 끌기 끝 알림
        /// <param name="eventData">포인터 정보 (안 씀)</param>
        public void OnEndDrag(PointerEventData eventData) => DragEnded?.Invoke();
        #endregion

        #region OnDrop - 다른 칸을 좌클릭으로 끌어다 이 칸에 놓음 (끈 칸이 메모라이즈 칸일 때만)
        /// <param name="eventData">포인터 정보 (끈 물체·누른 버튼)</param>
        public void OnDrop(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || eventData.pointerDrag == null) return;
            if (!eventData.pointerDrag.TryGetComponent(out MemorizeSlotHandler from) || from == this) return;
            Dropped?.Invoke(from.Index, Index);
        }
        #endregion

        #region OnPointerClick - 우클릭 알림
        /// <param name="eventData">포인터 정보 (누른 버튼)</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right) RightClicked?.Invoke(Index);
        }
        #endregion
    }
}
