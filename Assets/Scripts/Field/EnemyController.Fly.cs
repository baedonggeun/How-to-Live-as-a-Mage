using UnityEngine;

namespace Mage
{
    // 날기: 길찾기 바닥을 떠나 하늘을 곧게 날아다니거나 포물선으로 뛰고, 떨어져서 땅에 섬 (기믹이 시킴). 시체도 나는 것의 발에 매달려 옮겨지다가 놓치면 떨어짐
    public sealed partial class EnemyController
    {
        /// <summary>떨어지며 빨라지는 정도 (m/s², 마법사가 떨어지는 것과 같음)</summary>
        const float DropGravity = 20f;

        /// <summary>날아가며 땅의 높이를 앞서 보는 거리 (m)</summary>
        const float LookAhead = 15f;

        /// <summary>떨어지는 속도 (m/s)</summary>
        float _dropSpeed;

        /// <summary>지금 자리와 앞의 땅 가운데 높은 쪽의 높이 (m. 살필 때마다 다시 봄. 단계가 바뀌면 바로 다시 봄)</summary>
        float _floor = float.NegativeInfinity;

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

        #region Cruise - 그 위로 날아감. 앞의 땅을 보며 늘 땅에서 그 높이만큼 떠서 감 (산과 나무를 넘어감. 바깥만)
        /// <param name="point">갈 곳 (높이는 안 봄)</param>
        /// <param name="height">땅에서 뜨는 높이 (m)</param>
        /// <param name="speed">속도 (m/s)</param>
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public void Cruise(Vector3 point, float height, float speed, float dt)
        {
            // 지금 자리, 이번에 날아갈 앞쪽
            Vector3 from = transform.position;
            Vector3 at = from + Vector3.ClampMagnitude(Vector3.ProjectOnPlane(point - from, Vector3.up), LookAhead);
            if (Sensing || float.IsNegativeInfinity(_floor)) _floor = Mathf.Max(FieldService.GroundAt(from).y, FieldService.GroundAt(at).y);
            at.y = _floor + height;
            Fly(at, speed, dt);
        }
        #endregion

        #region Hang - 나는 것의 발에 매달려 그 자리에 있음 (시체. 매 프레임 불러야 하고, 안 부르면 거기서 떨어짐)
        /// <param name="at">매달린 자리</param>
        public void Hang(Vector3 at)
        {
            IsAloft = true;
            _dropSpeed = 0f;
            transform.position = at;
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

        #region Arc - 땅에서 그 자리 위로 포물선을 그리며 뜀 (한 번 뛰면 얼어도 안 멈춤). 다 온 다음 땅에 설 때는 Drop을 씀. 가는 동안은 콜라이더를 꺼서 사람을 밀어내지 않음
        /// <param name="from">뛴 자리</param>
        /// <param name="to">내릴 자리</param>
        /// <param name="height">한가운데에서 뜬 높이 (m)</param>
        /// <param name="t">온 비율 (0~1)</param>
        public void Arc(Vector3 from, Vector3 to, float height, float t)
        {
            Leave();
            _collider.enabled = false;
            IsAloft = true;
            _dropSpeed = 0f;
            transform.position = Vector3.Lerp(from, to, t) + Vector3.up * (4f * height * t * (1f - t));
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
