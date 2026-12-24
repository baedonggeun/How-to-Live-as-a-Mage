using UnityEngine;

namespace Mage
{
    // 몸 크기와 빠르기: 몬스터 데이터의 크기와 속도에 곱하는 배율. 기믹이 싸우다가 바꿈 (슬라임 퀸은 떨어져 나올 때마다 작아지고 빨라짐)
    public sealed partial class EnemyController
    {
        /// <summary>몬스터 데이터의 크기에 곱하는 배율</summary>
        float _sizeScale = 1f;

        /// <summary>몬스터 데이터의 속도에 곱하는 배율</summary>
        float _speedScale = 1f;

        /// <summary>지금 몸 크기 배율 (회색 도형·몸 반지름에 곱함)</summary>
        float Size => Monster.Size * _sizeScale;

        /// <summary>지금 쫓을 때 속도 (m/s)</summary>
        float Speed => Monster.Speed * _speedScale;

        #region Resize - 몸 크기와 속도를 몬스터 데이터의 몇 배로 할지 정함 (둘 다 1이면 데이터 그대로)
        /// <param name="size">크기 배율</param>
        /// <param name="speed">속도 배율</param>
        public void Resize(float size, float speed)
        {
            _sizeScale = size;
            _speedScale = speed;
            FitSize();
        }
        #endregion

        #region FitSize - 몸 반지름(맞는 거리·비켜 가기)·콜라이더·도형·겨눌 높이를 지금 크기에 맞춤
        void FitSize()
        {
            // 이 적의 몸 반지름 (m)
            float radius = BaseRadius * Size;
            _unit.SetRadius(radius);
            _agent.radius = radius;
            _agent.height = BaseHeight * Size;
            _collider.radius = BaseColliderRadius * Size;
            FitGirth();
        }
        #endregion
    }
}
