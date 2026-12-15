using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>조준 단계 (주문의 대상 룬이 정함)</summary>
    public enum SpellAimStep
    {
        /// <summary>날릴 방향 (대상 룬 없음): 시선 방향, 조준 보정 대상이 있으면 그 겨눌 점</summary>
        Direction,

        /// <summary>목표 하나 (특정 물체): 목표가 있어야 나감</summary>
        Target,

        /// <summary>땅의 한 자리 (좌표)</summary>
        Point,

        /// <summary>범위를 놓을 자리 (범위)</summary>
        Area,
    }

    /// <summary>목표 조준(특정 물체)에서 겨눌 수 있는 몸</summary>
    public enum SpellTargetKind
    {
        /// <summary>살아 있는 적</summary>
        Enemy,

        /// <summary>무기를 든 몸 (편 상관없음, 마법사 빼고. 무기 강화)</summary>
        Armed,

        /// <summary>아군 (마법사 빼고. 돌 피부)</summary>
        Ally,
    }

    /// <summary>주문 룬으로 조준 단계를 정함 (static): 특정 물체 → 목표, 좌표 → 자리, 범위 → 범위 자리 차례 (둘이면 물체를 먼저 고르고 자리), 대상 룬이 없으면 방향, 대상 룬이 자신뿐이면 조준 없음 (바로 나감). 탄을 손으로 던지는지도 정함 (원소가 있고 대상·속도 룬이 없음, 기획 '날아가는 법'). 주문 룬 목록만 봄 (결합 룬 재료 안의 대상 룬은 안 셈: 필드 = 좌표 + 확산이어도 자리 조준 아님)</summary>
    public static class SpellAimCalculator
    {
        /// <summary>속도 룬 id</summary>
        const string VelocityId = "velocity";

        /// <summary>자신 룬 id</summary>
        const string SelfId = "self";

        /// <summary>특정 물체 룬 id</summary>
        const string TargetId = "target";

        /// <summary>좌표 룬 id</summary>
        const string CoordinateId = "coordinate";

        /// <summary>범위 룬 id</summary>
        const string AreaId = "area";

        #region Steps - 조준 단계 차례 (목표 → 자리 → 범위 자리). 대상 룬이 없으면 [방향], 자신뿐이면 빈 목록 (바로 나감)
        /// <param name="runes">주문 룬 (룬 주문이면 그 룬 하나)</param>
        public static List<SpellAimStep> Steps(IReadOnlyList<RuneSO> runes)
        {
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            // 조준 단계
            var steps = new List<SpellAimStep>();
            if (Has(runes, TargetId)) steps.Add(SpellAimStep.Target);
            if (Has(runes, CoordinateId)) steps.Add(SpellAimStep.Point);
            if (Has(runes, AreaId)) steps.Add(SpellAimStep.Area);
            if (steps.Count == 0 && !Has(runes, SelfId)) steps.Add(SpellAimStep.Direction);
            return steps;
        }
        #endregion

        #region IsThrown - 탄을 손으로 던지는지 (중력을 받음): 원소 룬이 있고 대상 룬(자신·특정 물체·좌표·범위)·속도 룬이 다 없음. 아니면 마법으로 곧게 날림
        /// <param name="runes">주문 룬 (룬 주문이면 그 룬 하나)</param>
        public static bool IsThrown(IReadOnlyList<RuneSO> runes)
        {
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            // 원소 룬이 있는지
            bool element = false;
            foreach (RuneSO rune in runes)
            {
                if (rune == null) continue;
                if (rune.Category == RuneCategory.Target || string.Equals(rune.Id, VelocityId, StringComparison.Ordinal)) return false;
                if (rune.Category == RuneCategory.Element) element = true;
            }
            return element;
        }
        #endregion

        #region TargetKind - 목표 조준에서 겨눌 수 있는 몸: 무기 강화는 무기 든 몸, 돌 피부는 아군, 나머지는 적
        /// <param name="effect">현장 효과</param>
        public static SpellTargetKind TargetKind(SpellFieldEffect effect) => effect switch
        {
            SpellFieldEffect.Enhance => SpellTargetKind.Armed,
            SpellFieldEffect.Guard => SpellTargetKind.Ally,
            _ => SpellTargetKind.Enemy,
        };
        #endregion

        #region Has - 주문 룬에 그 id 룬이 있는지 (Ordinal)
        /// <param name="runes">주문 룬</param>
        /// <param name="id">룬 id</param>
        static bool Has(IReadOnlyList<RuneSO> runes, string id)
        {
            foreach (RuneSO rune in runes)
                if (rune != null && string.Equals(rune.Id, id, StringComparison.Ordinal)) return true;
            return false;
        }
        #endregion
    }
}
