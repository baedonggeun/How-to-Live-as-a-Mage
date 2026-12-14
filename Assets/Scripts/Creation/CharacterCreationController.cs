using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using Object = UnityEngine.Object;

namespace Mage
{
    /// <summary>캐릭터 생성 확정을 막는 이유</summary>
    public enum CharacterCreationBlock
    {
        /// <summary>막는 것 없음 (확정할 수 있음)</summary>
        None,

        /// <summary>이름이 비었음</summary>
        NameEmpty,

        /// <summary>고른 룬이 모자람</summary>
        RunesMissing,

        /// <summary>첫 획득 코덱스를 안 고름</summary>
        CodexMissing,
    }

    /// <summary>캐릭터 생성 캡슐 (MonoBehaviour 아님. CharacterCreationState가 만들고 이음): 생성 화면 참조·룬 목록·첫 획득 코덱스 목록을 받아 이름 칸 규칙(12자, 서식 태그 글자 막기)을 걸고, 2단계 룬마다 카드를 만들어(이름·그림·툴팁) 고른 수를 보이고 다 고르면 안 고른 카드를 잠금. 1단계 룬은 카드 없이 다 익힘. 첫 획득 코덱스마다 카드를 만들어(이름·실린 룬·주문 툴팁) 하나만 고르게 함. 확정 검사·이름·익힐 룬(1단계 전부 + 고른 2단계)·고른 코덱스를 알려 줌. 토스트·확인창·판 데이터는 상태가 함</summary>
    public sealed class CharacterCreationController
    {
        /// <summary>이름 최대 글자 수</summary>
        public const int NameMaxLength = 12;

        /// <summary>캐릭터 생성에서 고를 2단계 룬 수</summary>
        public const int StartRuneCount = 3;

        /// <summary>다 익히는 룬 단계</summary>
        const int StarterTier = 1;

        /// <summary>카드로 골라 익히는 룬 단계</summary>
        const int ChoiceTier = 2;

        /// <summary>코덱스 카드 툴팁 설명 키 ({0} 실린 룬 목록, {1} 실린 주문 목록)</summary>
        const string CodexTipKey = "creation.codex_tip";

        /// <summary>생성 화면 문구 테이블 (코덱스 툴팁)</summary>
        static readonly TableReference Table = "Creation";

        /// <summary>생성 화면 참조</summary>
        readonly CharacterCreationView _view;

        /// <summary>만든 카드와 그 룬 (룬 목록 순서)</summary>
        readonly List<(RuneCardView card, RuneSO rune)> _cards = new();

        /// <summary>카드 없이 다 익히는 1단계 룬 (룬 목록 순서)</summary>
        readonly List<RuneSO> _starters = new();

        /// <summary>만든 첫 획득 코덱스 카드와 그 코덱스 (목록 순서)</summary>
        readonly List<(CodexCardView card, OtherCodexSO codex)> _codexCards = new();

        /// <summary>앞뒤 공백을 지운 이름</summary>
        public string PlayerName => _view.NameInput.text.Trim();

        #region CharacterCreationController - 생성 화면 참조·룬 목록·첫 획득 코덱스 목록을 받아 이름 칸 규칙을 걸고 룬 카드·코덱스 카드를 만든 뒤 고른 수를 보임
        /// <param name="view">생성 화면 참조</param>
        /// <param name="runes">룬 전부 (DataManager 순서, 빈 칸은 건너뜀)</param>
        /// <param name="codices">첫 획득 코덱스 (이 순서로 카드, 빈 칸은 건너뜀)</param>
        /// <param name="runesOf">코덱스에 실린 룬을 주는 함수 (상태가 넘김. 툴팁)</param>
        public CharacterCreationController(CharacterCreationView view, IReadOnlyList<RuneSO> runes, IReadOnlyList<OtherCodexSO> codices, Func<OtherCodexSO, IReadOnlyList<RuneSO>> runesOf)
        {
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            if (codices == null) throw new ArgumentNullException(nameof(codices));
            if (runesOf == null) throw new ArgumentNullException(nameof(runesOf));
            _view.NameInput.characterLimit = NameMaxLength;
            _view.NameInput.onValidateInput = FilterNameChar;
            CreateCards(runes);
            CreateCodexCards(codices, runesOf);
            RefreshSelection();
        }
        #endregion

