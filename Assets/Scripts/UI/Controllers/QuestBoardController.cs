using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>임무 게시판 창: 맨 위 받은 의뢰 칸(지금 보고하면 어떻게 되는지·남은 기간), 이번 주 의뢰 카드(이름·설명·원정·마감날·보상, 받기·바꾸기·보고 먼저). 누르면 상태가 준 할 일을 부르고, 상태가 새 내용으로 다시 띄움. 게시판 내용은 상태가 넘김. 여닫기에 따른 일시정지는 UIManager</summary>
    public sealed class QuestBoardController : MonoBehaviour
    {
        /// <summary>받기 버튼 글자 키 (받은 의뢰가 없을 때)</summary>
        const string TakeKey = "hub.board.take";

        /// <summary>바꾸기 버튼 글자 키 (받은 의뢰가 소탕 중이고 기간 안)</summary>
        const string SwitchKey = "hub.board.switch";

        /// <summary>보고 먼저 버튼 글자 키 (받은 의뢰가 끝났거나 기간 지남. 못 누름)</summary>
        const string ReportFirstKey = "hub.board.report_first";

        /// <summary>받은 의뢰 칸 제목 키</summary>
        const string HeldKey = "hub.board.held";

        /// <summary>받은 의뢰가 없을 때 칸 제목 키</summary>
        const string HeldNoneKey = "hub.board.held_none";

        /// <summary>이번 주 의뢰 칸 제목 키</summary>
        const string WeekKey = "hub.board.week";

        /// <summary>이번 주 의뢰가 더 없을 때 칸 제목 키</summary>
        const string WeekNoneKey = "hub.board.week_none";

        /// <summary>원정·마감날·보상 줄 키 ({0} 원정 일, {1} 마감날, {2} 금화, {3} 보상 연구 종류)</summary>
        const string InfoKey = "hub.board.info";

        /// <summary>보상 연구 종류: 룬 주문 연구 키</summary>
        const string RewardRuneKey = "hub.board.reward_rune";

        /// <summary>보상 연구 종류: 다중 룬 마법 연구 키</summary>
        const string RewardMagicKey = "hub.board.reward_magic";

        /// <summary>보상 연구 종류: 없음 키 (줄 연구가 남지 않음)</summary>
        const string RewardNoneKey = "hub.board.reward_none";

        /// <summary>받은 의뢰 상태: 남은 기간 키 ({0} 일)</summary>
        const string LeftKey = "hub.board.left";

        /// <summary>받은 의뢰 상태: 소탕 끝냄 키</summary>
        const string ClearedKey = "hub.board.cleared";

        /// <summary>받은 의뢰 상태: 기간 지남 키</summary>
        const string LateKey = "hub.board.late";

        /// <summary>게시판 창 문구 테이블</summary>
        static readonly TableReference Table = "Hub";

        /// <summary>같은 창의 참조 (인스펙터에서만 연결)</summary>
        [SerializeField] QuestBoardView _view;

        /// <summary>지금 만든 카드</summary>
        readonly List<QuestCardView> _cards = new();

        /// <summary>받기·바꾸기를 누르면 할 일 (상태가 의뢰 캡슐로 받음). 창이 닫혀 있으면 null</summary>
        Action<QuestSO> _onTake;

        /// <summary>창이 떠 있는지</summary>
        public bool IsOpen => gameObject.activeSelf;

        /// <summary>닫기 버튼을 누름 (UIManager가 받아 창을 닫음)</summary>
        public event Action CloseClicked;

        #region Awake - 연결 확인, 닫기 버튼 연결 (처음 켜질 때 한 번)
        void Awake()
        {
            if (_view == null)
            {
                Debug.LogError("[Board] QuestBoardView 연결 안 됨", this);
                return;
            }
            _view.CloseButton.onClick.AddListener(() => CloseClicked?.Invoke());
        }
        #endregion

        #region Show - 게시판 내용과 할 일을 받아 창을 켜고 카드를 다시 만듦 (떠 있으면 내용만 바꿈): 받은 의뢰 칸, 이번 주 의뢰 카드 (버튼은 받은 의뢰가 없으면 받기, 바꿀 수 있으면 바꾸기, 아니면 보고 먼저)
        /// <param name="spec">게시판에 보일 것</param>
        /// <param name="onTake">받기·바꾸기를 누르면 할 일</param>
        public void Show(QuestBoardSpec spec, Action<QuestSO> onTake)
        {
            if (_view == null)
            {
                Debug.LogError("[Board] QuestBoardView 연결 안 됨", this);
                return;
            }
            _onTake = onTake ?? throw new ArgumentNullException(nameof(onTake));
            gameObject.SetActive(true);
            ClearCards();
            SetText(_view.HeldLabel, spec.Held != null ? HeldKey : HeldNoneKey);
            if (spec.Held != null) AddHeldCard(spec);
            SetText(_view.BoardLabel, spec.Board.Count > 0 ? WeekKey : WeekNoneKey);
            // 카드 버튼 글자 키
            string buttonKey = spec.Held == null ? TakeKey : spec.CanTake ? SwitchKey : ReportFirstKey;
            foreach (QuestPostEntry post in spec.Board) AddBoardCard(spec, post, buttonKey);
        }
        #endregion

        #region Hide - 창을 끄고 카드·할 일을 비움
        public void Hide()
        {
            ClearCards();
            _onTake = null;
            gameObject.SetActive(false);
        }
        #endregion

        #region FillCard - 카드 하나를 만들어 의뢰 이름·설명·원정·마감날·보상 줄을 채움
        /// <param name="list">카드를 넣을 자리</param>
        /// <param name="post">보일 의뢰와 마감날</param>
        /// <param name="spec">게시판에 보일 것 (줄 연구가 남았는지)</param>
        QuestCardView FillCard(RectTransform list, QuestPostEntry post, QuestBoardSpec spec)
        {
            // 보일 의뢰
            QuestSO quest = post.Quest;
            // 이 의뢰의 카드
            QuestCardView card = Instantiate(_view.CardPrefab, list);
            card.Title.StringReference.SetReference(quest.Title.TableReference, quest.Title.TableEntryReference);
            card.Description.StringReference.SetReference(quest.Description.TableReference, quest.Description.TableEntryReference);
            // 보상 연구 종류 키 (접수원이 주는 순서: 어려운 의뢰는 다중 룬 마법 먼저, 없으면 룬 주문)
            string rewardKey = quest.MagicReward && spec.MagicLeft ? RewardMagicKey : spec.RuneLeft ? RewardRuneKey : RewardNoneKey;
            // 보상 연구 종류 (지금 언어)
            string reward = new LocalizedString(Table, rewardKey).GetLocalizedString();
            SetText(card.Info, InfoKey, quest.Days, post.LastDay, quest.RewardGold, reward);
            _cards.Add(card);
            return card;
        }
        #endregion

        #region AddHeldCard - 받은 의뢰 칸: 카드 + 상태 줄 (소탕 중이면 남은 기간, 끝냈으면 보고, 지났으면 기간 지남), 버튼 없음
        /// <param name="spec">게시판에 보일 것 (받은 의뢰·지금 보고하면 어떻게 되는지·남은 기간)</param>
        void AddHeldCard(QuestBoardSpec spec)
        {
            // 받은 의뢰 카드
            QuestCardView card = FillCard(_view.HeldList, spec.Held, spec);
            card.Button.gameObject.SetActive(false);
            card.Status.gameObject.SetActive(true);
            switch (spec.HeldStatus)
            {
                case QuestReport.Success: SetText(card.Status, ClearedKey); break;
                case QuestReport.Failed: SetText(card.Status, LateKey); break;
                default: SetText(card.Status, LeftKey, spec.DaysLeft); break;
            }
        }
        #endregion

        #region AddBoardCard - 이번 주 의뢰 카드: 카드 + 버튼 (받기·바꾸기·보고 먼저), 상태 줄 없음
        /// <param name="spec">게시판에 보일 것 (버튼을 누를 수 있는지)</param>
        /// <param name="post">게시판 의뢰와 마감날</param>
        /// <param name="buttonKey">버튼 글자 키</param>
        void AddBoardCard(QuestBoardSpec spec, QuestPostEntry post, string buttonKey)
        {
            // 게시판 의뢰 카드
            QuestCardView card = FillCard(_view.List, post, spec);
            card.Status.gameObject.SetActive(false);
            card.ButtonLabel.StringReference.SetReference(Table, buttonKey);
            card.Button.interactable = spec.CanTake;
            // 누를 때 쓸 의뢰 (반복 변수를 붙잡지 않게)
            QuestSO picked = post.Quest;
            card.Button.onClick.AddListener(() => _onTake?.Invoke(picked));
        }
        #endregion

        #region SetText - 이 창 테이블의 키와 자리 값을 넣고 글자 갱신 (자리 값이 없으면 비움)
        /// <param name="text">넣을 글자</param>
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값</param>
        static void SetText(LocalizeStringEvent text, string key, params object[] args)
        {
            // 글자의 String Reference
            var reference = text.StringReference;
            reference.SetReference(Table, key);
            reference.Arguments = args != null && args.Length > 0 ? args : null;
            text.RefreshString();
        }
        #endregion

        #region ClearCards - 만든 카드를 지움 (누른 버튼의 onClick 안에서 불려도 프레임 끝에 지워짐)
        void ClearCards()
        {
            foreach (QuestCardView card in _cards)
                if (card != null) Destroy(card.gameObject);
            _cards.Clear();
        }
        #endregion
    }
}
