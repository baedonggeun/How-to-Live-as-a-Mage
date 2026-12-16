using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;

namespace Mage
{
    // 손에 든 코덱스: 메모라이즈 키(N)와 코덱스·연구 알림 (펼침·연습 소리·메모라이즈 칸·토스트·다 배운 룬·마법)
    public sealed partial class FieldState
    {
        /// <summary>룬·주문을 다 익혀 내 코덱스에 옮겨 적었을 때 토스트 키 ({0} 룬 주문·마법 이름, Codex 테이블)</summary>
        const string ResearchLearnedKey = "codex.toast.learned";

        /// <summary>코덱스 문구 테이블 (연구 토스트)</summary>
        static readonly TableReference CodexTable = "Codex";

        #region OnMemorizeModeKey - 메모라이즈 키(N): 손에 든 코덱스에서 켰으면 끔. 켤 때 오늘 기회가 없으면 '기회 없음' 토스트만, 있으면 펼친 코덱스에서 켜거나 펼치며 켬. 죽어 가는 중·조작이 꺼졌거나 양피지·조준 중이면 무시
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnMemorizeModeKey(InputAction.CallbackContext context)
        {
            if (_view == null || _dying || !_view.Hands.isActiveAndEnabled || _view.Cast.IsBusy) return;
            if (_view.Hands.IsMemorizing)
            {
                _view.Hands.StopMemorize();
                return;
            }
            if (!_memorize.CanEdit)
            {
                OnMemorizeNoChance();
                return;
            }
            _view.Hands.StartMemorize();
        }
        #endregion

        #region OnReadingChanged - 손에 든 코덱스를 펼치거나 덮음 (손 알림): 펼친 동안 조준점을 숨김, 펼치면 코덱스 튜토리얼 배움, 덮으면 메모라이즈 바꾸기 끝 (Play를 끌 때처럼 HUD가 먼저 지워졌으면 무시)
        /// <param name="reading">펼쳤는지</param>
        void OnReadingChanged(bool reading)
        {
            if (_view == null || _view.Hud == null) return;
            _view.Cast.SetReading(reading);
            if (reading) TutorialManager.Instance.MarkLearned(CodexTutorialId);
            else _memorize.EndEditing();
        }
        #endregion

        #region OnPracticeCompleted - 손에 든 코덱스의 연습·따라 그리기 마법진 완성 (코덱스 알림): 그 주문의 성공 사운드 (책상과 같게. 소리를 안 넣었으면 조용히 넘어감), 주문 그리기 배움
        /// <param name="spell">완성한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">완성한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnPracticeCompleted(SpellSO spell, RuneSO rune)
        {
            // 소리를 낼 곳 (없으면 무음)
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.Play(spell != null ? spell.SuccessSound : rune != null ? rune.SuccessSound : null);
            TutorialManager.Instance.MarkLearned(DrawTutorialId);
        }
        #endregion

        #region OnMemorizePicked - 손에 든 코덱스에서 메모라이즈를 켠 채 주문을 누름 (코덱스 알림): 메모라이즈 캡슐에 넣고 (빈 칸 맨 앞) 결과 토스트 (넣음·칸이 다 참·이미 넣음·기회 없음)
        /// <param name="spell">누른 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">누른 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnMemorizePicked(SpellSO spell, RuneSO rune)
        {
            // 넣은 결과
            MemorizeResult result = _memorize.Memorize(spell, rune);
            UIManager.Instance.ShowToast(CodexTable, MemorizeService.ResultKey(result), spell != null ? spell.Name.GetLocalizedString() : CodexService.RuneSpellName(rune));
        }
        #endregion

        #region OnMemorizeModeChanged - 손에 든 코덱스에서 메모라이즈를 켰는지가 바뀜 (코덱스 알림): 메모라이즈 칸 줄에 넣음 (씬이 내려갔으면 무시)
        /// <param name="on">메모라이즈를 켰는지</param>
        void OnMemorizeModeChanged(bool on)
        {
            if (_view == null) return;
            _view.MemorizeBar.SetEditMode(on);
        }
        #endregion

        #region OnMemorizeNoChance - 오늘 메모라이즈 기회가 없는데 켜려 함 (코덱스 버튼 알림·N): '기회 없음' 토스트
        void OnMemorizeNoChance() => UIManager.Instance.ShowToast(CodexTable, MemorizeService.ResultKey(MemorizeResult.NoChance));
        #endregion

        #region OnRuneLearned - 남의 코덱스의 룬을 다 배움 (연구 캡슐 알림): 코덱스 캡슐이 그 룬을 익힘 (내 코덱스에 옮겨 적음. 바로 시전할 수 있음), 토스트
        /// <param name="rune">다 배운 룬</param>
        void OnRuneLearned(RuneSO rune)
        {
            _codex.LearnRune(rune);
            UIManager.Instance.ShowToast(CodexTable, ResearchLearnedKey, CodexService.RuneSpellName(rune));
        }
        #endregion

        #region OnSpellLearned - 남의 코덱스의 다중 룬 마법을 다 배움 (연구 캡슐 알림): 코덱스 캡슐에 등록 (내 코덱스에 옮겨 적음. 바로 시전할 수 있음), 토스트
        /// <param name="spell">다 배운 다중 룬 마법</param>
        void OnSpellLearned(SpellSO spell)
        {
            _codex.RegisterSpell(spell);
            UIManager.Instance.ShowToast(CodexTable, ResearchLearnedKey, spell.Name.GetLocalizedString());
        }
        #endregion
    }
}
