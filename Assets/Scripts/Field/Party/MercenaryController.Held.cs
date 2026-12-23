using UnityEngine;

namespace Mage
{
    // 잡힘: 몬스터에게 잡혀 있는 동안은 길찾기를 끄고 그 몬스터의 한 자리를 따라다니며 아무것도 못 함. 풀려나면 그 자리에서 다시 움직임
    public sealed partial class MercenaryController
    {
        #region OnHeldChanged - 잡히거나 풀려남 (몸 알림): 길찾기와 콜라이더를 끄고 켬 (하늘에서 풀려났으면 땅에 닿은 다음에 걸음). 하던 싸움과 밀려남은 잊음
        /// <param name="unit">이 용병의 몸</param>
        void OnHeldChanged(FieldUnitController unit)
        {
            _collider.enabled = !unit.IsHeld;
            if (unit.IsHeld) LeaveGround();
            else if (!StartFall()) StandUp();
            _push = Vector3.zero;
            _foe = null;
            _settled = false;
            _repath = 0f;
        }
        #endregion

        #region LateUpdate - 잡혀 있으면 그 자리를 따라감 (몬스터가 움직인 다음이라 뒤처지지 않음)
        void LateUpdate()
        {
            if (_unit.IsHeld) transform.position = _unit.Seat.position;
        }
        #endregion
    }
}
