using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    /// <summary>플레이 공통 (전초기지 HubState·숲 FieldState의 부모): 두 씬에 똑같이 있던 연결을 한 곳에 둠. 손에 든 코덱스(펼침·덮음·연습 소리·메모라이즈 칸·토스트)와 메모라이즈 칸 줄, 메모라이즈 키(N) 구독, 연구를 다 배우면 내 코덱스에 넣기, 목표 알림, 상호작용 안내 글. 캡슐(코덱스·연구·마나·메모라이즈·임무 일지)은 자식 상태가 OnSceneReady에서 만든 뒤 BindPlay로 잇고, 씬마다 다른 것(씬·화면 글자가 지워졌는지, 펼친 동안 숨길 것, 안내 글 자리, N을 누르면 할 일)은 자식 상태가 채움. 목표를 정하는 규칙·조작 켜고 끄기는 씬마다 달라 자식 상태에 있음</summary>
    public abstract partial class PlayStateBase : FlowStateBase
    {
        /// <summary>메모라이즈 입력 액션 경로 (전역 액션, N)</summary>
        const string MemorizeModeActionPath = "Player/MemorizeMode";

        /// <summary>코덱스 캡슐 (판정·이름·등록. 자식 상태가 OnSceneReady에서 만듦. 손에 든 코덱스·메뉴 주문 도감, 전초기지에선 책상 코덱스에도 넘김)</summary>
        protected CodexService _codex;

        /// <summary>연구 캡슐 (가진 남의 코덱스·하루 한 번 공부. 자식 상태가 OnSceneReady에서 만듦. 손에 든 코덱스에 넘김)</summary>
        protected ResearchService _research;

        /// <summary>마나 캡슐 (자식 상태가 OnSceneReady에서 만듦. 메모라이즈 칸 줄, 숲에선 현장 시전에도 넘김. 전초기지에서 자고 일어나거나 죽었다 깨어나면 가득)</summary>
        protected ManaService _mana;

        /// <summary>남은 체력 캡슐 (마법사·모험가. 자식 상태가 OnSceneReady에서 만듦. 숲에 들어갈 때 몸에 넣고 나갈 때 적음. 전초기지에서 자고 일어나거나 죽었다 깨어나면 모두 가득)</summary>
        protected HealthService _health;

        /// <summary>메모라이즈 캡슐 (단축키 칸·기회. 자식 상태가 OnSceneReady에서 만듦. 메모라이즈 칸 줄에 넘김)</summary>
        protected MemorizeService _memorize;

        /// <summary>임무 일지 캡슐 (지금 목표. 자식 상태가 OnSceneReady에서 만듦)</summary>
        protected JournalService _journal;

        /// <summary>두 손 (BindPlay가 받음. 안 이었으면 null)</summary>
        HandsController _hands;

        /// <summary>메모라이즈 칸 줄 (BindPlay가 받음)</summary>
        MemorizeBarController _memorizeBar;

        /// <summary>바라본 지점 찾기 (BindPlay가 받음. 상호작용 안내 글의 키 이름)</summary>
        InteractDetector _detector;

        /// <summary>메모라이즈 입력 (N. ListenMemorizeModeKey가 구독, UnbindPlay가 해제)</summary>
        InputAction _memorizeModeKey;

        /// <summary>씬이 내려갔는지 (뷰를 못 찾았거나 지워졌으면 true. 옮겨 온 알림 처리가 씬 물건을 만지기 전에 봄). 자식 상태가 채움</summary>
        protected abstract bool IsSceneGone { get; }

        /// <summary>화면 글자(HUD)가 지워졌는지 (Play를 끌 때처럼 씬이 내려가는 중이면 true). 자식 상태가 채움</summary>
        protected abstract bool IsHudGone { get; }

        #region BindPlay - 자식 상태가 OnSceneReady에서 캡슐을 다 만든 뒤 부름: 손·칸 줄·지점 찾기를 받아 잇고 (연구 다 배움 → 코덱스·토스트, 손에 든 코덱스에 캡슐·화면 양피지·표지 이름을 넣고 그 연습·따라 그리기 판정 → 소리·튜토리얼, 메모라이즈로 누른 주문 → 칸·토스트, 장을 펼침 → 칸 줄, 기회 없음 → 토스트, 펼침·덮음 → 숨길 것·튜토리얼·메모라이즈 바꾸기 끝), 메모라이즈 칸 줄에 메모라이즈·마나 캡슐을 넘김
        /// <param name="hands">두 손 (왼손 코덱스, 오른손 지팡이)</param>
        /// <param name="memorizeBar">메모라이즈 칸 줄</param>
        /// <param name="detector">바라본 지점 찾기 (상호작용 안내 글의 키 이름)</param>
        /// <param name="pad">화면 양피지 (손에 든 코덱스의 연습·따라 그리기)</param>
        /// <param name="canCast">손에 든 코덱스에서 주문을 누르면 마법 발동인지 (전초기지 false, 숲 true)</param>
        protected void BindPlay(HandsController hands, MemorizeBarController memorizeBar, InteractDetector detector, SpellDrawController pad, bool canCast)
        {
            _hands = hands;
            _memorizeBar = memorizeBar;
            _detector = detector;
            _research.RuneLearned += OnRuneLearned;
            _research.SpellLearned += OnSpellLearned;
            _hands.Init(_codex, _research, pad, Game.Run.PlayerName, DataManager.Instance.Runes, canCast, () => _memorize.CanEdit);
            _hands.PracticeCompleted += OnPracticeCompleted;
            _hands.MemorizePicked += OnMemorizePicked;
            _hands.PagesOpenChanged += OnPagesOpenChanged;
            _hands.MemorizeNoChance += OnMemorizeNoChance;
            _hands.ReadingChanged += OnReadingChanged;
            _memorizeBar.Bind(_memorize, _mana);
        }
        #endregion

        #region ListenMemorizeModeKey - 메모라이즈 키(N) 구독 (자식 상태가 조작을 시작할 때 부름. 로딩창을 넘길 때 누른 키는 구독 전이라 안 들어감). 액션이 없으면 에러 로그
        protected void ListenMemorizeModeKey()
        {
            _memorizeModeKey = InputSystem.actions.FindAction(MemorizeModeActionPath);
            if (_memorizeModeKey != null) _memorizeModeKey.performed += OnMemorizeModeKey;
            else Debug.LogError($"[Play] {MemorizeModeActionPath} 액션 없음. N으로 메모라이즈를 못 켬");
        }
        #endregion

        #region UnbindPlay - BindPlay·ListenMemorizeModeKey로 이은 것을 끊음: 손 알림 구독 해제·메모라이즈 칸 줄을 놓음 (안 이었거나 씬이 내려갔으면 건너뜀), 메모라이즈 키(N)·연구 알림 구독 해제. 자식 상태가 Exit에서 조작(손)을 끈 뒤 부름 (손을 끌 때 펼친 코덱스를 덮는 알림까지 받음)
        protected void UnbindPlay()
        {
            if (_hands != null)
            {
                _hands.PracticeCompleted -= OnPracticeCompleted;
                _hands.MemorizePicked -= OnMemorizePicked;
                _hands.PagesOpenChanged -= OnPagesOpenChanged;
                _hands.MemorizeNoChance -= OnMemorizeNoChance;
                _hands.ReadingChanged -= OnReadingChanged;
                _memorizeBar.Unbind();
            }
            if (_memorizeModeKey != null) _memorizeModeKey.performed -= OnMemorizeModeKey;
            _memorizeModeKey = null;
            if (_research != null)
            {
                _research.RuneLearned -= OnRuneLearned;
                _research.SpellLearned -= OnSpellLearned;
            }
        }
        #endregion
    }
}
