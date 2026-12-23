using UnityEngine;

namespace Mage
{
    // 잡힘: 몬스터에게 잡혀 있는 동안은 그 몬스터의 한 자리를 따라다니고, 걷기·달리기·점프·앉기를 못 함 (시점은 됨). 언제 잡히고 풀려나는지는 몸(FieldUnitController.Hold.cs)이 정하고 현장 시전 하위 상태가 이음
    public sealed partial class PlayerController
    {
        /// <summary>잡힌 자리로 끌려 들어가는 속도 (m/s)</summary>
        const float PullSpeed = 8f;

        /// <summary>따라다닐 자리 (안 잡혔으면 null)</summary>
        Transform _seat;

        /// <summary>그 자리까지 아직 덜 끌려간 만큼 (자리에서 본 위치, m. 한 번에 옮기면 화면이 튐)</summary>
        Vector3 _pull;

        #region Ride - 그 자리를 따라다니기 시작하거나(몸통 충돌은 꺼짐, 지금 선 곳에서 끌려 들어감) 끝냄. 떨어지던 속도·밀려남·미끄러짐은 지움
        /// <param name="seat">따라다닐 자리 (풀려났으면 null)</param>
        public void Ride(Transform seat)
        {
            _seat = seat;
            _pull = seat == null ? Vector3.zero : transform.position - seat.position;
            _body.enabled = seat == null;
            _fallSpeed = 0f;
            _push = Vector3.zero;
            _airborne = false;
            StopSlide();
        }
        #endregion

        #region Sit - 잡혀 있는 한 프레임: 스태미나와 머리 높이만 흐름
        /// <param name="dt">프레임 시간 (초)</param>
        void Sit(float dt)
        {
            IsCrouching = false;
            IsSprinting = false;
            UpdateStamina(dt);
            UpdateEye(dt);
        }
        #endregion

        #region LateUpdate - 잡혀 있으면 그 자리를 따라감 (몬스터가 움직인 다음이라 뒤처지지 않음)
        void LateUpdate()
        {
            if (_seat == null) return;
            _pull = Vector3.MoveTowards(_pull, Vector3.zero, PullSpeed * Time.deltaTime);
            transform.position = _seat.position + _pull;
        }
        #endregion
    }
}
