using UnityEngine;

namespace Mage
{
    /// <summary>떨어짐 계산 (기획 '조작'): 땅에 닿은 속도 → 떨어진 높이, 떨어진 높이 → 잃는 체력 비율</summary>
    public static class FallCalculator
    {
        /// <summary>이 높이까지는 안 다침 (m, 시작값)</summary>
        public const float SafeHeight = 5f;

        /// <summary>이 높이면 쓰러짐 (m, 시작값)</summary>
        public const float DeadlyHeight = 15f;

        #region HeightOf - 땅에 닿은 속도가 몇 m에서 떨어진 것과 같은지
        /// <param name="speed">땅에 닿은 속도 (m/s)</param>
        /// <param name="gravity">중력 가속도 (m/s², 부호는 안 가림)</param>
        public static float HeightOf(float speed, float gravity) => speed * speed / (2f * Mathf.Max(0.01f, Mathf.Abs(gravity)));
        #endregion

        #region DamageRatio - 떨어진 높이로 잃는 체력 비율 (5m까지 0, 15m에 1, 더 높으면 1보다 커서 방호막이 있어도 쓰러짐)
        /// <param name="height">떨어진 높이 (m)</param>
        public static float DamageRatio(float height) => Mathf.Max(0f, (height - SafeHeight) / (DeadlyHeight - SafeHeight));
        #endregion
    }
}
