using System;

namespace Mage
{
    // 새고기: 떨어진 새나 박쥐 앞에서 F를 누르면 알림 (줍는 것은 새 하위 상태가 함)
    public sealed partial class InteractSubState
    {
        /// <summary>떨어진 새와 박쥐의 지점 id</summary>
        const string MeatId = "bird_meat";

        /// <summary>떨어진 새나 박쥐를 주우려 함 (그 지점. 숲 상태가 새 하위 상태에 이음)</summary>
        public event Action<InteractPointView> MeatPicked;
    }
}
