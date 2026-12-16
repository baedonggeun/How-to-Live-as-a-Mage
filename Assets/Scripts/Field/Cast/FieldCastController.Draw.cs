using System.Collections.Generic;

namespace Mage
{
    // HUD 양피지 그리기 흐름: 받을 수 있는지(주문·마나), 띄워 바로 그리기, 완성·취소, 주문 내기(조준·마나 회복·바로 시전), 끝
    public sealed partial class FieldCastController
    {
        /// <summary>알림: 마나 모자람</summary>
        const string NoManaKey = "field.note.no_mana";

        /// <summary>알림: 두루마리는 현장에서 안 만듦</summary>
        const string ScrollKey = "field.note.scroll";

        /// <summary>알림: 혼자서는 효과 없는 룬 ({0} 룬 주문 이름)</summary>
        const string RuneAloneKey = "field.note.rune_alone";

        /// <summary>알림: 현장 효과가 아직 없는 주문 ({0} 주문 이름)</summary>
        const string NoEffectKey = "field.note.no_effect";

        #region CanBegin - 시전(단축키·코덱스)을 받을 수 있는지: 켜져 있고 양피지·조준 중이 아니고 갈무리 중이 아니고 양피지를 다른 데서(코덱스 따라 그리기) 쓰지 않을 때 (마나 회복 중은 됨, 새 시전이 풂). 두루마리·효과 없음·혼자 효과 없는 룬·마나 모자람이면 알림 후 false (양피지가 안 뜸)
        /// <param name="spell">메모라이즈한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">메모라이즈한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public bool CanBegin(SpellSO spell, RuneSO rune)
        {
            if (!isActiveAndEnabled || IsBusy || _state == CastState.Off || _draw.IsLocked || _draw.IsActive) return false;
            return TryMakeCast(spell, rune, out FieldCastSpec cast) && CanAfford(cast);
        }
        #endregion

        #region Begin - 시전 (단축키·코덱스): 받을 수 있으면 (마나 회복 중이면 풀고) HUD 양피지에 그 주문을 띄워 바로 그리기 시작 (펜은 가운데), 이동·시점·상호작용을 막음. 시작했으면 true
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public bool Begin(SpellSO spell, RuneSO rune)
        {
            if (!CanBegin(spell, rune)) return false;
            if (_state == CastState.Channeling) BreakChannel();
            TryMakeCast(spell, rune, out _cast);
            SetSteps(spell, rune);
            _state = CastState.Drawing;
            _draw.BeginNow(RunesOf(spell, rune), _cast.Name, OnDrawn);
            RefreshCrosshair();
            RefreshLocks();
            return true;
        }
        #endregion

        #region OnDrawn - HUD 양피지가 완성됨: 양피지를 닫고 (완성 글은 잠깐 남음) 대상 룬대로 조준·바로 나가기
        void OnDrawn()
        {
            if (_state != CastState.Drawing) return;
            _state = CastState.Idle;
            _draw.Close();
            Release();
        }
        #endregion

        #region OnDrawCanceled - HUD 양피지를 우클릭으로 취소함 (선을 그었으면 양피지가 갈무리): 마나는 안 씀, 양피지를 닫고 끝냄
        void OnDrawCanceled()
        {
            if (_state != CastState.Drawing) return;
            _state = CastState.Idle;
            _draw.Close();
            EndFlow();
        }
        #endregion

        #region Release - 완성한 주문을 냄: 성공 사운드 알림 → 조준 단계가 있으면 조준, 없으면(자신) 마나 회복은 붙잡기·나머지는 바로 시전
        void Release()
        {
            PlaySuccess(_cast);
            if (_steps.Count > 0)
            {
                StartAim();
                return;
            }
            if (_cast.Effect == SpellFieldEffect.ManaRecovery) StartChannel();
            else Cast(_cast, default);
            EndFlow();
        }
        #endregion

        #region EndFlow - 양피지·조준이 끝남: 조준점·잠금을 맞추고 끝을 알림
        void EndFlow()
        {
            RefreshCrosshair();
            RefreshLocks();
            CastEnded?.Invoke();
        }
        #endregion

        #region PlaySuccess - 받아들인 주문을 알림 (상태가 성공 사운드를 2D로 냄. 소리를 안 넣었으면 조용히 넘어감)
        /// <param name="cast">받아들여진 주문</param>
        void PlaySuccess(FieldCastSpec cast) => CastAccepted?.Invoke(cast);
        #endregion

        #region TryMakeCast - 주문으로 현장 값을 만듦. 두루마리·현장 효과 없는 주문·혼자 효과 없는 룬이면 알림 후 false
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 null)</param>
        /// <param name="cast">만든 현장 값</param>
        bool TryMakeCast(SpellSO spell, RuneSO rune, out FieldCastSpec cast)
        {
            cast = default;
            if (spell != null)
            {
                // 주문 이름 (지금 언어)
                string name = spell.Name.GetLocalizedString();
                if (spell.Kind == SpellKind.Scroll)
                {
                    Note(ScrollKey);
                    return false;
                }
                if (spell.FieldEffect == SpellFieldEffect.None)
                {
                    Note(NoEffectKey, name);
                    return false;
                }
                cast = FieldCastSpec.FromSpell(spell, name, spell.Runes.Count);
                return true;
            }
            if (rune == null) return false;
            // 룬 주문 이름 (지금 언어)
            string runeName = CodexService.RuneSpellName(rune);
            if (rune.SoloEffect == SpellFieldEffect.None)
            {
                Note(RuneAloneKey, runeName);
                return false;
            }
            cast = FieldCastSpec.FromRune(rune, runeName, 1);
            return true;
        }
        #endregion

        #region CanAfford - 마나가 모자라면 알림 후 false (마나가 안 드는 주문은 늘 됨)
        /// <param name="cast">쓸 주문</param>
        bool CanAfford(FieldCastSpec cast)
        {
            if (_mana.CanAfford(cast.ManaCost)) return true;
            Note(NoManaKey);
            return false;
        }
        #endregion

        #region SetSteps - 주문 룬으로 조준 단계를 정함 (디버그 조준 시험이 켜져 있으면 바꿈)
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void SetSteps(SpellSO spell, RuneSO rune)
        {
            _steps.Clear();
            _steps.AddRange(SpellAimCalculator.Steps(RunesOf(spell, rune)));
            DebugOverrideSteps(_steps);
        }
        #endregion

        #region RunesOf - 주문 룬 (룬 주문이면 그 룬 하나)
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 null)</param>
        static IReadOnlyList<RuneSO> RunesOf(SpellSO spell, RuneSO rune) => spell != null ? spell.Runes : new[] { rune };
        #endregion
    }
}
