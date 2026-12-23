using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>룬 목록으로 주문 효과를 정함 (static. 기획 '다중 룬 마법'의 조합 규칙): 룬을 카테고리 6칸에 나눠 담고 칸마다 맡은 몫을 이음. 원소·물리·연산 = 만든 것 (화학 반응 표를 먼저 봄), 대상 + 속도 룬 = 날아가는 법, 만든 것 × 날아가는 법 = 하는 일, 형태의 필드 = 그 자리에 남음, 연산의 확산 = 앞으로 세 발, 시간의 지속 = 붙잡지 않아도 참. 선·원·구와 나머지 물리 룬·증가는 결과를 안 바꿈 (세기·상태 이상은 주문 수치가 정함). 아직 규칙이 없는 조합은 하는 일 없음. 룬 결합 재료는 안 셈 (만든 룬이 한 낱말)</summary>
    public static class SpellEffectCalculator
    {
        /// <summary>카테고리 칸 수</summary>
        static readonly int SlotCount = Enum.GetValues(typeof(RuneCategory)).Length;

        /// <summary>화학 반응 표 (기획 '화학 반응'·조합 규칙 5 중 지금 주문이 쓰는 줄): 룬이 다 있으면 그 결과를 만듦. 위에서부터 처음 맞는 줄</summary>
        static readonly (RuneSet Runes, SpellMatter Result)[] Reactions =
        {
            (RuneSet.Water | RuneSet.Temperature | RuneSet.Decrease, SpellMatter.Ice),
            (RuneSet.Earth | RuneSet.Water, SpellMatter.Mud),
            (RuneSet.Air | RuneSet.Density, SpellMatter.PressedGas),
            (RuneSet.Fire | RuneSet.Density, SpellMatter.PressedGas),
            (RuneSet.Earth | RuneSet.Density, SpellMatter.Stone),
        };

        #region Of - 룬 목록 → 효과: 6칸에 나눠 담고, 대상 둘(순간이동)을 먼저 본 뒤 만든 것·날아가는 법·하는 일 차례로 정함
        /// <param name="runes">주문 룬 (룬 주문이면 그 룬 하나)</param>
        public static SpellEffectSpec Of(IReadOnlyList<RuneSO> runes)
        {
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            // 카테고리 6칸 (칸마다 든 룬, RuneCategory 차례)
            var slots = new RuneSet[SlotCount];
            // 주문에 든 룬 전부
            RuneSet all = RuneSet.None;
            foreach (RuneSO rune in runes)
            {
                if (rune == null) continue;
                // 이 룬의 비트
                RuneSet bit = BitOf(rune);
                slots[(int)rune.Category] |= bit;
                all |= bit;
            }
            if (all == (RuneSet.Self | RuneSet.Coordinate | RuneSet.Transfer))
                return new SpellEffectSpec(SpellWork.Teleport, SpellFlight.AtPoint, SpellMatter.None, SpellElement.None, false);
            // 원소 칸 (비었으면 대상에 이미 있는 것을 다룸)
            RuneSet element = slots[(int)RuneCategory.Element];
            // 만든 것
            SpellMatter matter = MatterOf(element, all);
            // 날아가는 법 (원소가 없으면 속도는 대상에서 다룰 물리량이라 안 날아감)
            SpellFlight flight = FlightOf(slots[(int)RuneCategory.Target], element != RuneSet.None && Has(all, RuneSet.Velocity));
            // 확산 룬이 들었는지
            bool spreads = Has(all, RuneSet.Spread);
            // 하는 일 (확산은 앞으로 쏠 때만 규칙이 있음)
            SpellWork work = HasRule(slots) && (!spreads || flight == SpellFlight.Throw || flight == SpellFlight.Straight) ? WorkOf(matter, flight, slots) : SpellWork.None;
            return new SpellEffectSpec(work, flight, matter, (SpellElement)element, spreads);
        }
        #endregion

        #region MatterOf - 만든 것: 화학 반응 표에 맞는 줄이 있으면 그 결과, 없으면 마나·물·그 원소 그대로 (원소가 없으면 안 만듦)
        /// <param name="element">원소 칸</param>
        /// <param name="all">주문에 든 룬 전부</param>
        static SpellMatter MatterOf(RuneSet element, RuneSet all)
        {
            foreach ((RuneSet need, SpellMatter result) in Reactions)
                if (Has(all, need)) return result;
            return element switch
            {
                RuneSet.None => SpellMatter.None,
                RuneSet.Mana => SpellMatter.Mana,
                RuneSet.Water => SpellMatter.Water,
                _ => SpellMatter.Plain,
            };
        }
        #endregion

        #region FlightOf - 날아가는 법 표: 대상 룬(없음·좌표·특정 물체·범위·자신) × 속도
        /// <param name="target">대상 칸</param>
        /// <param name="velocity">속도로 날리는지 (원소 + 속도 룬)</param>
        static SpellFlight FlightOf(RuneSet target, bool velocity) => target switch
        {
            RuneSet.Coordinate => velocity ? SpellFlight.Lob : SpellFlight.AtPoint,
            RuneSet.Target => velocity ? SpellFlight.Homing : SpellFlight.OnTarget,
            RuneSet.Area => velocity ? SpellFlight.HomingEach : SpellFlight.InArea,
            RuneSet.Self => velocity ? SpellFlight.Spray : SpellFlight.AroundSelf,
            _ => velocity ? SpellFlight.Straight : SpellFlight.Throw,
        };
        #endregion

        #region HasRule - 규칙이 있는 조합인지. 아직 없는 것: 다룰 것이 없음(원소도, 대상의 물리량도 없음), 대상 둘(순간이동 말고), 이미 있는 원소·대상을 다루기(전이, 물리량 없는 소멸·감소), 때 맞추기(지속 말고), 생명·에테르를 대상에 쓰기
        /// <param name="slots">카테고리 6칸</param>
        static bool HasRule(RuneSet[] slots)
        {
            // 칸마다 든 룬
            RuneSet element = slots[(int)RuneCategory.Element];
            RuneSet target = slots[(int)RuneCategory.Target];
            RuneSet physics = slots[(int)RuneCategory.Physics];
            RuneSet operation = slots[(int)RuneCategory.Operation];
            if (element == RuneSet.None && (target == RuneSet.None || physics == RuneSet.None)) return false;
            // 대상이 둘 이상인지 (비트가 하나뿐이면 1을 빼고 겹쳤을 때 0)
            if ((target & (target - 1)) != RuneSet.None) return false;
            if ((operation & RuneSet.Transfer) != RuneSet.None) return false;
            if ((operation & (RuneSet.Annihilate | RuneSet.Decrease)) != RuneSet.None && physics == RuneSet.None) return false;
            if ((slots[(int)RuneCategory.Time] & ~RuneSet.Duration) != RuneSet.None) return false;
            return (element & (RuneSet.Life | RuneSet.Ether)) == RuneSet.None || target == RuneSet.None;
        }
        #endregion

        #region WorkOf - 하는 일: 만든 것이 어디에 생기는지로 정함. 내 둘레·물체에 생긴 마나와 돌은 맞히지 않고 채우거나 입힘. 나머지는 맞히기, 필드 룬이 있으면 그 자리에 남김 (규칙이 없으면 None)
        /// <param name="matter">만든 것</param>
        /// <param name="flight">날아가는 법</param>
        /// <param name="slots">카테고리 6칸</param>
        static SpellWork WorkOf(SpellMatter matter, SpellFlight flight, RuneSet[] slots)
        {
            // 형태 칸
            RuneSet shape = slots[(int)RuneCategory.Shape];
            // 지속 룬이 있는지
            bool lasts = slots[(int)RuneCategory.Time] == RuneSet.Duration;
            switch (matter, flight)
            {
                // 내 둘레로 들어온 것을 느리게 하는 필드
                case (SpellMatter.None, SpellFlight.AroundSelf):
                    return shape == RuneSet.Field && slots[(int)RuneCategory.Physics] == RuneSet.Velocity && slots[(int)RuneCategory.Operation] == RuneSet.Decrease ? SpellWork.Shield : SpellWork.None;
                // 내 몸의 마나: 모양이 없으면 게이지를 채우고, 판으로 빚으면 막음
                case (SpellMatter.Mana, SpellFlight.AroundSelf):
                    if (shape == RuneSet.None) return lasts ? SpellWork.SustainedManaRecovery : SpellWork.ManaRecovery;
                    return shape == RuneSet.Square && !lasts ? SpellWork.Shield : SpellWork.None;
                // 물체에 입힌 마나
                case (SpellMatter.Mana, SpellFlight.OnTarget):
                    return shape == RuneSet.Field || lasts ? SpellWork.None : SpellWork.Enhance;
                // 몸에 입힌 쇠 같은 돌
                case (SpellMatter.Stone, SpellFlight.OnTarget):
                    return shape == RuneSet.Field || lasts ? SpellWork.None : SpellWork.Guard;
            }
            if (shape != RuneSet.Field) return lasts ? SpellWork.None : SpellWork.Hit;
            // 필드를 놓을 자리가 있는지
            bool placed = flight == SpellFlight.AtPoint || flight == SpellFlight.InArea || flight == SpellFlight.AroundSelf;
            return placed && matter != SpellMatter.None && matter != SpellMatter.Mana ? SpellWork.Field : SpellWork.None;
        }
        #endregion

        #region BitOf - 룬 id와 이름이 같은 비트 (대소문자 무시). 없으면 예외 (새 룬은 RuneSet에도 더함)
        /// <param name="rune">룬</param>
        static RuneSet BitOf(RuneSO rune) =>
            Enum.TryParse(rune.Id, true, out RuneSet bit) ? bit : throw new ArgumentException($"RuneSet에 없는 룬 id: {rune.Id}", nameof(rune));
        #endregion

        #region Has - 룬이 다 들었는지
        /// <param name="set">볼 묶음</param>
        /// <param name="runes">들어야 하는 룬</param>
        static bool Has(RuneSet set, RuneSet runes) => (set & runes) == runes;
        #endregion
    }
}
