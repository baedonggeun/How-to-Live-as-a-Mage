using UnityEngine;

namespace Mage
{
    // 앞질러 겨누기 (룬을 그리는 몬스터가 씀): 걷는 사람이 그대로 걸어갈 곳을 겨누고, 던지는 주문은 거기 떨어질 만큼 위로 던짐
    public sealed partial class SpellEffectService
    {
        /// <summary>날아가는 시간과 겨눌 곳을 맞춰 보는 횟수 (겨눌 곳이 멀어지면 시간도 길어져서 되풀이함)</summary>
        const int LeadSteps = 4;

        /// <summary>던질 방향과 탄이 나갈 곳을 맞춰 보는 횟수 (탄이 눈 앞에서 나가서, 방향이 바뀌면 나갈 곳도 바뀜)</summary>
        const int TossSteps = 2;

        /// <summary>바로 위나 아래로 칠 평면 거리 (m)</summary>
        const float MinTossDistance = 0.01f;

        #region AimAt - 걷고 있는 몸을 맞힐 조준: 날아가는 주문이면 닿을 때 그 몸이 있을 곳, 바로 생기는 주문이면 그 몸
        /// <param name="cast">쓸 주문</param>
        /// <param name="target">맞힐 몸</param>
        /// <param name="walk">그 몸이 걷는 속도 (m/s, 방향 포함)</param>
        public FieldAimSpec AimAt(FieldCastSpec cast, FieldUnitController target, Vector3 walk)
        {
            if (cast.Effect.Flight != SpellFlight.Throw && cast.Effect.Flight != SpellFlight.Straight) return new FieldAimSpec(target, null);
            // 겨눌 곳
            Vector3 point = target.AimPoint;
            for (int i = 0; i < LeadSteps; i++) point = target.AimPoint + walk * FlightSeconds(cast, point);
            return new FieldAimSpec(null, point);
        }
        #endregion

        #region FlightSeconds - 그 곳까지 날아가는 시간 (초)
        /// <param name="cast">던지거나 곧게 날아가는 주문</param>
        /// <param name="point">닿을 곳</param>
        float FlightSeconds(FieldCastSpec cast, Vector3 point)
        {
            // 눈에서 닿을 곳까지
            Vector3 to = point - _eye.position;
            if (cast.Effect.Flight != SpellFlight.Throw) return Mathf.Max(0f, to.magnitude - MuzzleOffset) / ProjectileSpeed;
            // 던진 방향에서 평면으로 가는 몫 (0~1)
            float flat = Vector3.ProjectOnPlane(TossDirection(point), Vector3.up).magnitude;
            return flat > MinTossDistance ? Mathf.Max(0f, Vector3.ProjectOnPlane(to, Vector3.up).magnitude / flat - MuzzleOffset) / ThrowSpeed : 0f;
        }
        #endregion

        #region TossDirection - 손 세기로 던져 그 곳에 떨어지는 방향
        /// <param name="point">떨어질 곳</param>
        Vector3 TossDirection(Vector3 point)
        {
            // 던질 방향
            Vector3 direction = (point - _eye.position).normalized;
            for (int i = 0; i < TossSteps; i++) direction = Toss(point - _eye.position - direction * MuzzleOffset);
            return direction;
        }
        #endregion

        #region Toss - 손 세기로 던져 그만큼 떨어진 곳에 닿는 방향 (두 길 중 낮게 가는 쪽). 안 닿으면 가장 멀리 가는 45도
        /// <param name="to">탄이 나갈 곳에서 떨어질 곳까지</param>
        static Vector3 Toss(Vector3 to)
        {
            // 평면으로 갈 거리와 방향, 올라갈 높이 (m)
            Vector3 way = Vector3.ProjectOnPlane(to, Vector3.up);
            float distance = way.magnitude;
            if (distance < MinTossDistance) return to.normalized;
            // 던지는 세기 제곱
            float power = ThrowSpeed * ThrowSpeed;
            // 닿는 각도를 푸는 이차식의 판별식 (0보다 작으면 안 닿음)
            float inside = power * power - Gravity * (Gravity * distance * distance + 2f * to.y * power);
            // 위로 던지는 기울기 (탄젠트)
            float slope = inside > 0f ? (power - Mathf.Sqrt(inside)) / (Gravity * distance) : 1f;
            return (way / distance + Vector3.up * slope).normalized;
        }
        #endregion
    }
}
