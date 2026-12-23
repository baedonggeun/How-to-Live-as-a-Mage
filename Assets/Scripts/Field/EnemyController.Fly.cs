using UnityEngine;

namespace Mage
{
    // 날기: 길찾기 바닥을 떠나 하늘을 곧게 날아다니고, 떨어져서 땅에 섬 (기믹이 시킴)
    public sealed partial class EnemyController
    {
        /// <summary>떨어지며 빨라지는 정도 (m/s², 마법사가 떨어지는 것과 같음)</summary>
        const float DropGravity = 20f;

        /// <summary>떨어지는 속도 (m/s)</summary>
        float _dropSpeed;

        /// <summary>하늘에 떠 있는지</summary>
        public bool IsAloft { get; private set; }

        /// <summary>나무 위에 숨어서 기다리는 중인지</summary>
        public bool IsPerched => IsAloft && _unit.Cover == FieldCover.Unnoticed;

        /// <summary>땅에 내려선 지 지난 시간 (초). 태어난 다음 아직 안 날았으면 아주 오래된 것으로 침</summary>
        public float GroundedSeconds { get; private set; } = float.MaxValue;

        #region Fly - 그 곳으로 곧게 날아감 (상태 이상 이동 빠르기를 곱함). 가는 쪽을 봄. 닿았으면 true
        /// <param name="point">갈 곳 (하늘)</param>
        /// <param name="speed">속도 (m/s)</param>
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public bool Fly(Vector3 point, float speed, float dt)
        {
            IsAloft = true;
            _dropSpeed = 0f;
            return Slip(point, speed, dt);
        }
        #endregion

        #region Pounce - 그 사람 위로 덮침 (땅에 설 때는 Drop을 씀). 가는 동안은 콜라이더를 꺼서, 걷는 사람을 앞으로 밀어내지 않음. 닿았으면 true
        /// <param name="point">덮칠 곳</param>
        /// <param name="speed">속도 (m/s)</param>
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public bool Pounce(Vector3 point, float speed, float dt)
        {
            _collider.enabled = false;
            return Fly(point, speed, dt);
        }
        #endregion

        #region Drop - 바로 아래 땅까지 떨어짐. 땅에 섰으면 true (떠 있지 않으면 바로 true). 떨어지는 동안은 콜라이더를 꺼서, 같이 떨어지는 사람을 밀어내지 않음
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public bool Drop(float dt)
        {
            if (!IsAloft) return true;
            _collider.enabled = false;
            _dropSpeed += DropGravity * dt;
            // 바로 아래 땅, 이번 프레임에 내려갈 자리
            Vector3 ground = FieldService.Below(transform.position);
            Vector3 at = transform.position + Vector3.down * (_dropSpeed * dt);
            if (at.y > ground.y)
            {
                transform.position = at;
                return false;
            }
            transform.position = FieldService.Landing(ground);
            IsAloft = false;
            GroundedSeconds = 0f;
            if (!_unit.IsAlive) return true;
            _collider.enabled = true;
            Land();
            return true;
        }
        #endregion
    }
}
