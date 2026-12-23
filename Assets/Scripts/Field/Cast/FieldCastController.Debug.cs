#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;

namespace Mage
{
    /// <summary>현장 시전 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 쓰는 주문이 아직 없는 날아가는 법(좌표·포물선·범위 안 하나씩 유도·내 둘레·뿜기)과 두 번 고르는 조준을 아무 주문으로 시험, 지금 시전 상태 (자기 데이터만 씀)</summary>
    public sealed partial class FieldCastController
    {
        /// <summary>날아가는 법 시험 이름 (번호 차례. 1~10은 SpellFlight 차례)</summary>
        static readonly string[] DebugFlightNames =
        {
            "끔",
            "1 던지기",
            "2 속도 → 곧게",
            "3 좌표 → 그 자리에",
            "4 좌표 + 속도 → 포물선",
            "5 물체 → 바로",
            "6 물체 + 속도 → 유도",
            "7 범위 → 한꺼번에",
            "8 범위 + 속도 → 하나씩 유도",
            "9 자신 → 내 둘레",
            "10 자신 + 속도 → 앞으로 뿜기",
            "11 물체 + 좌표 → 두 번 고르기",
        };

        /// <summary>날아가는 법 시험 (0 끔, 1~10 날아가는 법, 11 물체 + 좌표 조준)</summary>
        int _debugFlight;

        #region DebugFlight - 날아가는 법 시험 번호 (다음 시전부터. 1~10은 적을 맞히는 주문만, 11은 조준하는 주문만 바꿈)
        [DebugControl("시전", "날아가는 법 시험 (0~11)")]
        int DebugFlight
        {
            get => _debugFlight;
            set => _debugFlight = value < 0 || value >= DebugFlightNames.Length ? 0 : value;
        }
        #endregion

        #region DebugFlightName - 시험하는 날아가는 법 이름
        [DebugControl("시전", "시험하는 것")]
        string DebugFlightName => DebugFlightNames[_debugFlight];
        #endregion

        #region DebugState - 지금 시전 상태 ("Aiming 2/2 · Fireball")
        [DebugControl("시전", "상태")]
        string DebugState => _state == CastState.Aiming
            ? string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2} · {3}", _state, _step + 1, _steps.Count, _cast.Name)
            : _state.ToString();
        #endregion

        #region DebugOverrideFlight - 시험이 켜져 있으면 적을 맞히는 주문의 날아가는 법과 거기 맞는 조준 단계로 바꿈 (11은 조준 단계만 물체 → 좌표로)
        /// <param name="cast">그릴 주문</param>
        /// <param name="steps">정한 조준 단계</param>
        partial void DebugOverrideFlight(ref FieldCastSpec cast, List<SpellAimStep> steps)
        {
            if (_debugFlight == 0) return;
            if (_debugFlight == DebugFlightNames.Length - 1)
            {
                if (steps.Count == 0) return;
                steps.Clear();
                steps.Add(SpellAimStep.Target);
                steps.Add(SpellAimStep.Point);
                return;
            }
            // 룬 조합이 정한 효과
            SpellEffectSpec effect = cast.Effect;
            if (effect.Work != SpellWork.Hit) return;
            // 시험할 날아가는 법
            var flight = (SpellFlight)(_debugFlight - 1);
            cast = new FieldCastSpec(new SpellEffectSpec(effect.Work, flight, effect.Matter, effect.Element, effect.Spreads),
                cast.ManaCost, cast.Power, cast.Area, cast.Duration, cast.Status, cast.Color, cast.Name, cast.Tier, cast.Sound, cast.EffectPrefab);
            steps.Clear();
            switch (flight)
            {
                case SpellFlight.Throw:
                case SpellFlight.Straight:
                    steps.Add(SpellAimStep.Direction);
                    break;
                case SpellFlight.AtPoint:
                case SpellFlight.Lob:
                    steps.Add(SpellAimStep.Point);
                    break;
                case SpellFlight.OnTarget:
                case SpellFlight.Homing:
                    steps.Add(SpellAimStep.Target);
                    break;
                case SpellFlight.InArea:
                case SpellFlight.HomingEach:
                    steps.Add(SpellAimStep.Area);
                    break;
            }
        }
        #endregion
    }
}
#endif