        #region Check - 확정을 막는 이유: 이름이 비었으면 NameEmpty, 고른 룬 수가 정해진 수가 아니면 RunesMissing, 코덱스를 안 골랐으면 CodexMissing, 아니면 None
        public CharacterCreationBlock Check()
        {
            if (PlayerName.Length == 0) return CharacterCreationBlock.NameEmpty;
            if (CountSelected() != StartRuneCount) return CharacterCreationBlock.RunesMissing;
            return ChosenCodex() == null ? CharacterCreationBlock.CodexMissing : CharacterCreationBlock.None;
        }
        #endregion

        #region ChosenCodex - 고른 첫 획득 코덱스 (없으면 null)
        public OtherCodexSO ChosenCodex()
        {
            foreach (var (card, codex) in _codexCards)
                if (card.Toggle.isOn) return codex;
            return null;
        }
        #endregion

        #region ChosenRunes - 익힐 룬: 1단계 룬 전부 + 고른 2단계 룬 (룬 목록·카드 순서, 복사본)
        public RuneSO[] ChosenRunes()
        {
            // 익힐 룬 (1단계 먼저)
            var chosen = new List<RuneSO>(_starters);
            foreach (var (card, rune) in _cards)
                if (card.Toggle.isOn) chosen.Add(rune);
            return chosen.ToArray();
        }
        #endregion

        #region CreateCards - 1단계 룬은 다 익힐 룬으로 적고, 2단계 룬마다 카드를 만들어 이름·그림을 넣고 이름·설명은 툴팁으로, 켜고 끌 때 고른 수를 다시 셈
        /// <param name="runes">룬 전부 (빈 칸은 건너뜀)</param>
        void CreateCards(IReadOnlyList<RuneSO> runes)
        {
            if (_view.RuneCardPrefab == null || _view.RuneGrid == null)
            {
                Debug.LogError("[Creation] 카드 프리팹·카드 자리 연결 안 됨");
                return;
            }
            foreach (var rune in runes)
            {
                // 빈 칸은 DataManager가 이미 에러를 남김
                if (rune == null) continue;
                if (rune.Tier == StarterTier)
                {
                    _starters.Add(rune);
                    continue;
                }
                if (rune.Tier != ChoiceTier) continue;
                // 이 룬의 카드 (생성 씬 카드 자리 아래라 씬과 같이 지워짐)
                RuneCardView card = Object.Instantiate(_view.RuneCardPrefab, _view.RuneGrid);
                card.name = rune.Id;
                // SO의 LocalizedString을 같이 쓰지 않게 테이블·키만 넣음
                card.NameText.StringReference.SetReference(rune.Name.TableReference, rune.Name.TableEntryReference);
                card.Tooltip.Set(rune.Name, rune.Description);
                card.Icon.sprite = rune.Icon;
                card.Icon.enabled = rune.Icon != null;
                card.Toggle.SetIsOnWithoutNotify(false);
                card.Toggle.onValueChanged.AddListener(OnCardToggled);
                _cards.Add((card, rune));
            }
        }
        #endregion

