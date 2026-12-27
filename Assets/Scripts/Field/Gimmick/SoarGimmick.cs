using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '맴돌기' (와이번·하피가 하늘에서 하는 기본 행동): 집(둥지) 위를 돎. 싸우는 중이면 알아챈 사람 위를 돎. 전초기지 밖에 사는 무리는 때마다 정해진 곳 위로 산을 넘어가서 돌고, 쉬는 때면 둥지에 내려앉음</summary>
    public sealed partial class SoarGimmick : EnemyGimmick
    {
        /// <summary>도는 원에서 앞서 보고 가는 각도 (도)</summary>
        const float Ahead = 30f;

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

        /// <summary>도는 속도 (m/s. 안 놓은 조가 지도 위의 점으로 날아갈 때도 이만큼 감)</summary>
        public float Speed => _speed;

        #region CanStart - 하늘에 떠 있는지
        public override bool CanStart() => Body.IsAloft;
        #endregion

        #region Enter - 맴돌기 시작
        public override void Enter() => Body.BeginStep(EnemyPose.Stand);
        #endregion

        #region Tick - 둥지나 알아챈 사람 위를 돎. 쉬는 때면 둥지로 가서 내려앉음. 파티를 찾아가는 때면 서두름. 땅에 섰으면 끝
        public override bool Tick(float dt)
        {
            if (!Body.IsAloft) return false;
            if (Body.WantsRest) return Settle(dt);
            if (Body.IsWild && Body.Noticed == null)
            {
                Body.Cruise(GimmickCalculator.Orbit(Body.Home, Body.transform.position, _radius, Ahead), _height, _speed * Body.Haste, dt);
                return true;
            }
            // 도는 가운데, 갈 자리
            Vector3 center = Body.Noticed != null ? Body.Noticed.transform.position : Body.Home;
            Body.Fly(GimmickCalculator.Orbit(center, Body.transform.position, _radius, Ahead) + Vector3.up * _height, _speed, dt);
            return true;
        }
        #endregion

        #region Settle - 둥지 위로 가서 내려앉음. 다 내려앉았으면 false (맴돌기가 끝남)
        /// <param name="dt">프레임 시간 (초)</param>
        bool Settle(float dt)
        {
            if (Body.FlatDistance(Body.Home) > NestGap)
            {
                Body.Cruise(Body.Home, _height, _speed, dt);
                return true;
            }
            return !Body.Fly(Body.Home, SettleSpeed, dt) || !Body.Drop(dt);
        }
        #endregion
    }
}
