using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '맴돌기' (와이번·하피가 하늘에서 하는 기본 행동): 집(둥지) 위를 돎. 싸우는 중이면 알아챈 사람 위를 돎. 전초기지 밖에 사는 무리는 때마다 정해진 곳 위로 산을 넘어가서 돌고, 쉬는 때면 둥지에 내려앉음</summary>
    public sealed partial class SoarGimmick : EnemyGimmick
    {
        /// <summary>도는 원에서 앞서 보고 가는 각도 (도)</summary>
        const float Ahead = 30f;

        /// <summary>날아가며 땅의 높이를 앞서 보는 거리 (m)</summary>
        const float LookAhead = 15f;

        /// <summary>둥지 바로 위로 칠 평면 거리 (m)</summary>
        const float NestGap = 1f;

        /// <summary>둥지에 내려앉는 속도 (m/s)</summary>
        const float SettleSpeed = 4f;

        /// <summary>도는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _height = 12f;

        /// <summary>도는 반지름 (m)</summary>
        [SerializeField, Min(0f)] float _radius = 12f;

        /// <summary>도는 속도 (m/s)</summary>
        [SerializeField, Min(0f)] float _speed = 7f;

        /// <summary>지금 자리와 앞의 땅 가운데 높은 쪽의 높이 (m. 살필 때마다 다시 봄)</summary>
        float _floor;

        #region CanStart - 하늘에 떠 있는지
        public override bool CanStart() => Body.IsAloft;
        #endregion

        #region Enter - 맴돌기 시작
        public override void Enter()
        {
            _floor = float.NegativeInfinity;
            Body.BeginStep(EnemyPose.Stand);
        }
        #endregion

        #region Tick - 둥지나 알아챈 사람 위를 돎. 쉬는 때면 둥지로 가서 내려앉음. 땅에 섰으면 끝
        public override bool Tick(float dt)
        {
            if (!Body.IsAloft) return false;
            if (Body.WantsRest) return Settle(dt);
            if (Body.IsWild && Body.Noticed == null)
            {
                Cruise(GimmickCalculator.Orbit(Body.Home, Body.transform.position, _radius, Ahead), dt);
                return true;
            }
            // 도는 가운데, 갈 자리
            Vector3 center = Body.Noticed != null ? Body.Noticed.transform.position : Body.Home;
            Body.Fly(GimmickCalculator.Orbit(center, Body.transform.position, _radius, Ahead) + Vector3.up * _height, _speed, dt);
            return true;
        }
        #endregion

        #region Cruise - 그 위로 날아감. 앞의 땅을 보며 늘 땅에서 정한 높이만큼 떠서 감 (산과 나무를 넘어감. 바깥만)
        /// <param name="point">갈 곳 (높이는 안 봄)</param>
        /// <param name="dt">프레임 시간 (초)</param>
        void Cruise(Vector3 point, float dt)
        {
            // 지금 자리, 이번에 날아갈 앞쪽
            Vector3 from = Body.transform.position;
            Vector3 at = from + Vector3.ClampMagnitude(Vector3.ProjectOnPlane(point - from, Vector3.up), LookAhead);
            if (Body.Sensing || float.IsNegativeInfinity(_floor)) _floor = Mathf.Max(FieldService.GroundAt(from).y, FieldService.GroundAt(at).y);
            at.y = _floor + _height;
            Body.Fly(at, _speed, dt);
        }
        #endregion

        #region Settle - 둥지 위로 가서 내려앉음. 다 내려앉았으면 false (맴돌기가 끝남)
        /// <param name="dt">프레임 시간 (초)</param>
        bool Settle(float dt)
        {
            if (Body.FlatDistance(Body.Home) > NestGap)
            {
                Cruise(Body.Home, dt);
                return true;
            }
            return !Body.Fly(Body.Home, SettleSpeed, dt) || !Body.Drop(dt);
        }
        #endregion
    }
}
