using UnityEngine;

namespace Mage
{
    /// <summary>기믹이 쓰는 셈 (static, 높이를 뺀 평면만 봄): 부채꼴 안인지, 둘레의 각도와 자리, 걷는 사람에게 뛰어서 닿는 때</summary>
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

        #region MeetSeconds - 곧게 뛰면 걷고 있는 사람에게 몇 초 뒤에 닿는지 (그 사람이 그대로 걸어간다고 봄). 이미 닿아 있으면 0, 뛰는 쪽이 더 빠르지 않으면 무한대
        /// <param name="to">뛰는 쪽에서 그 사람까지</param>
        /// <param name="walk">그 사람이 걷는 속도 (m/s, 방향 포함)</param>
        /// <param name="speed">뛰는 속도 (m/s)</param>
        /// <param name="touch">이만큼 가까우면 닿은 것 (m)</param>
        public static float MeetSeconds(Vector3 to, Vector3 walk, float speed, float touch)
        {
            to.y = 0f;
            walk.y = 0f;
            // 닿는 때(그 사람까지 거리 = 뛴 거리 + 닿는 거리)를 푸는 이차식의 세 값
            float a = speed * speed - walk.sqrMagnitude;
            float b = Vector3.Dot(to, walk) - speed * touch;
            float c = to.sqrMagnitude - touch * touch;
            if (c <= 0f) return 0f;
            return a > 0f ? (b + Mathf.Sqrt(b * b + a * c)) / a : float.PositiveInfinity;
        }
        #endregion
    }
}
