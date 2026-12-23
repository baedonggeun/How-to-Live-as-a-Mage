using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '맴돌기' (와이번·하피가 하늘에서 하는 기본 행동): 집(둥지) 위를 돎. 싸우는 중이면 알아챈 사람 위를 돎</summary>
    public sealed partial class SoarGimmick : EnemyGimmick
    {
        /// <summary>도는 원에서 앞서 보고 가는 각도 (도)</summary>
        const float Ahead = 30f;

        /// <summary>도는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _height = 12f;

        /// <summary>도는 반지름 (m)</summary>
        [SerializeField, Min(0f)] float _radius = 12f;

        /// <summary>도는 속도 (m/s)</summary>
        [SerializeField, Min(0f)] float _speed = 7f;

        #region CanStart - 하늘에 떠 있는지
        public override bool CanStart() => Body.IsAloft;
        #endregion

        #region Enter - 맴돌기 시작
        public override void Enter() => Body.BeginStep(EnemyPose.Stand);
        #endregion

        #region Tick - 둥지나 알아챈 사람 위를 돎. 땅에 떨어졌으면 끝
        public override bool Tick(float dt)
        {
            if (!Body.IsAloft) return false;
            // 도는 가운데, 갈 자리
            Vector3 center = Body.Noticed != null ? Body.Noticed.transform.position : Body.Home;
            Body.Fly(GimmickCalculator.Orbit(center, Body.transform.position, _radius, Ahead) + Vector3.up * _height, _speed, dt);
            return true;
        }
        #endregion
    }
}
