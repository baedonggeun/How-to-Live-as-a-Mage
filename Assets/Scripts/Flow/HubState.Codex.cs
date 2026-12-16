using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;

namespace Mage
{
    // 책상·손에 든 코덱스: 책상에 앉기·메모라이즈 키(N)와 코덱스·연구 알림 (연습 소리·메모라이즈 칸·토스트·다 배운 룬·마법)
    public sealed partial class HubState
    {
        /// <summary>주문 그리기 튜토리얼 id (책상 연습·따라 그리기에서 판정하면 배움, 직접 취소는 뺌)</summary>
        const string DrawTutorialId = "draw";

        /// <summary>코덱스 튜토리얼 id (손에 든 코덱스를 펼치면 배움)</summary>
        const string CodexTutorialId = "codex";

        /// <summary>룬·주문을 다 익혀 내 코덱스에 옮겨 적었을 때 토스트 키 ({0} 룬 주문·마법 이름, Codex 테이블)</summary>
        const string ResearchLearnedKey = "codex.toast.learned";

        /// <summary>코덱스 문구 테이블 (연구·메모라이즈 토스트)</summary>
        static readonly TableReference CodexTable = "Codex";

        #region UseDesk - 책상에 앉음: 조작·화면 글자를 끄고 책상 캡슐이 커서를 풀고 머리를 옮긴 뒤 코덱스를 엶 (코덱스·연구 캡슐과 메모라이즈를 켤 수 있는지 묻는 함수를 넘김. 메모라이즈 칸 줄은 보임). 메모라이즈(N)로 앉으면 펼치며 켬
        /// <param name="memorize">메모라이즈를 켜고 펼칠지 (N)</param>
        void UseDesk(bool memorize = false)
        {
            if (_desk.IsActive) return;
            SetControl(false);
            _view.Hud.SetActive(false);
            _desk.Sit(_codex, _research, () => _memorize.CanEdit, memorize);
        }
        #endregion

        #region OnMemorizeModeKey - 메모라이즈 키(N): 책상이면 책상 코덱스에서 켜고 끔, 손에 든 코덱스에서 켰으면 끔. 켤 때 오늘 기회가 없으면 '기회 없음' 토스트만. 있으면 펼친 코덱스에서 켜거나, 방 안이면 책상에 앉아 펼치며, 방 밖이면 손에 든 코덱스를 펼치며 켬. 조작이 꺼졌으면(문·잠·첫 도착 연출) 무시 (대화·창이 떠 있으면 입력 묶음이 꺼져 안 들어옴)
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnMemorizeModeKey(InputAction.CallbackContext context)
        {
            if (_view == null || _desk == null) return;
            if (_desk.ToggleMemorize()) return;
            if (!_view.Hands.isActiveAndEnabled) return;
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
            if (_inRoom && !_view.Hands.IsReading) UseDesk(true);
            else _view.Hands.StartMemorize();
        }
        #endregion

        #region OnDeskLeft - 책상에서 일어나기 연출이 끝남 (책상 캡슐 알림): 메모라이즈 바꾸기 끝, 화면 글자·조작 켬
        void OnDeskLeft()
        {
            if (_view == null) return;
            _memorize.EndEditing();
            _view.Hud.SetActive(true);
            SetControl(true);
        }
        #endregion

        #region OnReadingChanged - 손에 든 코덱스를 펼치거나 덮음 (손 알림): 펼친 동안 화면 글자를 숨김 (책상과 같게. 메모라이즈 칸 줄은 보임), 펼치면 코덱스 튜토리얼 배움, 덮으면 메모라이즈 바꾸기 끝 (Play를 끌 때처럼 화면 글자가 먼저 지워졌으면 무시)
        /// <param name="reading">펼쳤는지</param>
        void OnReadingChanged(bool reading)
        {
            if (_view == null || _view.Hud == null) return;
            _view.Hud.SetActive(!reading);
            if (reading) TutorialManager.Instance.MarkLearned(CodexTutorialId);
            else _memorize.EndEditing();
        }
        #endregion

        #region OnMemorizePicked - 책상·손에 든 코덱스에서 메모라이즈를 켠 채 주문을 누름 (코덱스 알림): 메모라이즈 캡슐에 넣고 (빈 칸 맨 앞) 결과 토스트 (넣음·칸이 다 참·이미 넣음·기회 없음)
        /// <param name="spell">누른 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">누른 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnMemorizePicked(SpellSO spell, RuneSO rune)
        {
            // 넣은 결과
            MemorizeResult result = _memorize.Memorize(spell, rune);
            UIManager.Instance.ShowToast(CodexTable, MemorizeService.ResultKey(result), spell != null ? spell.Name.GetLocalizedString() : CodexService.RuneSpellName(rune));
        }
        #endregion

        #region OnMemorizeModeChanged - 책상·손에 든 코덱스에서 메모라이즈를 켰는지가 바뀜 (코덱스 알림): 메모라이즈 칸 줄에 넣음 (씬이 내려갔으면 무시)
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

        #region OnPracticeCompleted - 책상·손에 든 코덱스의 연습·따라 그리기 마법진 완성 (코덱스 알림): 그 주문의 성공 사운드 (소리를 안 넣었으면 조용히 넘어감), 주문 그리기 배움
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

        #region OnRuneLearned - 남의 코덱스의 룬을 다 배움 (연구 캡슐 알림): 코덱스 캡슐이 그 룬을 익힘 (내 코덱스에 옮겨 적음), 토스트
        /// <param name="rune">다 배운 룬</param>
        void OnRuneLearned(RuneSO rune)
        {
            _codex.LearnRune(rune);
            UIManager.Instance.ShowToast(CodexTable, ResearchLearnedKey, CodexService.RuneSpellName(rune));
        }
        #endregion

        #region OnSpellLearned - 남의 코덱스의 다중 룬 마법을 다 배움 (연구 캡슐 알림): 코덱스 캡슐에 등록 (내 코덱스에 옮겨 적음), 토스트
        /// <param name="spell">다 배운 다중 룬 마법</param>
        void OnSpellLearned(SpellSO spell)
        {
            _codex.RegisterSpell(spell);
            UIManager.Instance.ShowToast(CodexTable, ResearchLearnedKey, spell.Name.GetLocalizedString());
        }
        #endregion
    }
}
