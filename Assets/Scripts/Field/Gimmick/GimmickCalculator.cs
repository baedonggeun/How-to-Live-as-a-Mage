using UnityEngine;

namespace Mage
{
    /// <summary>기믹이 쓰는 셈 (static, 높이를 뺀 평면만 봄): 부채꼴 안인지, 둘레의 각도와 자리, 사람을 돌아서 가는 길, 걷는 사람에게 뛰어서 닿는 때, 수를 견줘 고르는 꾀</summary>
    public static class GimmickCalculator
    {
        /// <summary>방향이 없다고 칠 길이 제곱</summary>
        const float MinSqr = 0.0001f;

        /// <summary>사람을 돌아서 갈 때 한 번에 나아가는 각도의 끝 (도)</summary>
        const float MaxAround = 50f;

        /// <summary>파티의 이만큼보다 적으면 덤비지 않고 뒤를 밟음 (비율, 임시)</summary>
        const float FewShare = 0.75f;

        /// <summary>파티의 이만큼부터는 훨씬 많은 것 (비율, 임시)</summary>
        const float ManyShare = 1.5f;

        #region Orbit - 가운데를 돌려고 지금 가야 할 자리: 그 각도만큼 앞선 쪽 (평면. 높이는 가운데와 같음). 앞선 자리로 곧게 가면 원 안쪽으로 파고드니, 그만큼 멀리 잡아서 도는 반지름이 맞게 함
        /// <param name="center">도는 가운데</param>
        /// <param name="from">지금 자리</param>
        /// <param name="radius">도는 반지름 (m)</param>
        /// <param name="ahead">앞서 볼 각도 (도)</param>
        public static Vector3 Orbit(Vector3 center, Vector3 from, float radius, float ahead)
        {
            // 가운데에서 지금 자리 쪽 (한가운데면 아무 쪽)
            Vector3 outward = Vector3.ProjectOnPlane(from - center, Vector3.up);
            if (outward.sqrMagnitude < 0.01f) outward = Vector3.forward;
            return center + Quaternion.AngleAxis(ahead, Vector3.up) * outward.normalized * (radius / Mathf.Cos(ahead * Mathf.Deg2Rad));
        }
        #endregion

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

        #region Around - 가운데에 반지름보다 가까이 안 가면서 goal로 가려고 지금 가야 할 자리: 곧게 가도 안 스치면 goal 그대로, 스치면 둘레를 따라 그쪽으로 50도까지 앞선 자리 (곧게 가면 원 안쪽으로 파고드니, 그만큼 멀리 잡음)
        /// <param name="from">지금 자리</param>
        /// <param name="goal">가려는 곳</param>
        /// <param name="center">피해서 돌 가운데</param>
        /// <param name="radius">가까이 안 갈 반지름 (m)</param>
        public static Vector3 Around(Vector3 from, Vector3 goal, Vector3 center, float radius)
        {
            // 가려는 쪽, 가운데 쪽 (평면)
            Vector3 way = Vector3.ProjectOnPlane(goal - from, Vector3.up);
            Vector3 inward = Vector3.ProjectOnPlane(center - from, Vector3.up);
            // 곧게 갈 때 가운데에 가장 가까워지는 곳 (0 지금 자리 ~ 1 가려는 곳)
            float along = way.sqrMagnitude > MinSqr ? Mathf.Clamp01(Vector3.Dot(inward, way) / way.sqrMagnitude) : 0f;
            if (along <= 0f || (way * along - inward).sqrMagnitude >= radius * radius) return goal;
            // 둘레에서 지금 각도, 이번에 돌 각도 (도)
            float angle = AngleOf(-inward);
            float turn = Mathf.Clamp(Mathf.DeltaAngle(angle, AngleOf(goal - center)), -MaxAround, MaxAround);
            return OnRing(center, angle + turn, Mathf.Max(radius, inward.magnitude) / Mathf.Cos(turn * Mathf.Deg2Rad));
        }
        #endregion

        #region PickScheme - 파티를 먼저 본 무리가 수를 견줘 고르는 꾀: 적으면 뒤밟기, 훨씬 많으면 습격, 비슷하면 길목에 숨기 (다섯 명이면 셋까지 / 여덟부터 / 그 사이)
        /// <param name="pack">무리 수</param>
        /// <param name="people">파티 수</param>
        public static WildScheme PickScheme(int pack, int people) =>
            pack < people * FewShare ? WildScheme.Tail : pack >= people * ManyShare ? WildScheme.Raid : WildScheme.Ambush;
        #endregion

        #region MeetSeconds - 곧게 뛰면 걷고 있는 사람에게 몇 초 뒤에 닿는지 (그 사람이 그대로 걸어간다고 봄. 뛰는 쪽이 느려도 마주 오면 닿음). 이미 닿아 있으면 0, 못 닿으면 무한대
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
            // 근호 안 (0보다 작으면 못 닿음), 1초에 가까워지는 만큼
            float root = b * b + a * c;
            float gain = Mathf.Sqrt(Mathf.Max(0f, root)) - b;
            return root >= 0f && gain > 0f ? c / gain : float.PositiveInfinity;
        }
        #endregion
    }
}
