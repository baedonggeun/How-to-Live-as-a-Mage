using UnityEngine;

namespace Mage
{
    /// <summary>떨어짐 계산 (기획 '조작'): 땅에 닿은 속도 → 떨어진 높이, 떨어진 높이 → 잃는 체력 비율, 뛰어내릴 만한 높이인지, 뛰어내려 땅에 닿을 때까지의 시간</summary>
    public static class FallCalculator
    {
        /// <summary>이 높이까지는 걸어서 넘음 (m, 길찾기가 한 걸음에 넘는 높이)</summary>
        public const float StepHeight = 0.75f;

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

        #region IsJumpable - 걸어서는 못 넘고 뛰어내려도 안 다치는 높이 차이인지
        /// <param name="drop">아래 땅이 낮은 만큼 (m)</param>
        public static bool IsJumpable(float drop) => drop > StepHeight && drop < SafeHeight;
        #endregion

        #region AirSeconds - 그 속도로 뛰어올라 그만큼 낮은 땅에 닿을 때까지의 시간 (초)
        /// <param name="speed">뛰어오르는 속도 (m/s)</param>
        /// <param name="drop">땅이 낮은 만큼 (m)</param>
        /// <param name="gravity">중력 가속도 (m/s², 양수)</param>
        public static float AirSeconds(float speed, float drop, float gravity) => (speed + Mathf.Sqrt(speed * speed + 2f * gravity * Mathf.Max(0f, drop))) / gravity;
        #endregion
    }
}