        #region CreateCodexCards - 첫 획득 코덱스마다 카드를 만들어 이름을 넣고 이름·실린 룬·주문을 툴팁으로, 켜면 다른 코덱스 카드를 끔 (하나만)
        /// <param name="codices">첫 획득 코덱스 (빈 칸은 건너뜀)</param>
        /// <param name="runesOf">코덱스에 실린 룬을 주는 함수</param>
        void CreateCodexCards(IReadOnlyList<OtherCodexSO> codices, Func<OtherCodexSO, IReadOnlyList<RuneSO>> runesOf)
        {
            if (_view.CodexCardPrefab == null || _view.CodexGrid == null)
            {
                Debug.LogError("[Creation] 코덱스 카드 프리팹·카드 자리 연결 안 됨");
                return;
            }
            foreach (OtherCodexSO codex in codices)
            {
                // 빈 칸은 DataManager가 이미 에러를 남김
                if (codex == null) continue;
                // 이 코덱스의 카드 (생성 씬 카드 자리 아래라 씬과 같이 지워짐)
                CodexCardView card = Object.Instantiate(_view.CodexCardPrefab, _view.CodexGrid);
                card.name = codex.Id;
                // SO의 LocalizedString을 같이 쓰지 않게 테이블·키만 넣음
                card.NameText.StringReference.SetReference(codex.Name.TableReference, codex.Name.TableEntryReference);
                // 툴팁 설명: 실린 룬·주문 목록 (지금 언어)
                var tip = new LocalizedString(Table, CodexTipKey)
                {
                    Arguments = new object[]
                    {
                        TextListCalculator.Join(runesOf(codex).Select(rune => rune.Name.GetLocalizedString())),
                        TextListCalculator.Join(codex.Spells.Where(spell => spell != null).Select(spell => spell.Name.GetLocalizedString())),
                    },
                };
                card.Tooltip.Set(codex.Name, tip);
                card.Toggle.SetIsOnWithoutNotify(false);
                // 누를 때 쓸 카드 (반복 변수를 붙잡지 않게)
                CodexCardView picked = card;
                card.Toggle.onValueChanged.AddListener(isOn => OnCodexToggled(picked, isOn));
                _codexCards.Add((card, codex));
            }
        }
        #endregion

        #region OnCodexToggled - 코덱스 카드를 켜면 다른 코덱스 카드를 끔 (하나만 고름)
        /// <param name="picked">켜거나 끈 카드</param>
        /// <param name="isOn">켜졌는지</param>
        void OnCodexToggled(CodexCardView picked, bool isOn)
        {
            if (!isOn) return;
            foreach (var (card, _) in _codexCards)
                if (card != picked) card.Toggle.SetIsOnWithoutNotify(false);
        }
        #endregion

        #region OnCardToggled - 카드를 켜거나 끄면 고른 수·잠금을 다시 맞춤
        /// <param name="isOn">켜졌는지 (안 씀, 카드 전부를 다시 셈)</param>
        void OnCardToggled(bool isOn) => RefreshSelection();
        #endregion

        #region RefreshSelection - 고른 수 표시, 정해진 수를 다 고르면 안 고른 카드 잠금
        void RefreshSelection()
        {
            // 지금 고른 수
            int count = CountSelected();
            // 다 골랐는지
            bool full = count >= StartRuneCount;
            foreach (var (card, _) in _cards)
                card.Toggle.interactable = card.Toggle.isOn || !full;
            _view.RuneCountText.StringReference.Arguments = new object[] { count, StartRuneCount };
            _view.RuneCountText.RefreshString();
        }
        #endregion

        #region CountSelected - 켜진 카드 수
        int CountSelected()
        {
            // 켜진 카드 수
            int count = 0;
            foreach (var (card, _) in _cards)
                if (card.Toggle.isOn) count++;
            return count;
        }
        #endregion

        #region FilterNameChar - 이름에 TMP 서식 태그 글자(<, >)가 들어가지 않게 막음
        /// <param name="text">지금까지 입력된 이름</param>
        /// <param name="charIndex">넣을 위치</param>
        /// <param name="addedChar">넣으려는 글자</param>
        static char FilterNameChar(string text, int charIndex, char addedChar) =>
            addedChar == '<' || addedChar == '>' ? '\0' : addedChar;
        #endregion
    }
}
