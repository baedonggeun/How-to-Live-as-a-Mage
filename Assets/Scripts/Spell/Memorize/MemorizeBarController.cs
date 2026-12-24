using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>메모라이즈 칸 줄 (화면 가운데 아래 6시. 숲 HUD·전초기지 캔버스, 코덱스를 펼쳐도 보임): 칸 11개에 단축키와 주문 이름을 보이고, 마나가 모자란 칸은 어둡게 (마나 회복처럼 마나가 안 드는 주문은 안 어두움), 양피지·조준 중인 칸은 테두리 (상태가 SetActive). 코덱스를 펼쳐 보는 동안(상태가 SetPagesOpen) 바꿀 수 있으면 칸마다 바꾸기 테두리, 칸을 끌어 다른 칸에 놓으면 자리를 바꾸고 우클릭하면 비움 (메모라이즈 캡슐로, 처음 바꾸면 기회를 씀). 칸 위 기회 글: 오늘 기회·바꾸면 씀·바꾸는 중. 칸은 메모라이즈 캡슐 알림으로, 어둠·기회 글·바꾸기 테두리는 매 프레임 보고 바뀔 때만 다시 씀</summary>
    public sealed class MemorizeBarController : MonoBehaviour
    {
        /// <summary>단축키 입력 액션 경로 (전역 액션, ` 1~9 0. 칸 순서 = 바인딩 순서. 여기선 키 이름만 읽음)</summary>
        const string MemorizeActionPath = "Player/Memorize";

        /// <summary>끌고 있는 칸 투명도</summary>
        const float DraggingAlpha = 0.4f;

        /// <summary>칸 단축키 글 키 ({0} 키 이름)</summary>
        const string KeyKey = "codex.memorize.key";

        /// <summary>룬 주문 이름 키 ({0} 룬 이름)</summary>
        const string RuneSpellKey = "codex.rune_spell";

        /// <summary>기회 글: 오늘 기회가 있음</summary>
        const string ChanceKey = "codex.memorize.chance";

        /// <summary>기회 글: 코덱스를 펼침, 칸을 바꾸면 기회를 씀</summary>
        const string ChanceEditKey = "codex.memorize.chance_edit";

        /// <summary>기회 글: 기회를 써서 바꾸는 중</summary>
        const string EditingKey = "codex.memorize.editing";

        /// <summary>코덱스 문구 테이블</summary>
        static readonly TableReference Table = "Codex";

        /// <summary>같은 줄의 참조 (인스펙터에서만 연결)</summary>
        [SerializeField] MemorizeBarView _view;

        /// <summary>만든 칸 (칸 번호 순서)</summary>
        readonly List<MemorizeSlotView> _slots = new();

        /// <summary>칸마다 지금 어둡게 보이는지 (바뀔 때만 다시 씀)</summary>
        readonly List<bool> _dimShown = new();

        /// <summary>메모라이즈 캡슐 (Bind ~ Unbind. 없으면 null)</summary>
        MemorizeService _memorize;

        /// <summary>마나 캡슐 (Bind ~ Unbind. 없으면 null)</summary>
        ManaService _mana;

        /// <summary>코덱스의 펼친 장을 보는 중인지 (상태가 넣음. 양피지를 띄운 동안은 아님)</summary>
        bool _pagesOpen;

        /// <summary>지금 바꾸기 테두리를 보이는지 (바뀔 때만 다시 씀)</summary>
        bool _editableShown;

        /// <summary>양피지·조준 중인 칸 (없으면 -1. 상태가 넣음)</summary>
        int _active = -1;

        /// <summary>끌고 있는 칸 (없으면 -1)</summary>
        int _dragging = -1;

        /// <summary>지금 보이는 기회 글 키 (숨겼으면 null)</summary>
        string _chanceShown;

        /// <summary>지금 칸을 바꿀 수 있는지 (코덱스를 펼쳤고 오늘 기회가 있거나 바꾸는 중)</summary>
        bool CanEditNow => _pagesOpen && _memorize != null && _memorize.CanEdit;

        #region Bind - 메모라이즈·마나 캡슐을 받아 (처음이면 칸을 만들고) 칸 알림을 구독하고 다 그림. 바꾸기·시전 표시는 끈 채 (씬이 준비될 때 상태가 부름)
        /// <param name="memorize">메모라이즈 캡슐</param>
        /// <param name="mana">마나 캡슐 (칸 어둠)</param>
        public void Bind(MemorizeService memorize, ManaService mana)
        {
            if (_view == null || _view.Slots == null || _view.SlotPrefab == null || _view.ChanceText == null)
            {
                Debug.LogError("[Memorize] MemorizeBarView·칸 자리·칸 프리팹·기회 글 연결 안 됨", this);
                return;
            }
            Unbind();
            _memorize = memorize ?? throw new ArgumentNullException(nameof(memorize));
            _mana = mana ?? throw new ArgumentNullException(nameof(mana));
            if (_slots.Count == 0) BuildSlots();
            _pagesOpen = false;
            _active = -1;
            _dragging = -1;
            _chanceShown = null;
            _view.ChanceText.gameObject.SetActive(false);
            _memorize.Changed += Refresh;
            Refresh();
        }
        #endregion

        #region Unbind - 칸 알림 구독 해제, 캡슐을 놓음 (상태를 나갈 때)
        public void Unbind()
        {
            if (_memorize != null) _memorize.Changed -= Refresh;
            _memorize = null;
            _mana = null;
        }
        #endregion

        #region SetPagesOpen - 코덱스의 펼친 장을 보는 중인지 (상태가 코덱스 알림을 받아 넣음): 바꾸기 테두리·기회 글을 맞춤, 끌던 칸은 놓음
        /// <param name="open">보는 중인지</param>
        public void SetPagesOpen(bool open)
        {
            _pagesOpen = open;
            _dragging = -1;
            if (_memorize == null) return;
            RefreshMarks();
            RefreshChance();
        }
        #endregion

        #region SetActive - 양피지·조준 중인 칸 테두리 (상태가 단축키로 시전을 시작하면 그 칸, 끝나면 -1)
        /// <param name="index">칸 번호 (없으면 -1)</param>
        public void SetActive(int index)
        {
            _active = index;
            if (_memorize != null) RefreshMarks();
        }
        #endregion

        #region Update - 받은 캡슐이 있으면 칸 어둠(마나)·기회 글(날이 바뀌면 사라짐)·바꾸기 테두리를 바뀔 때만 다시 씀
        void Update()
        {
            if (_memorize == null) return;
            RefreshDim(false);
            RefreshChance();
            if (CanEditNow != _editableShown) RefreshMarks();
        }
        #endregion

        #region OnDestroy - 씬이 내려가면 구독 해제
        void OnDestroy() => Unbind();
        #endregion

        #region BuildSlots - 칸을 칸 수만큼 만들고 입력 알림을 받음, 단축키 글은 바인딩 이름 (칸과 같이 지워져 구독 해제 안 함)
        void BuildSlots()
        {
            // 단축키 액션 (키 이름. 없으면 빈 글)
            InputAction action = InputSystem.actions.FindAction(MemorizeActionPath);
            if (action == null) Debug.LogError($"[Memorize] {MemorizeActionPath} 액션 없음");
            for (int i = 0; i < _memorize.SlotCount; i++)
            {
                // 만든 칸
                MemorizeSlotView slot = Instantiate(_view.SlotPrefab, _view.Slots);
                slot.Handler.Index = i;
                slot.Handler.DragStarted += OnDragStarted;
                slot.Handler.DragEnded += OnDragEnded;
                slot.Handler.Dropped += OnDropped;
                slot.Handler.RightClicked += OnRightClicked;
                // 이 칸 키 이름 (바인딩이 모자라면 빈 글)
                string key = action != null && i < action.bindings.Count ? action.GetBindingDisplayString(i) : string.Empty;
                SetText(slot.Key, Table, KeyKey, key);
                _slots.Add(slot);
                _dimShown.Add(false);
            }
        }
        #endregion

        #region Refresh - 칸마다 주문 이름(빈 칸은 숨김)·어둠·테두리·기회 글을 다 다시 씀 (메모라이즈 캡슐 알림)
        void Refresh()
        {
            if (_memorize == null) return;
            for (int i = 0; i < _slots.Count; i++)
            {
                // 이 칸
                MemorizeSlotView slot = _slots[i];
                // 칸에 주문이 있는지
                bool has = _memorize.TryGet(i, out SpellSO spell, out RuneSO rune);
                slot.Name.gameObject.SetActive(has);
                if (spell != null) SetText(slot.Name, spell.Name);
                else if (rune != null) SetText(slot.Name, Table, RuneSpellKey, rune.Name.GetLocalizedString());
            }
            RefreshDim(true);
            RefreshMarks();
            RefreshChance();
        }
        #endregion

        #region RefreshDim - 마나가 모자란 칸을 어둡게 (빈 칸·마나가 안 드는 주문은 안 어두움). force가 아니면 바뀐 칸만
        /// <param name="force">다 다시 쓸지</param>
        void RefreshDim(bool force)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                // 어둡게 할지
                bool dim = _memorize.TryGet(i, out SpellSO spell, out RuneSO rune) && !_mana.CanAfford(spell != null ? spell.ManaCost : rune.SoloManaCost);
                if (!force && dim == _dimShown[i]) continue;
                _dimShown[i] = dim;
                _slots[i].Dim.SetActive(dim);
            }
        }
        #endregion

        #region RefreshMarks - 시전 중 칸 테두리, 바꿀 수 있으면 바꾸기 테두리, 끄는 칸은 흐리게
        void RefreshMarks()
        {
            _editableShown = CanEditNow;
            for (int i = 0; i < _slots.Count; i++)
            {
                // 이 칸
                MemorizeSlotView slot = _slots[i];
                slot.Active.SetActive(i == _active);
                slot.Editable.SetActive(_editableShown);
                slot.Group.alpha = i == _dragging ? DraggingAlpha : 1f;
            }
        }
        #endregion

        #region RefreshChance - 칸 위 기회 글: 바꾸는 중 > (오늘 기회가 있으면) 코덱스를 펼쳤으면 '바꾸면 씀', 아니면 '오늘 기회' > 숨김. 바뀔 때만 다시 씀
        void RefreshChance()
        {
            // 보일 기회 글 키 (없으면 숨김)
            string key = _memorize.IsEditing ? EditingKey : !_memorize.HasChance ? null : _pagesOpen ? ChanceEditKey : ChanceKey;
            if (key == _chanceShown) return;
            _chanceShown = key;
            _view.ChanceText.gameObject.SetActive(key != null);
            if (key != null) SetText(_view.ChanceText, Table, key);
        }
        #endregion

        #region OnDragStarted - 칸을 끌기 시작: 바꿀 수 있고 주문이 든 칸이면 흐리게
        /// <param name="index">끈 칸 번호</param>
        void OnDragStarted(int index)
        {
            if (!CanEditNow || !_memorize.TryGet(index, out _, out _)) return;
            _dragging = index;
            RefreshMarks();
        }
        #endregion

        #region OnDragEnded - 끌기 끝: 흐린 칸을 되돌림
        void OnDragEnded()
        {
            if (_dragging < 0) return;
            _dragging = -1;
            if (_memorize != null) RefreshMarks();
        }
        #endregion

        #region OnDropped - 끈 칸을 이 칸에 놓음: 바꿀 수 있으면 두 칸 자리를 바꿈 (메모라이즈 캡슐 알림으로 다시 그림)
        /// <param name="from">끈 칸 번호</param>
        /// <param name="to">놓은 칸 번호</param>
        void OnDropped(int from, int to)
        {
            if (CanEditNow) _memorize.Swap(from, to);
        }
        #endregion

        #region OnRightClicked - 칸을 우클릭: 바꿀 수 있으면 비움 (메모라이즈 취소)
        /// <param name="index">우클릭한 칸 번호</param>
        void OnRightClicked(int index)
        {
            if (CanEditNow) _memorize.Clear(index);
        }
        #endregion

        #region SetText - 글자에 테이블 키·자리 값을 넣고 다시 읽음
        /// <param name="text">넣을 글자</param>
        /// <param name="table">문구 테이블</param>
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값 (없으면 비움)</param>
        static void SetText(LocalizeStringEvent text, TableReference table, string key, params object[] args)
        {
            // 글자의 String Reference
            var reference = text.StringReference;
            reference.Arguments = args != null && args.Length > 0 ? args : null;
            reference.SetReference(table, key);
            text.RefreshString();
        }
        #endregion

        #region SetText - 글자에 SO의 LocalizedString 테이블·키를 넣음 (SO 쪽은 읽기만, 자리 값 비움)
        /// <param name="text">넣을 글자</param>
        /// <param name="source">SO의 이름</param>
        static void SetText(LocalizeStringEvent text, LocalizedString source)
        {
            // 글자의 String Reference
            var reference = text.StringReference;
            reference.Arguments = null;
            reference.SetReference(source.TableReference, source.TableEntryReference);
            text.RefreshString();
        }
        #endregion
    }
}
