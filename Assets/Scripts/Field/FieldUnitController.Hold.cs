using System;
using UnityEngine;

namespace Mage
{
    // 잡힘: 몬스터가 잡고 있는 동안 그 몬스터의 한 자리를 따라다니고, 몸속이라 아무도 못 겨누고 못 맞힘. 놓아주거나 이 몸이 쓰러지면 풀려남 (거미줄에 감겼으면 놓아준 자리에 묶인 채 남음). 따라다니기·못 움직이기·시전 취소는 움직임과 시전을 맡은 쪽이 HeldChanged를 받아서 함
    public sealed partial class FieldUnitController
    {
        /// <summary>잡은 몸 (안 잡혔으면 null. 거미줄에 감긴 채 혼자 남았을 때도 null)</summary>
        public FieldUnitController Holder { get; private set; }

        /// <summary>잡혀서 따라다닐 자리 (안 잡혔으면 null)</summary>
        public Transform Seat { get; private set; }

        /// <summary>잡혀 있는지</summary>
        public bool IsHeld => Seat != null;

        /// <summary>잡은 몬스터의 몸속에 있는지 (슬라임이 삼킴. 발에 매달렸거나 거미줄에 감긴 것은 아님)</summary>
        public bool IsSwallowed { get; private set; }

        /// <summary>잡히거나 풀려남 (이 몸)</summary>
        public event Action<FieldUnitController> HeldChanged;

        #region Hold - 살아 있고 안 잡혀 있으면(감긴 채 혼자 남은 것은 됨) 잡힘: 몸속에 숨기고 알린 다음 그 자리로 옮김 (알림을 받은 쪽이 길찾기나 몸통 충돌을 끈 뒤라야 옮겨짐). 잡혔으면 true
        /// <param name="holder">잡은 몸</param>
        /// <param name="seat">따라다닐 자리 (잡은 몸의 한 곳)</param>
        /// <param name="inside">몸속인지 (삼켜짐). 아니면 매달려 가는 것</param>
        public bool Hold(FieldUnitController holder, Transform seat, bool inside = true)
        {
            if (holder == null) throw new ArgumentNullException(nameof(holder));
            if (seat == null) throw new ArgumentNullException(nameof(seat));
            if (!IsAlive || (IsHeld && !(IsWebbed && Holder == null))) return false;
            Holder = holder;
            Seat = seat;
            IsSwallowed = inside;
            Cover = FieldCover.Inside;
            HeldChanged?.Invoke(this);
            transform.position = seat.position;
            return true;
        }
        #endregion

        #region Free - 풀려남: 그 자리에 놓인 다음 다시 드러나고 알림 (안 잡혀 있으면 아무 일 없음. 거미줄에 감겨 있으면 그 자리에 묶인 채 남음). 자리를 먼저 옮겨야 알림을 받은 쪽이 거기서 길찾기나 몸통 충돌을 켬
        /// <param name="at">놓일 자리 (발밑)</param>
        public void Free(Vector3 at)
        {
            if (Seat is null) return;
            transform.position = at;
            if (IsWebbed)
            {
                Rest();
                return;
            }
            Holder = null;
            Seat = null;
            IsSwallowed = false;
            Cover = FieldCover.Open;
            HeldChanged?.Invoke(this);
        }
        #endregion
    }
}
