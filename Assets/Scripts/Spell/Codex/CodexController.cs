using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>코덱스 (마법사가 늘 들고 다니는 책이자 주문 도감. 방에선 책상 위에 덮어 두고 앉으면 쓰고, 밖에선 왼손에 들고 펼쳐 봄): 책상에선 덮인 표지를 누르면 왼쪽으로 펼치고, 손에선 바로 펼침. 탭은 룬 주문·다중 룬 마법(장마다 하나, 완성된 마법진, 장 바깥 끝 띠로 넘김, 다중 룬 마법은 묶음 드롭다운)·주문 연습(목록 + 마법진 그리기 패드, 연습·메모라이즈·마법 발동 모드 중 하나)·연구(가진 연구를 읽고 따라 그려 한 부분씩 익힘, CodexController.Research.cs). 익힌 룬·등록한 마법만 나옴. 연구 인정은 연구 캡슐이 하고, 연습·따라 그리기 완성은 PracticeCompleted, 메모라이즈 완성은 MemorizeDrawn, 마법 발동 완성은 MagicCast로 알림 (소리·튜토리얼·토스트·메모라이즈·시전은 상태가 함). 메모라이즈 모드로 펼쳤는지는 MemorizeModeChanged로 알림 (상태가 메모라이즈 칸 줄에). 패드 갈무리 중엔 입력을 막고 못 덮음. 표지 마법진은 CodexEmblemCalculator, 장·패드 마법진은 MagicCircleLayoutCalculator</summary>
    public sealed partial class CodexController : MonoBehaviour
    {
        /// <summary>펼친 책 탭</summary>
        enum Tab
        {
            /// <summary>익힌 룬 주문 (장마다 하나)</summary>
            Runes,

            /// <summary>등록한 다중 룬 마법 (룬 수 묶음, 장마다 하나)</summary>
            Magic,

            /// <summary>주문 연습 (왼쪽 목록, 오른쪽 그리기 칸)</summary>
            Practice,

            /// <summary>연구 (왼쪽 가진 연구, 오른쪽 읽기 장·따라 그리기)</summary>
            Research,
        }

        /// <summary>주문 연습 모드</summary>
        enum PracticeMode
        {
            /// <summary>연습 (완성해도 시전 안 함)</summary>
            Practice,

            /// <summary>메모라이즈 (완성하면 단축키 칸에 넣음. 오늘 기회가 있거나 바꾸는 중일 때만)</summary>
            Memorize,

            /// <summary>마법 발동 (완성하면 시전. 숲에서만)</summary>
            Cast,
        }

        /// <summary>장 하나 (룬 주문 또는 다중 룬 마법). 빈 장은 null</summary>
        sealed class PageEntry
        {
            /// <summary>룬 주문의 룬 (다중 룬 마법이면 null)</summary>
            public RuneSO Rune;

            /// <summary>다중 룬 마법 (룬 주문이면 null)</summary>
            public SpellSO Spell;

            /// <summary>다중 룬 마법의 룬 수 (룬 주문이면 0)</summary>
            public int RuneCount;
        }

        /// <summary>다중 룬 마법 묶음의 최대 룬 수 (1룬 ~ 8룬 마법)</summary>
        const int MaxRuneCount = 8;

        /// <summary>룬 주문 이름 키 ({0} 룬 이름)</summary>
        const string RuneSpellKey = "codex.rune_spell";

        /// <summary>룬 주문 묶음 이름 키</summary>
        const string RunesCategoryKey = "codex.category.runes";

        /// <summary>다중 룬 마법 묶음 이름 키 ({0} 룬 수)</summary>
        const string MagicCategoryKey = "codex.category.magic";

        /// <summary>필요한 룬 키 ({0} 룬 목록)</summary>
        const string RunesKey = "codex.runes";

        /// <summary>쪽 번호 키 ({0} 쪽)</summary>
        const string PageKey = "codex.page";

        /// <summary>룬 주문 탭이 비었을 때 키</summary>
        const string EmptyRunesKey = "codex.empty.runes";

        /// <summary>다중 룬 마법 탭이 비었을 때 키</summary>
        const string EmptyMagicKey = "codex.empty.magic";

        /// <summary>코덱스 문구 테이블</summary>
        static readonly TableReference Table = "Codex";

        /// <summary>같은 책의 참조 (인스펙터에서만 연결)</summary>
        [SerializeField] CodexView _view;

        /// <summary>장 넘김·표지 여닫기 연출 (인스펙터에서만 연결)</summary>
        [SerializeField] PageFlipSequence _flip;

        /// <summary>지금 만든 연습 목록 항목 (묶음 제목 포함)</summary>
        readonly List<TutorialListItemView> _listItems = new();

        /// <summary>지금 만든 묶음 드롭다운 항목</summary>
        readonly List<TutorialListItemView> _categoryItems = new();

        /// <summary>룬 주문 탭 장 (짝수 개, 빈 장은 null)</summary>
        readonly List<PageEntry> _runePages = new();

        /// <summary>다중 룬 마법 탭 장 (룬 수 순서, 묶음마다 왼쪽 장에서 시작, 짝수 개, 빈 장은 null)</summary>
        readonly List<PageEntry> _magicPages = new();

        /// <summary>다중 룬 마법 묶음 → 첫 장 번호 (마법이 있는 묶음만)</summary>
        readonly Dictionary<int, int> _magicStart = new();

        /// <summary>익힌 룬·등록한 마법을 맡는 코덱스 캡슐 (앉아 있는 동안. 일어나면 null)</summary>
        CodexService _codex;

        /// <summary>가진 남의 코덱스·공부를 맡는 연구 캡슐 (앉아 있는 동안. 일어나면 null)</summary>
        ResearchService _research;

        /// <summary>연구 탭에서 펼친 남의 코덱스 (없으면 null)</summary>
        OtherCodexSO _researchCodex;

        /// <summary>연구 탭에서 고른 룬 주문·다중 룬 마법 (없으면 null)</summary>
        PageEntry _researchItem;

        /// <summary>연구 따라 그리기 중인지 (주문 연습 칸을 빌려 씀)</summary>
        bool _tracing;

        /// <summary>일어나기를 누르면 할 일 (상태가 넘김)</summary>
        Action _onLeave;

        /// <summary>지금 탭</summary>
        Tab _tab;

        /// <summary>지금 펼침 번호 (0부터, 왼쪽 장 = 2×펼침)</summary>
        int _spread;

        /// <summary>책이 펼쳐져 있는지</summary>
        bool _bookOpen;

        /// <summary>여닫기·장 넘김 연출 중인지 (그동안 입력 무시)</summary>
        bool _busy;

        /// <summary>도는 연출 (상태를 나갈 때 멈춤). 없으면 null</summary>
        Coroutine _routine;

        /// <summary>주문 연습 모드</summary>
        PracticeMode _mode;

        /// <summary>'마법 발동'을 쓸 수 있는지 (Open이 받음. 숲의 손 코덱스만)</summary>
        bool _canCast;

        /// <summary>'메모라이즈'를 쓸 수 있는지 묻는 함수 (Open이 받음. 오늘 기회가 있거나 바꾸는 중. 없으면 null)</summary>
        Func<bool> _canMemorize;

        /// <summary>마지막으로 알린 '메모라이즈 모드로 펼침'</summary>
        bool _memorizeShown;

        /// <summary>현장 시전(조준·갈무리)이 코덱스 입력을 막는 중인지</summary>
        bool _castBlocked;

        /// <summary>현장 시전 막기가 풀린 프레임 (그 프레임의 발사 클릭으로 새 그리기가 시작되지 않게). 없으면 -1</summary>
        int _unblockedFrame = -1;

        /// <summary>앉아서 쓰는 중인지 (입력을 켬)</summary>
        bool _seated;

        /// <summary>마법진 장식 획 (표지를 채울 때 룬 전부로 만듦)</summary>
        IReadOnlyList<Vector2[]> _decoration = Array.Empty<Vector2[]>();

        /// <summary>장을 보이는 탭인지 (룬 주문·다중 룬 마법)</summary>
        bool IsPageTab => _tab == Tab.Runes || _tab == Tab.Magic;

        /// <summary>앉아서 쓰는 중인지 (Open ~ Close)</summary>
        public bool IsOpen => _codex != null;

        /// <summary>여닫기·장 넘김 연출 중인지</summary>
        public bool IsBusy => _busy;

        /// <summary>주문 연습에서 그리는 중인지 (Esc를 그리기 취소로 씀)</summary>
        public bool IsCasting => _view != null && _view.Draw.IsCasting;

        /// <summary>'마법 발동' 모드로 그리는 중인지 (Esc는 취소 대신 일시정지 메뉴, 그림은 남음)</summary>
        public bool IsCastDrawing => IsCasting && !_tracing && _mode == PracticeMode.Cast && _canCast;

        /// <summary>'메모라이즈'를 쓸 수 있는지</summary>
        bool CanMemorize => _canMemorize != null && _canMemorize();

        /// <summary>그리기 패드 갈무리 중인지 (그동안 못 덮음)</summary>
        public bool IsLocked => _view != null && _view.Draw.IsLocked;

        /// <summary>주문 연습·연구 따라 그리기 마법진 완성 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 소리·튜토리얼을 맡음</summary>
        public event Action<SpellSO, RuneSO> PracticeCompleted;

        /// <summary>'마법 발동' 마법진 완성 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 현장 시전에 넘김</summary>
        public event Action<SpellSO, RuneSO> MagicCast;

        /// <summary>'메모라이즈' 마법진 완성 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 메모라이즈 캡슐에 넣음</summary>
        public event Action<SpellSO, RuneSO> MemorizeDrawn;

        /// <summary>메모라이즈 모드로 펼쳤는지가 바뀜 (펼친 동안 메모라이즈 모드면 true). 상태가 메모라이즈 칸 줄에 넣음</summary>
        public event Action<bool> MemorizeModeChanged;

        #region Awake - 연결 확인, 버튼·모드 토글·패드 갈무리 연결 (처음 한 번), 덮인 책으로 두고 입력을 막음 (책상에 앉으면 Open)
        void Awake()
        {
            if (_view == null || _flip == null)
            {
                Debug.LogError("[Codex] CodexView·PageFlipSequence 연결 안 됨", this);
                return;
            }
            _view.RunesTab.onClick.AddListener(() => ShowTab(Tab.Runes));
            _view.MagicTab.onClick.AddListener(() => ShowTab(Tab.Magic));
            _view.PracticeTab.onClick.AddListener(() => ShowTab(Tab.Practice));
            _view.ResearchTab.onClick.AddListener(() => ShowTab(Tab.Research));
            _view.ResearchTrace.onClick.AddListener(StartTrace);
            _view.LeaveButton.onClick.AddListener(() => _onLeave?.Invoke());
            _view.CoverButton.onClick.AddListener(() => OpenBook(Tab.Runes));
            _view.PrevStrip.onClick.AddListener(() => TurnPage(-1));
            _view.NextStrip.onClick.AddListener(() => TurnPage(1));
            _view.CategoryButton.onClick.AddListener(ToggleCategories);
            _view.CategoryBlocker.onClick.AddListener(HideCategories);
            _view.PracticeMode.onValueChanged.AddListener(on => { if (on) SetMode(PracticeMode.Practice); });
            _view.MemorizeMode.onValueChanged.AddListener(on => { if (on) SetMode(PracticeMode.Memorize); });
            _view.CastMode.onValueChanged.AddListener(on => { if (on) SetMode(PracticeMode.Cast); });
            _view.Draw.Locked += _ => RefreshInput();
            _view.Draw.Unlocked += RefreshInput;
            ResetClosed();
            SetSeated(false);
        }
        #endregion

        #region ShowCover - 표지를 채움: 가운데 코덱스 이름('{플레이어}'s Codex'), 마법진 (원 셋 + 육망성 + 둘레 룬 그림). 장·그리기 패드의 마법진 장식도 만듦. 씬이 준비될 때 상태가 부름
        /// <param name="playerName">플레이어 이름</param>
        /// <param name="runes">룬 전부 (둘레에 그릴 룬 그림, 마법진 장식 띠)</param>
        public void ShowCover(string playerName, IReadOnlyList<RuneSO> runes)
        {
            if (_view == null) return;
            _view.CoverName.StringReference.Arguments = new object[] { playerName ?? string.Empty };
            _view.CoverName.RefreshString();
            _view.Emblem.SetStrokes(CodexEmblemCalculator.Build(runes), true);
            _decoration = MagicCircleLayoutCalculator.Decoration(runes);
            _view.Draw.SetDecoration(_decoration);
        }
        #endregion

        #region Open - 앉아서 쓰기 시작: 코덱스·연구 캡슐과 '마법 발동'·'메모라이즈'를 쓸 수 있는지 받아 장을 만들고 입력을 켬 (지금 모드를 못 쓰면 연습 모드로), 메모라이즈 모드인지 알림. 책은 덮인 채 (표지를 누르면 펼침)
        /// <param name="codex">익힌 룬·등록한 마법을 맡는 코덱스 캡슐</param>
        /// <param name="research">가진 연구·공부를 맡는 연구 캡슐</param>
        /// <param name="onLeave">일어나기를 누르면 할 일</param>
        /// <param name="canCast">'마법 발동'을 쓸 수 있는지 (숲의 손 코덱스만 true)</param>
        /// <param name="canMemorize">'메모라이즈'를 쓸 수 있는지 묻는 함수 (오늘 기회가 있거나 바꾸는 중)</param>
        public void Open(CodexService codex, ResearchService research, Action onLeave, bool canCast, Func<bool> canMemorize)
        {
            if (_view == null) return;
            _codex = codex ?? throw new ArgumentNullException(nameof(codex));
            _research = research ?? throw new ArgumentNullException(nameof(research));
            _onLeave = onLeave;
            _canCast = canCast;
            _canMemorize = canMemorize;
            if ((_mode == PracticeMode.Cast && !canCast) || (_mode == PracticeMode.Memorize && !CanMemorize)) _mode = PracticeMode.Practice;
            RefreshModes();
            BuildPages();
            SetSeated(true);
            NotifyMemorizeMode();
        }
        #endregion

        #region Close - 그만 씀: 펼쳐져 있으면 덮는 연출 뒤, 입력을 막고 판 데이터를 놓은 다음 onClosed (연출 중·패드 갈무리 중이면 무시)
        /// <param name="onClosed">다 덮은 뒤 할 일</param>
        public void Close(Action onClosed)
        {
            if (_view == null || _busy || IsLocked) return;
            if (_bookOpen)
            {
                _routine = StartCoroutine(CloseBookRoutine(() =>
                {
                    Release();
                    onClosed?.Invoke();
                }));
                return;
            }
            Release();
            onClosed?.Invoke();
        }
        #endregion

        #region ForceClose - 연출을 멈추고(안에서 도는 접기·펴기까지) 바로 덮인 책으로 되돌린 뒤 그만 씀 (상태를 나갈 때)
        public void ForceClose()
        {
            if (_view == null) return;
            StopAllCoroutines();
            _routine = null;
            _busy = false;
            ResetClosed();
            Release();
        }
        #endregion

        #region CancelCast - 그리는 중이면 그리기를 취소 (Esc)
        public void CancelCast()
        {
            if (_view != null) _view.Draw.CancelCast();
        }
        #endregion

        #region Release - 따라 그리기를 끝내고 그리기·목록·드롭다운을 지우고 현장 시전 막기를 풀고 입력을 막고 판 데이터를 놓음
        void Release()
        {
            HideCategories();
            EndTrace();
            _view.Draw.End();
            ClearItems(_listItems);
            _castBlocked = false;
            SetSeated(false);
            _codex = null;
            _research = null;
            _researchCodex = null;
            _researchItem = null;
            _onLeave = null;
            _canMemorize = null;
            NotifyMemorizeMode();
        }
        #endregion

        #region SetSeated - 앉아 있는지에 맞춰 입력과 위 줄(일어나기, 펼쳤으면 탭)을 켜고 끔
        /// <param name="on">앉아 있는지</param>
        void SetSeated(bool on)
        {
            _seated = on;
            RefreshInput();
            _view.SeatedBar.SetActive(on);
            _view.Tabs.SetActive(on && _bookOpen);
        }
        #endregion

        #region RefreshInput - 입력을 맞춤: 앉아 있으면 누를 수 있고, 현장 시전이 막는 중·패드 갈무리 중이면 클릭이 안 닿음 (탭을 바꿔 갈무리를 건너뛰지 않게)
        void RefreshInput()
        {
            _view.Group.interactable = _seated;
            _view.Group.blocksRaycasts = _seated && !_castBlocked && !_view.Draw.IsLocked;
        }
        #endregion

        #region SetCastBlocked - 현장 시전(조준·갈무리) 동안 코덱스 입력을 막음. 풀린 프레임을 적어 둠 (그 프레임의 발사 클릭으로 새 그리기가 시작되지 않게)
        /// <param name="blocked">막을지</param>
        public void SetCastBlocked(bool blocked)
        {
            if (_castBlocked && !blocked) _unblockedFrame = Time.frameCount;
            _castBlocked = blocked;
            if (_view != null) RefreshInput();
        }
        #endregion

        #region CanStartDraw - 패드가 그리기를 시작해도 되는지 (연출 중·현장 시전이 막는 중·막기가 풀린 그 프레임엔 안 됨)
        bool CanStartDraw() => !_busy && !_castBlocked && Time.frameCount != _unblockedFrame;
        #endregion

        #region RefreshModes - 모드 토글을 지금 모드에 맞춤 (알림 없이. 토글 그룹이 다 끄지 않게 켤 쪽 먼저), '메모라이즈'·'마법 발동'은 쓸 수 있을 때만 누름
        void RefreshModes()
        {
            // 켤 토글
            UnityEngine.UI.Toggle on = _mode == PracticeMode.Cast ? _view.CastMode : _mode == PracticeMode.Memorize ? _view.MemorizeMode : _view.PracticeMode;
            on.SetIsOnWithoutNotify(true);
            foreach (UnityEngine.UI.Toggle toggle in new[] { _view.PracticeMode, _view.MemorizeMode, _view.CastMode })
                if (toggle != on) toggle.SetIsOnWithoutNotify(false);
            _view.MemorizeMode.interactable = CanMemorize;
            _view.CastMode.interactable = _canCast;
        }
        #endregion

        #region SetMode - 모드 토글을 누름: 모드를 바꾸고 메모라이즈 모드인지 알림
        /// <param name="mode">누른 모드</param>
        void SetMode(PracticeMode mode)
        {
            _mode = mode;
            NotifyMemorizeMode();
        }
        #endregion

        #region NotifyMemorizeMode - 펼친 동안 메모라이즈 모드인지가 바뀌었으면 알림
        void NotifyMemorizeMode()
        {
            // 지금 메모라이즈 모드로 펼쳤는지
            bool on = IsOpen && _mode == PracticeMode.Memorize;
            if (on == _memorizeShown) return;
            _memorizeShown = on;
            MemorizeModeChanged?.Invoke(on);
        }
        #endregion

        #region ResetClosed - 덮인 책 모습으로 바로 되돌림 (표지 보임, 펼친 책·넘기는 종이·드롭다운 숨김)
        void ResetClosed()
        {
            _bookOpen = false;
            _view.Cover.gameObject.SetActive(true);
            PageFlipSequence.SetWidth(_view.Cover, 1f);
            PageFlipSequence.SetWidth(_view.LeftHalf, 1f);
            _view.OpenBook.SetActive(false);
            _view.FlipLeft.gameObject.SetActive(false);
            _view.FlipRight.gameObject.SetActive(false);
            _view.Tabs.SetActive(false);
            HideCategories();
        }
        #endregion

        #region Unfold - 표지를 안 누르고 바로 펼침 (손에 든 코덱스): 가진 남의 코덱스에 안 익힌 것이 있으면 연구 탭, 없으면 룬 주문 탭
        public void Unfold() => OpenBook(ResearchLeft() ? Tab.Research : Tab.Runes);
        #endregion

        #region OpenBook - 쓰는 중이고 덮여 있으면 그 탭으로 펼치는 연출 (책상에서 표지를 누르면 룬 주문 탭)
        /// <param name="tab">펼칠 탭</param>
        void OpenBook(Tab tab)
        {
            if (!IsOpen || _busy || _bookOpen) return;
            _routine = StartCoroutine(OpenBookRoutine(tab));
        }
        #endregion

        #region OpenBookRoutine - 펼치기: 그 탭 첫 펼침을 깔고, 표지를 책등으로 접은 뒤 왼쪽 절반을 책등에서 펴고 탭을 보임
        /// <param name="tab">펼칠 탭</param>
        IEnumerator OpenBookRoutine(Tab tab)
        {
            _busy = true;
            _tab = tab;
            _spread = 0;
            _view.OpenBook.SetActive(true);
            PageFlipSequence.SetWidth(_view.LeftHalf, 0f);
            ApplyTabLayout();
            yield return StartCoroutine(_flip.Fold(_view.Cover, 1f, 0f, _flip.CoverHalf));
            _view.Cover.gameObject.SetActive(false);
            yield return StartCoroutine(_flip.Fold(_view.LeftHalf, 0f, 1f, _flip.CoverHalf));
            _bookOpen = true;
            _view.Tabs.SetActive(true);
            _busy = false;
            _routine = null;
            RefreshTabs();
            RefreshSpreadControls();
        }
        #endregion

        #region CloseBookRoutine - 덮기: 그리기·드롭다운·탭을 끄고, 왼쪽 절반을 책등으로 접은 뒤 표지를 책등에서 펴고 펼친 책을 숨김. 끝나면 onDone
        /// <param name="onDone">다 덮은 뒤 할 일</param>
        IEnumerator CloseBookRoutine(Action onDone)
        {
            _busy = true;
            HideCategories();
            _view.Draw.End();
            _view.Tabs.SetActive(false);
            yield return StartCoroutine(_flip.Fold(_view.LeftHalf, 1f, 0f, _flip.CoverHalf));
            _view.Cover.gameObject.SetActive(true);
            yield return StartCoroutine(_flip.Fold(_view.Cover, 0f, 1f, _flip.CoverHalf));
            _view.OpenBook.SetActive(false);
            PageFlipSequence.SetWidth(_view.LeftHalf, 1f);
            _bookOpen = false;
            _busy = false;
            _routine = null;
            onDone?.Invoke();
        }
        #endregion

        #region ShowTab - 탭을 바꿈 (펼쳐 있고 연출 중이 아닐 때): 첫 펼침부터, 드롭다운 닫음
        /// <param name="tab">보일 탭</param>
        void ShowTab(Tab tab)
        {
            if (!_bookOpen || _busy) return;
            _tab = tab;
            _spread = 0;
            HideCategories();
            ApplyTabLayout();
            RefreshTabs();
        }
        #endregion

        #region RefreshTabs - 지금 탭 버튼은 못 누르게
        void RefreshTabs()
        {
            _view.RunesTab.interactable = _tab != Tab.Runes;
            _view.MagicTab.interactable = _tab != Tab.Magic;
            _view.PracticeTab.interactable = _tab != Tab.Practice;
            _view.ResearchTab.interactable = _tab != Tab.Research;
        }
        #endregion

        #region ApplyTabLayout - 탭에 맞춰 장을 바꿈 (따라 그리던 연구는 끝냄): 룬 주문·다중 룬 마법은 양쪽 장과 넘김 띠, 주문 연습은 왼쪽 목록과 오른쪽 그리기 패드·모드 줄 (처음엔 주문 선택 안내), 연구는 왼쪽 가진 연구 목록과 오른쪽 읽기 장
        void ApplyTabLayout()
        {
            EndTrace();
            // 장을 보이는 탭인지
            bool pages = IsPageTab;
            _view.LeftPage.gameObject.SetActive(pages);
            _view.RightPage.gameObject.SetActive(pages);
            _view.PrevStrip.gameObject.SetActive(pages);
            _view.NextStrip.gameObject.SetActive(pages);
            _view.PracticeList.SetActive(!pages);
            _view.PracticePage.SetActive(_tab == Tab.Practice);
            _view.Modes.SetActive(_tab == Tab.Practice);
            _view.ResearchPage.SetActive(false);
            if (pages)
            {
                ClearItems(_listItems);
                ShowSpread();
                return;
            }
            _view.CategoryButton.gameObject.SetActive(false);
            if (_tab == Tab.Research)
            {
                ShowResearch(null);
                return;
            }
            RebuildList();
            SelectPractice(null);
        }
        #endregion

        #region ShowSpread - 지금 펼침의 왼쪽·오른쪽 장을 채우고 넘김 띠·드롭다운을 맞춤
        void ShowSpread()
        {
            // 지금 탭 장
            List<PageEntry> pages = CurrentPages();
            FillPage(_view.LeftPage, pages[2 * _spread], 2 * _spread + 1, true);
            FillPage(_view.RightPage, pages[2 * _spread + 1], 2 * _spread + 2, false);
            RefreshSpreadControls();
        }
        #endregion

        #region RefreshSpreadControls - 넘길 장이 있을 때만 넘김 띠를 켬 (연출 중엔 끔). 다중 룬 마법 탭이면 왼쪽 장 묶음 이름 대신 드롭다운 버튼
        void RefreshSpreadControls()
        {
            if (!IsPageTab) return;
            // 지금 탭 장, 펼침 수
            List<PageEntry> pages = CurrentPages();
            int spreads = pages.Count / 2;
            SetStrip(_view.PrevStrip, _view.PrevStripGroup, !_busy && _spread > 0);
            SetStrip(_view.NextStrip, _view.NextStripGroup, !_busy && _spread < spreads - 1);
            // 지금 펼침의 묶음 (왼쪽 장, 비었으면 오른쪽 장)
            PageEntry first = pages[2 * _spread] ?? pages[2 * _spread + 1];
            // 드롭다운을 보일지 (넘기는 중엔 숨김)
            bool dropdown = _tab == Tab.Magic && first != null && !_busy;
            _view.CategoryButton.gameObject.SetActive(dropdown);
            if (dropdown)
            {
                _view.LeftPage.Category.gameObject.SetActive(false);
                SetText(_view.CategoryText, Table, MagicCategoryKey, first.RuneCount);
            }
        }
        #endregion

        #region SetStrip - 넘김 띠 켜고 끄기 (꺼지면 흐림)
        /// <param name="strip">띠 버튼</param>
        /// <param name="group">띠 흐림</param>
        /// <param name="on">켤지</param>
        static void SetStrip(UnityEngine.UI.Button strip, CanvasGroup group, bool on)
        {
            strip.interactable = on;
            group.alpha = on ? 1f : 0.35f;
        }
        #endregion

        #region CurrentPages - 지금 탭 장 목록
        List<PageEntry> CurrentPages() => _tab == Tab.Magic ? _magicPages : _runePages;
        #endregion

        #region FillPage - 장 하나를 채움: 룬 주문(묶음·'불 룬 주문'·완성된 마법진·설명) 또는 다중 룬 마법(묶음·이름·완성된 마법진·필요한 룬·설명), 빈 장이면 (첫 장만) 빈 탭 글. 쪽 번호는 늘
        /// <param name="page">채울 장</param>
        /// <param name="entry">장 내용 (빈 장이면 null)</param>
        /// <param name="number">쪽 번호 (1부터)</param>
        /// <param name="showEmpty">빈 장이면 빈 탭 글을 보일지 (왼쪽 장)</param>
        void FillPage(CodexPageView page, PageEntry entry, int number, bool showEmpty)
        {
            // 내용이 있는지
            bool has = entry != null;
            page.Category.gameObject.SetActive(has);
            page.Title.gameObject.SetActive(has);
            page.Drawing.gameObject.SetActive(has);
            page.Body.gameObject.SetActive(has);
            page.Runes.gameObject.SetActive(has && entry.Spell != null);
            // 빈 탭 글을 보일지 (탭에 장이 하나도 없을 때 첫 장)
            bool empty = !has && showEmpty && number == 1;
            page.Empty.gameObject.SetActive(empty);
            if (empty) SetText(page.Empty, Table, _tab == Tab.Magic ? EmptyMagicKey : EmptyRunesKey);
            SetText(page.Number, Table, PageKey, number);
            if (!has)
            {
                page.Drawing.Clear();
                return;
            }
            page.Drawing.SetCircleStrokes(
                MagicCircleLayoutCalculator.Complete(MagicCircleLayoutCalculator.Build(RunesOf(entry)), _decoration),
                MagicCircleLayoutCalculator.Radius);
            if (entry.Rune != null)
            {
                SetText(page.Category, Table, RunesCategoryKey);
                SetText(page.Title, Table, RuneSpellKey, entry.Rune.Name.GetLocalizedString());
                SetText(page.Body, entry.Rune.Description);
                return;
            }
            SetText(page.Category, Table, MagicCategoryKey, entry.RuneCount);
            SetText(page.Title, entry.Spell.Name);
            SetText(page.Runes, Table, RunesKey, RuneNames(entry.Spell));
            SetText(page.Body, entry.Spell.Description);
        }
        #endregion

        #region TurnPage - 넘김 띠: 펼쳐 있고 연출 중이 아니면 한 펼침 넘김
        /// <param name="delta">넘길 펼침 수 (-1 이전, 1 다음)</param>
        void TurnPage(int delta)
        {
            if (!_bookOpen || _busy || !IsPageTab) return;
            // 넘긴 펼침 번호
            int target = _spread + delta;
            if (target < 0 || target >= CurrentPages().Count / 2) return;
            _routine = StartCoroutine(FlipRoutine(target));
        }
        #endregion

        #region FlipRoutine - 목표 펼침까지 한 펼침씩 넘김. 다음: 오른쪽 장이 책등으로 접히고(밑엔 새 오른쪽 장) 새 왼쪽 장이 책등에서 펴짐. 이전: 거꾸로
        /// <param name="target">목표 펼침 번호</param>
        IEnumerator FlipRoutine(int target)
        {
            _busy = true;
            HideCategories();
            RefreshSpreadControls();
            // 지금 탭 장
            List<PageEntry> pages = CurrentPages();
            while (_spread != target)
            {
                // 넘길 방향, 넘기기 전·뒤 펼침
                int step = Math.Sign(target - _spread);
                int from = _spread, to = _spread + step;
                if (step > 0)
                {
                    FillPage(_view.FlipRight, pages[2 * from + 1], 2 * from + 2, false);
                    _view.FlipRight.gameObject.SetActive(true);
                    FillPage(_view.RightPage, pages[2 * to + 1], 2 * to + 2, false);
                    yield return StartCoroutine(_flip.Fold((RectTransform)_view.FlipRight.transform, 1f, 0f, _flip.PageHalf));
                    _view.FlipRight.gameObject.SetActive(false);
                    FillPage(_view.FlipLeft, pages[2 * to], 2 * to + 1, false);
                    _view.FlipLeft.gameObject.SetActive(true);
                    yield return StartCoroutine(_flip.Fold((RectTransform)_view.FlipLeft.transform, 0f, 1f, _flip.PageHalf));
                    FillPage(_view.LeftPage, pages[2 * to], 2 * to + 1, true);
                    _view.FlipLeft.gameObject.SetActive(false);
                }
                else
                {
                    FillPage(_view.FlipLeft, pages[2 * from], 2 * from + 1, false);
                    _view.FlipLeft.gameObject.SetActive(true);
                    FillPage(_view.LeftPage, pages[2 * to], 2 * to + 1, true);
                    yield return StartCoroutine(_flip.Fold((RectTransform)_view.FlipLeft.transform, 1f, 0f, _flip.PageHalf));
                    _view.FlipLeft.gameObject.SetActive(false);
                    FillPage(_view.FlipRight, pages[2 * to + 1], 2 * to + 2, false);
                    _view.FlipRight.gameObject.SetActive(true);
                    yield return StartCoroutine(_flip.Fold((RectTransform)_view.FlipRight.transform, 0f, 1f, _flip.PageHalf));
                    FillPage(_view.RightPage, pages[2 * to + 1], 2 * to + 2, false);
                    _view.FlipRight.gameObject.SetActive(false);
                }
                _spread = to;
            }
            _busy = false;
            _routine = null;
            ShowSpread();
        }
        #endregion

        #region ToggleCategories - 묶음 드롭다운 버튼: 열려 있으면 닫고, 닫혀 있으면 엶
        void ToggleCategories()
        {
            if (_view.CategoryPanel.gameObject.activeSelf) HideCategories();
            else ShowCategories();
        }
        #endregion

        #region ShowCategories - 묶음 목록을 엶 (다중 룬 마법 탭, 연출 중이 아닐 때): 마법이 있는 묶음만, 누르면 그 묶음 첫 펼침까지 장 넘김
        void ShowCategories()
        {
            if (!_bookOpen || _busy || _tab != Tab.Magic) return;
            ClearItems(_categoryItems);
            for (int n = 1; n <= MaxRuneCount; n++)
            {
                if (!_magicStart.ContainsKey(n)) continue;
                // 누를 때 쓸 룬 수 (반복 변수를 붙잡지 않게)
                int count = n;
                // 이 묶음 항목
                TutorialListItemView item = CreateItem(_view.ItemPrefab, _view.CategoryPanel, _categoryItems, () => JumpToCategory(count));
                SetText(item.Title, Table, MagicCategoryKey, count);
            }
            _view.CategoryBlocker.gameObject.SetActive(true);
            _view.CategoryPanel.gameObject.SetActive(true);
        }
        #endregion

        #region HideCategories - 묶음 목록을 닫음 (항목은 프레임 끝에 지워짐)
        void HideCategories()
        {
            ClearItems(_categoryItems);
            _view.CategoryPanel.gameObject.SetActive(false);
            _view.CategoryBlocker.gameObject.SetActive(false);
        }
        #endregion

        #region JumpToCategory - 묶음을 고름: 목록을 닫고 그 묶음 첫 펼침까지 한 펼침씩 넘김
        /// <param name="runeCount">고른 묶음의 룬 수</param>
        void JumpToCategory(int runeCount)
        {
            HideCategories();
            if (_busy || !_magicStart.TryGetValue(runeCount, out int start)) return;
            // 목표 펼침 번호
            int target = start / 2;
            if (target == _spread) return;
            _routine = StartCoroutine(FlipRoutine(target));
        }
        #endregion

        #region RebuildList - 주문 연습 목록을 다시 만듦: 묶음 제목(룬 주문, N룬 마법. 비면 안 나옴)과 항목. 제목을 누르면 처음 화면, 항목을 누르면 그 마법진을 패드에
        void RebuildList()
        {
            ClearItems(_listItems);
            // 익힌 룬 주문 (룬 순서)
            List<PageEntry> runes = _runePages.Where(page => page != null).ToList();
            AddSection(Table, RunesCategoryKey, 0, runes);
            for (int n = 1; n <= MaxRuneCount; n++)
                AddSection(Table, MagicCategoryKey, n, _magicPages.Where(page => page != null && page.RuneCount == n).ToList());
        }
        #endregion

        #region AddSection - 연습 목록 묶음 하나: 제목 + 항목 (항목이 없으면 안 만듦)
        /// <param name="table">제목 문구 테이블</param>
        /// <param name="titleKey">제목 키</param>
        /// <param name="runeCount">다중 룬 마법 룬 수 (룬 주문이면 0, 제목 자리 값)</param>
        /// <param name="entries">묶음 항목</param>
        void AddSection(TableReference table, string titleKey, int runeCount, List<PageEntry> entries)
        {
            if (entries.Count == 0) return;
            // 묶음 제목 (누르면 처음 화면)
            TutorialListItemView header = CreateItem(_view.HeaderPrefab, _view.List, _listItems, () => SelectPractice(null));
            if (runeCount > 0) SetText(header.Title, table, titleKey, runeCount);
            else SetText(header.Title, table, titleKey);
            foreach (PageEntry entry in entries)
            {
                // 누를 때 쓸 항목 (반복 변수를 붙잡지 않게)
                PageEntry picked = entry;
                // 이 항목
                TutorialListItemView item = CreateItem(_view.ItemPrefab, _view.List, _listItems, () => SelectPractice(picked));
                if (entry.Rune != null) SetText(item.Title, Table, RuneSpellKey, entry.Rune.Name.GetLocalizedString());
                else SetText(item.Title, entry.Spell.Name);
            }
        }
        #endregion

        #region SelectPractice - 주문 연습 오른쪽: 항목이면 제목을 넣고 그 마법진을 패드에 받음 (반투명 안내), 없으면 제목을 숨기고 장식만 + 주문 선택 안내
        /// <param name="entry">그릴 항목 (처음 화면이면 null)</param>
        void SelectPractice(PageEntry entry)
        {
            _view.PracticeTitle.gameObject.SetActive(entry != null);
            if (entry == null)
            {
                _view.Draw.ShowEmpty();
                return;
            }
            if (entry.Rune != null) SetText(_view.PracticeTitle, Table, RuneSpellKey, entry.Rune.Name.GetLocalizedString());
            else SetText(_view.PracticeTitle, entry.Spell.Name);
            _view.Draw.Begin(RunesOf(entry), NameOf(entry), () => OnPracticeDone(entry), CanStartDraw);
        }
        #endregion

        #region OnPracticeDone - 주문 연습 완성 뒤: '마법 발동' 모드이고 쓸 수 있으면 시전을 알리고(상태가 현장 시전에 넘김), '메모라이즈' 모드면 메모라이즈 완성을 알리고(상태가 칸에 넣음), 아니면 연습 완성을 알림 (상태가 소리·튜토리얼. 그려서는 등록 안 됨)
        /// <param name="entry">완성한 항목</param>
        void OnPracticeDone(PageEntry entry)
        {
            if (_mode == PracticeMode.Cast && _canCast) MagicCast?.Invoke(entry.Spell, entry.Rune);
            else if (_mode == PracticeMode.Memorize) MemorizeDrawn?.Invoke(entry.Spell, entry.Rune);
            else PracticeCompleted?.Invoke(entry.Spell, entry.Rune);
        }
        #endregion

        #region BuildPages - 장 목록을 다시 만듦 (코덱스 캡슐의 목록): 룬 주문(익힌 룬, 룬 순서), 다중 룬 마법(등록한 마법, 룬 수 순서·묶음마다 왼쪽 장에서 시작). 둘 다 짝수 개로
        void BuildPages()
        {
            _runePages.Clear();
            foreach (RuneSO rune in _codex.LearnedRunes()) _runePages.Add(new PageEntry { Rune = rune });
            PadPages(_runePages);
            _magicPages.Clear();
            _magicStart.Clear();
            // 등록한 다중 룬 마법 (DataManager 순서)
            SpellSO[] collected = _codex.CollectedSpells();
            for (int n = 1; n <= MaxRuneCount; n++)
            {
                // 이 룬 수의 등록한 마법
                List<SpellSO> group = collected.Where(spell => spell.Runes.Count == n).ToList();
                if (group.Count == 0) continue;
                if (_magicPages.Count % 2 == 1) _magicPages.Add(null);
                _magicStart[n] = _magicPages.Count;
                foreach (SpellSO spell in group) _magicPages.Add(new PageEntry { Spell = spell, RuneCount = n });
            }
            PadPages(_magicPages);
            if (_spread >= CurrentPages().Count / 2) _spread = 0;
        }
        #endregion

        #region PadPages - 빈 장을 붙여 짝수 개로 (비었으면 빈 장 둘)
        /// <param name="pages">장 목록</param>
        static void PadPages(List<PageEntry> pages)
        {
            if (pages.Count == 0) pages.Add(null);
            if (pages.Count % 2 == 1) pages.Add(null);
        }
        #endregion

        #region CreateItem - 목록 항목 하나를 만들고 버튼을 연결 (손에 들고 걸으며 볼 때 이동 키로 고른 항목이 안 바뀌게 키보드 선택 이동을 끔)
        /// <param name="prefab">항목 프리팹</param>
        /// <param name="parent">넣을 자리</param>
        /// <param name="items">만든 항목을 넣을 목록</param>
        /// <param name="onClick">누르면 할 일</param>
        static TutorialListItemView CreateItem(TutorialListItemView prefab, RectTransform parent, List<TutorialListItemView> items, Action onClick)
        {
            // 만든 항목
            TutorialListItemView item = Instantiate(prefab, parent);
            item.Button.onClick.AddListener(() => onClick());
            item.Button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            items.Add(item);
            return item;
        }
        #endregion

        #region ClearItems - 만든 항목을 지움 (누른 버튼의 onClick 안에서 불려도 프레임 끝에 지워짐)
        /// <param name="items">지울 항목 목록</param>
        static void ClearItems(List<TutorialListItemView> items)
        {
            foreach (TutorialListItemView item in items)
                if (item != null) Destroy(item.gameObject);
            items.Clear();
        }
        #endregion

        #region RuneNames - 마법 룬 이름 목록 (지금 언어)
        /// <param name="spell">다중 룬 마법</param>
        static string RuneNames(SpellSO spell) =>
            TextListCalculator.Join(spell.Runes.Select(rune => rune != null ? rune.Name.GetLocalizedString() : null));
        #endregion

        #region RunesOf - 장 항목의 주문 룬 (룬 주문이면 그 룬 하나)
        /// <param name="entry">장 항목</param>
        static IReadOnlyList<RuneSO> RunesOf(PageEntry entry) => entry.Rune != null ? new[] { entry.Rune } : entry.Spell.Runes;
        #endregion

        #region NameOf - 장 항목 이름 (지금 언어, 룬 주문이면 '불 룬 주문')
        /// <param name="entry">장 항목</param>
        static string NameOf(PageEntry entry) => entry.Rune != null ? CodexService.RuneSpellName(entry.Rune) : entry.Spell.Name.GetLocalizedString();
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
        /// <param name="source">SO의 이름·설명</param>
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
