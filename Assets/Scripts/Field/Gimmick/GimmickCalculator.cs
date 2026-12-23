using UnityEngine;

namespace Mage
{
    /// <summary>기믹이 쓰는 셈 (static, 높이를 뺀 평면만 봄): 부채꼴 안인지, 둘레의 각도와 자리</summary>
    public static class GimmickCalculator
    {
        /// <summary>방향이 없다고 칠 길이 제곱</summary>
        const float MinSqr = 0.0001f;

        #region IsWithin - origin에서 direction을 가운데로 벌린 부채꼴 안에 point가 있는지 (등 뒤를 보려면 direction에 뒤쪽을 넘김). 같은 자리면 아님
        /// <param name="origin">부채꼴 꼭짓점</param>
        /// <param name="direction">부채꼴 가운데 방향</param>
        /// <param name="point">볼 곳</param>
        /// <param name="angle">벌린 각도 (도, 양쪽을 합친 것)</param>
        public static bool IsWithin(Vector3 origin, Vector3 direction, Vector3 point, float angle)
        {
            // 꼭짓점에서 볼 곳까지
            Vector3 to = point - origin;
            to.y = 0f;
            direction.y = 0f;
            if (to.sqrMagnitude < MinSqr || direction.sqrMagnitude < MinSqr) return false;
            return Vector3.Angle(direction, to) <= angle * 0.5f;
        }
        #endregion

        #region AngleOf - 평면 방향의 각도 (도, +z가 0이고 +x 쪽으로 커짐)
        /// <param name="direction">방향</param>
        public static float AngleOf(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        #endregion

        #region OnRing - 가운데에서 그 각도로 반지름만큼 떨어진 자리
        /// <param name="center">가운데</param>
        /// <param name="angle">각도 (도, AngleOf와 같은 기준)</param>
        /// <param name="radius">반지름 (m)</param>
        public static Vector3 OnRing(Vector3 center, float angle, float radius) => center + Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward * radius;
        #endregion

        #region RingSlot - 둘레를 고르게 나눴을 때 rank번째가 맡는 각도 (도)
        /// <param name="start">0번째가 맡는 각도 (도. 시간에 따라 늘리면 다 같이 돎)</param>
        /// <param name="rank">몇 번째인지 (0부터)</param>
        /// <param name="count">나누는 수</param>
        public static float RingSlot(float start, int rank, int count) => start + 360f * rank / Mathf.Max(1, count);
        #endregion
    }
}
