using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>전초기지에 어떻게 들어왔는지 (전 상태가 HubState 생성자로 넘김)</summary>
    public enum HubArrival
    {
        /// <summary>그냥 들어옴 (새 판 첫 도착이면 역마차 연출, 아니면 시작 위치)</summary>
        Normal,

        /// <summary>숲 정문으로 귀환 (정문 밖에서 시작, 경비병 자막)</summary>
        FromField,

        /// <summary>숲에서 죽음 (여관 방 침대, 방값 기간이 아니면 정문 안쪽에서 깨어남)</summary>
        FromDeath,
    }

    /// <summary>전초기지. 첫 도착이면 역마차 연출부터. 1인칭으로 돌아다니며 상호작용 키(F)로 여관(방값 7일치·식량)·여관 방 책상(코덱스: 룬 주문·다중 룬 마법·주문 연습·연구. 방 밖에선 왼손에 든 코덱스를 C로 펼침. 주문 연습은 코덱스를 편 채 화면 양피지에 그림, 메모라이즈 N은 방에선 책상으로 가서 펼침)·여관 방 침대(자면 다음 날 아침, 체력과 마나가 가득 차고 그날 메모라이즈 기회)·길드(영입·게시판·의뢰 보고)·정문(경비병)을 씀 → 숲. 숲에서 죽어 깨어나면 체력과 마나가 가득. 들어올 때와 잠 깰 때 주가 바뀌었으면 새 영입 후보·게시판 의뢰가 옴 (여러 주가 지나도 한 번). 시계·여관·원정·영입·의뢰·연구·임무 일지·코덱스·책상·마나·남은 체력·메모라이즈는 캡슐이 맡고, 여기선 캡슐을 만들어 이음 (대화 선택지·금화·보상·토스트·목표·화면 글자·메모라이즈 칸 줄·화면 전환·잠 연출·주문 연습 소리). 손에 든 코덱스·메모라이즈 칸 줄·연구 다 배움·목표 알림·상호작용 안내 글처럼 숲과 같은 연결은 부모 PlayStateBase(플레이 공통)에, 여관 주인 대화는 하위 상태 InnSubState에, 침대와 잠은 하위 상태 SleepSubState에 있음. 단축키 칸은 보이기만 하고 시전은 안 됨</summary>
    public sealed partial class HubState : PlayStateBase
    {
        /// <summary>이 상태의 씬 이름</summary>
        public const string Scene = "Outpost";

        /// <summary>여관 주인 지점 id</summary>
        const string InnkeeperId = "innkeeper";

        /// <summary>길드 접수원 지점 id</summary>
        const string ClerkId = "clerk";

        /// <summary>임무 게시판 지점 id</summary>
        const string BoardId = "board";

        /// <summary>정문 경비병 지점 id</summary>
        const string GuardId = "guard";

        /// <summary>여관 방 문 지점 id (방값 기간이어야 열림)</summary>
        const string RoomDoorId = "room_door";

        /// <summary>여관 방 책상 위 코덱스 지점 id</summary>
        const string CodexId = "codex";

        /// <summary>여관 방 침대 지점 id (자기)</summary>
        const string BedId = "bed";

        /// <summary>방값 기간이 아닐 때 방 문을 쓰면 토스트 키</summary>
        const string RoomLockedKey = "hub.room_locked";

        /// <summary>경비병 이름 키</summary>
        const string GuardKey = "hub.guard";

        /// <summary>경비병: 숲에서 돌아왔을 때 자막 키</summary>
        const string GuardWelcomeKey = "hub.guard.welcome";

        /// <summary>경비병: 숲에 있는 동안 주가 바뀌어 돌아왔을 때 자막 키</summary>
        const string GuardWelcomeWeekKey = "hub.guard.welcome_week";

        /// <summary>숲에서 죽어 여관 방에서 깨어났을 때 토스트 키</summary>
        const string RespawnInnKey = "hub.respawn.inn";

        /// <summary>숲에서 죽어 정문에서 깨어났을 때 토스트 키 (방값 기간이 아닐 때)</summary>
        const string RespawnGateKey = "hub.respawn.gate";

        /// <summary>모험가가 거미굴에 묶인 채 왔을 때 토스트 키 ({0} 이름)</summary>
        const string TiedKey = "hub.tied";

        /// <summary>선택지: 알았어 키</summary>
        const string ChoiceOkKey = "hub.choice.ok";

        /// <summary>선택지: 그만 (대화 끝) 키</summary>
        const string ChoiceByeKey = "hub.choice.bye";

        /// <summary>이동 튜토리얼 id</summary>
        const string MoveTutorialId = "move";

        /// <summary>둘러보기 튜토리얼 id</summary>
        const string LookTutorialId = "look";

        /// <summary>달리기 튜토리얼 id</summary>
        const string SprintTutorialId = "sprint";

        /// <summary>전초기지 문구 테이블</summary>
        static readonly TableReference Table = "Hub";

        /// <summary>이 상태의 씬 이름 (빌드 목록과 같음)</summary>
        public override string SceneName => Scene;

        /// <summary>들어올 때 로딩창에 팁을 띄우고 넘기기 버튼을 기다림 (플레이 씬)</summary>
        public override bool WaitsForContinue => true;

        /// <summary>Esc로 일시정지 메뉴를 열 수 있음 (플레이 씬)</summary>
        public override bool UsesPauseMenu => true;

        /// <summary>씬이 내려갔는지 (뷰가 없으면 true)</summary>
        protected override bool IsSceneGone => _view == null;

        /// <summary>화면 글자가 지워졌는지 (Play를 끌 때처럼 씬이 내려가는 중이면 true)</summary>
        protected override bool IsHudGone => _view == null || _view.Hud == null;

        /// <summary>상호작용 안내 글 (화면 글자 묶음 안. 씬이 내려가는 중이면 null)</summary>
        protected override LocalizeStringEvent InteractPrompt => _view != null ? _view.InteractPrompt : null;

        /// <summary>이 씬의 화면 참조</summary>
        HubView _view;

        /// <summary>판 시계 캡슐 (기지 쪽)</summary>
        ClockService _clock;

        /// <summary>여관 캡슐</summary>
        InnService _inn;

        /// <summary>원정 캡슐</summary>
        ExpeditionService _expedition;

        /// <summary>용병 파티 캡슐 (영입 쪽)</summary>
        RecruitService _recruit;

        /// <summary>의뢰 캡슐 (전초기지 쪽)</summary>
        QuestService _quest;

        /// <summary>책상 캡슐</summary>
        DeskService _desk;

        /// <summary>여관 하위 상태 (여관 주인 대화)</summary>
        InnSubState _innSubState;

        /// <summary>침대·잠 하위 상태 (침대 대화, 자고 일어나기)</summary>
        SleepSubState _sleepSubState;

        /// <summary>자는 사이 목표가 바뀌었는지 (잠 연출이 다 걷힌 뒤 알림)</summary>
        bool _wakeObjectiveChanged;

        /// <summary>플레이어가 여관 방 안에 있는지 (손이 비고 N은 책상으로)</summary>
        bool _inRoom;

        /// <summary>이번 진입이 첫 도착이라 역마차 연출을 트는지 (OnSceneReady에서 정함)</summary>
        bool _arriving;

        /// <summary>이번 진입이 숲에서 돌아온 것인지 (정문 밖에서 시작. 생성자 값으로 OnSceneReady에서 정함)</summary>
        bool _returning;

        /// <summary>이번 진입이 숲에서 죽어 부활한 것인지 (여관 방 침대·정문에서 시작. 생성자 값으로 OnSceneReady에서 정함)</summary>
        bool _respawning;

        /// <summary>이번 진입에서 주가 바뀌어 새 후보·게시판을 받았는지 (첫 주 제외. 경비병 자막)</summary>
        bool _newWeek;

        /// <summary>어떻게 들어왔는지 (생성자로 받음)</summary>
        readonly HubArrival _arrival;

        #region HubState - 전초기지 상태 만들기 (어떻게 들어왔는지를 받음. 숲 귀환·죽음은 숲 상태가 넘김)
        /// <param name="arrival">어떻게 들어왔는지 (기본: 그냥 들어옴)</param>
        public HubState(HubArrival arrival = HubArrival.Normal) => _arrival = arrival;
        #endregion

        #region OnSceneReady - 캡슐(시계·여관·원정·영입·의뢰·임무 일지·코덱스·연구·책상·마나·남은 체력·메모라이즈·생태계)과 여관·침대 하위 상태를 만들어 잇고 (방을 잡음 → 목표, 금화·식량이 바뀜 → 금화 표시, 잠 → 조작·화면 글자·설 자리·날짜 표시·목표, 연구 다 배움 → 코덱스·토스트, 책상·손에 든 코덱스의 연습·따라 그리기 판정 → 소리·튜토리얼, 메모라이즈로 누른 주문 → 칸·토스트, 장을 펼침 → 칸 줄, 기회 없음 → 토스트, 메뉴 임무 일지·주문 도감에 출처. 손에 든 코덱스·연구·칸 줄은 BindPlay), 게시판을 오늘에 맞추고 주가 바뀌었으면 새 후보·의뢰를 받음. 첫 도착이면 플레이어를 하차 지점에 두고 숨김·화면 글자 숨김(연출 뒤 켬), 숲에서 죽었으면 체력과 마나를 가득 채우고 여관 방 침대(방값 기간이 아니면 정문 안쪽), 숲에서 돌아왔으면 정문 밖, 아니면 시작 위치. 파티 수·금화·날짜 표시, 안내 글 숨김, 메모라이즈 칸 줄(첫 도착이면 연출 뒤 켬), 코덱스 표지(이름·마법진)·화면 양피지 마법진 장식, 스태미나 막대
        protected override void OnSceneReady()
        {
            _view = FindView<HubView>();
            if (_view == null) return;
            // 이번 판 데이터
            RunEntry run = Game.Run;
            _clock = new ClockService(run.Clock);
            _inn = new InnService(run.Inn);
            _expedition = new ExpeditionService(run.Expedition);
            _recruit = new RecruitService(run.Party);
            _quest = new QuestService(run.Quest, id => _ecosystem.CountAt(id));
            _journal = new JournalService(run.Journal);
            _codex = new CodexService(run.Codex, DataManager.Instance.Spells, DataManager.Instance.Runes);
            _research = new ResearchService(run.Research, DataManager.Instance.Runes, DataManager.Instance.Codices, () => _clock.Day);
            _mana = new ManaService(run.Mana);
            _health = new HealthService(run.Health);
            _memorize = new MemorizeService(run.Memorize, () => _clock.Day);
            OpenEcosystem(_quest.IsWanted);
            _innSubState = new InnSubState(_inn, _clock, _expedition, PartySize);
            _innSubState.RoomRented += OnRoomRented;
            _innSubState.MoneyChanged += RefreshMoney;
            _sleepSubState = new SleepSubState(_view, _inn, _clock, _mana, _health, _memorize, _recruit, RefreshWeek);
            _sleepSubState.Started += OnSleepStarted;
            _sleepSubState.Slept += OnSlept;
            _sleepSubState.Woke += OnWoke;
            _view.Codex.PracticeCompleted += OnPracticeCompleted;
            _view.Codex.MemorizePicked += OnMemorizePicked;
            _view.Codex.PagesOpenChanged += OnPagesOpenChanged;
            _view.Codex.MemorizeNoChance += OnMemorizeNoChance;
            _desk = new DeskService(_view.DeskSequence, _view.Codex, _view.Draw, _view.Player.Head, _view.DeskSeat);
            _desk.Left += OnDeskLeft;
            BindPlay(_view.Hands, _view.MemorizeBar, _view.Detector, _view.Draw, false);
            _arriving = !run.HasArrived;
            _respawning = !_arriving && _arrival == HubArrival.FromDeath;
            if (_respawning)
            {
                _mana.Refill();
                _health.Refill();
            }
            _returning = !_arriving && _arrival == HubArrival.FromField;
            _newWeek = RefreshWeek();
            PlacePlayer(_arriving ? _view.ArrivalPoint : _respawning ? RespawnPoint() : _returning ? _view.ReturnPoint : _view.Spawn);
            _view.Player.gameObject.SetActive(!_arriving);
            _view.Hud.SetActive(!_arriving);
            _view.MemorizeBar.gameObject.SetActive(!_arriving);
            _view.InteractPrompt.gameObject.SetActive(false);
            RefreshParty();
            RefreshMoney();
            RefreshDate();
            _view.Codex.ShowCover(run.PlayerName, DataManager.Instance.Runes);
            _view.Draw.SetDecoration(MagicCircleLayoutCalculator.Decoration(DataManager.Instance.Runes));
            UIManager.Instance.SetJournalSource(JournalNow);
            UIManager.Instance.SetCodexSource(_codex, run.PlayerName, DataManager.Instance.Runes);
            _view.Stamina.Bind(_view.Player);
        }
        #endregion

        #region Reveal - 커서 잠금. 첫 도착이면 연출을 틀고 끝나면 조작 시작, 아니면 바로 조작 시작·목표를 맞춤. 숲에서 죽어 왔으면 깨어남 토스트 (모험가가 거미굴에 묶인 채면 어떻게 왔든 그 토스트). 숲에서 돌아왔으면 경비병 자막(그사이 주가 바뀌었으면 역마차 얘기) → 끝나면 목표 알림 (의뢰는 접수원에게 보고해야 끝남)
        public override void Reveal()
        {
            if (_view == null) return;
            Cursor.lockState = CursorLockMode.Locked;
            if (_arriving)
            {
                _view.Opening.Finished += OnOpeningFinished;
                _view.Opening.Play();
                return;
            }
            StartControl();
            UpdateObjective(false);
            if (_recruit.Tied.Length > 0) UIManager.Instance.ShowToast(Table, TiedKey, RecruitService.NamesOf(_recruit.Tied));
            else if (_respawning) UIManager.Instance.ShowToast(Table, _inn.HasRoom(_clock.Day) ? RespawnInnKey : RespawnGateKey);
            if (!_returning) return;
            UIManager.Instance.ShowSubtitle(new LocalizedString(Table, GuardKey), new LocalizedString(Table, _newWeek ? GuardWelcomeWeekKey : GuardWelcomeKey), NotifyObjective);
        }
        #endregion

        #region RespawnPoint - 숲에서 죽어 깨어나는 곳: 오늘 방값 기간이면 여관 방 침대 옆, 아니면 정문 안쪽
        Transform RespawnPoint() => _inn.HasRoom(_clock.Day) ? _view.BedPoint : _view.Spawn;
        #endregion

        #region PlacePlayer - 플레이어를 지점으로 옮김. 여관 방 안 지점이면 손을 비우고 (코덱스는 책상 위), 아니면 왼손에 코덱스·오른손에 지팡이를 듦
        /// <param name="point">옮길 지점</param>
        void PlacePlayer(Transform point)
        {
            _view.Player.PlaceAt(point);
            _inRoom = point.IsChildOf(_view.Room);
            _view.Hands.SetHeld(!_inRoom);
        }
        #endregion

        #region OnOpeningFinished - 연출이 끝남: 도착 표시, 플레이어·화면 글자·메모라이즈 칸 줄 켜고 조작 시작 (연출 카메라는 이미 꺼져서 같은 프레임에 플레이어 카메라로 넘어감). 첫 목표를 정하고 동승 용병 대사 자막 → 끝나면 임무 일지 갱신 알림
        void OnOpeningFinished()
        {
            _view.Opening.Finished -= OnOpeningFinished;
            _arriving = false;
            Game.Run.HasArrived = true;
            _view.Player.gameObject.SetActive(true);
            _view.Hud.SetActive(true);
            _view.MemorizeBar.gameObject.SetActive(true);
            StartControl();
            UpdateObjective(false);
            UIManager.Instance.ShowSubtitle(_view.ArrivalSpeaker, _view.ArrivalLine, NotifyObjective);
        }
        #endregion

        #region StartControl - 지점 알림·메모라이즈 키 구독, 조작·지점 찾기 켬 (로딩창을 넘길 때 누른 키는 구독 전이라 안 들어감), 안 배운 조작 안내 알림
        void StartControl()
        {
            _view.Detector.TargetChanged += OnTargetChanged;
            _view.Detector.Interacted += OnInteracted;
            ListenMemorizeModeKey();
            SetControl(true);
            // 안 배운 조작 안내만 차례로 12시에 (배운 건 TutorialManager가 거름)
            TutorialManager.Instance.Notify(MoveTutorialId);
            TutorialManager.Instance.Notify(LookTutorialId);
            TutorialManager.Instance.Notify(SprintTutorialId);
        }
        #endregion

        #region SetControl - 손(코덱스 키)·조작·지점 찾기 켜고 끄기 (문을 드나드는 페이드·잠 연출 동안 끔. 손을 먼저 꺼야 펼친 코덱스를 덮으며 켠 지점 찾기가 다시 꺼짐. 씬이 내려갔으면 무시)
        /// <param name="on">켤지</param>
        void SetControl(bool on)
        {
            if (_view == null) return;
            _view.Hands.enabled = on;
            _view.Player.enabled = on;
            _view.Detector.enabled = on;
        }
        #endregion

        #region Exit - 연출(첫 도착·잠) 중이면 알림 없이 멈춤, 알림·메모라이즈 키 구독 해제, 책상이면 코덱스를 바로 덮고 머리를 바로 되돌림(책상 캡슐), 조작·지점 찾기 끔, 여관·침대 하위 상태 알림 구독 해제, 메모라이즈 칸 줄을 놓음 (손 알림·메모라이즈 키·칸 줄·연구 알림은 조작을 끈 뒤 UnbindPlay), 커서 풀기, 조작 안내·자막 정리, 메뉴 임무 일지·주문 도감 출처를 놓음
        public override void Exit()
        {
            if (_view != null)
            {
                _view.Opening.Finished -= OnOpeningFinished;
                _view.Opening.Cancel();
                _view.Sleep.Stop();
                _view.Detector.TargetChanged -= OnTargetChanged;
                _view.Detector.Interacted -= OnInteracted;
                _view.Codex.PracticeCompleted -= OnPracticeCompleted;
                _view.Codex.MemorizePicked -= OnMemorizePicked;
                _view.Codex.PagesOpenChanged -= OnPagesOpenChanged;
                _view.Codex.MemorizeNoChance -= OnMemorizeNoChance;
                if (_desk != null)
                {
                    _desk.Left -= OnDeskLeft;
                    _desk.ForceStop();
                }
                SetControl(false);
            }
            if (_innSubState != null)
            {
                _innSubState.RoomRented -= OnRoomRented;
                _innSubState.MoneyChanged -= RefreshMoney;
            }
            if (_sleepSubState != null)
            {
                _sleepSubState.Started -= OnSleepStarted;
                _sleepSubState.Slept -= OnSlept;
                _sleepSubState.Woke -= OnWoke;
            }
            UnbindPlay();
            TutorialManager.Instance.Clear();
            UIManager.Instance.HideSubtitle();
            UIManager.Instance.ClearJournalSource();
            UIManager.Instance.ClearCodexSource();
            Cursor.lockState = CursorLockMode.None;
        }
        #endregion

        #region OnInteracted - 처음 쓰면 상호작용 배움. 문이면 드나들고, 아니면 지점 id로 나눔: 여관 주인·접수원·게시판·경비병·코덱스·침대. 모르는 id는 경고
        /// <param name="target">상호작용 키를 누를 때 바라본 지점</param>
        void OnInteracted(InteractPointView target)
        {
            TutorialManager.Instance.MarkLearned(InteractTutorialId);
            if (target.TryGetComponent(out DoorView door))
            {
                UseDoor(target, door);
                return;
            }
            switch (target.Id)
            {
                case InnkeeperId: _innSubState.Talk(); break;
                case ClerkId: TalkClerk(); break;
                case BoardId: OpenBoard(); break;
                case GuardId: TalkGuard(); break;
                case CodexId: UseDesk(); break;
                case BedId: _sleepSubState.Talk(); break;
                default: Debug.LogWarning($"[Hub] 모르는 지점 id: {target.Id} ({target.name})"); break;
            }
        }
        #endregion

        #region OnRoomRented - 방을 잡음 (여관 하위 상태 알림): 목표를 맞추고 바뀌었으면 알림
        void OnRoomRented() => UpdateObjective(true);
        #endregion

        #region OnSleepStarted - 잠들기 시작함 (침대·잠 하위 상태 알림): 조작·화면 글자·메모라이즈 칸 줄을 끔
        void OnSleepStarted()
        {
            SetControl(false);
            _view.Hud.SetActive(false);
            _view.MemorizeBar.gameObject.SetActive(false);
        }
        #endregion

        #region OnSlept - 덮인 사이 다음 날 아침이 됨 (침대·잠 하위 상태 알림): 침대 옆에 세우고 날짜·파티 수 표시와 목표를 맞춤 (목표가 바뀌었으면 다 걷힌 뒤 알림)
        void OnSlept()
        {
            PlacePlayer(_view.BedPoint);
            RefreshDate();
            RefreshParty();
            _wakeObjectiveChanged = UpdateObjective(false);
        }
        #endregion

        #region OnWoke - 잠 연출이 다 걷힘 (침대·잠 하위 상태 알림): 화면 글자·메모라이즈 칸 줄·조작을 켜고, 자는 사이 목표가 바뀌었으면 알림
        void OnWoke()
        {
            _view.Hud.SetActive(true);
            _view.MemorizeBar.gameObject.SetActive(true);
            SetControl(true);
            if (_wakeObjectiveChanged) NotifyObjective();
        }
        #endregion

        #region UseDoor - 방 문은 오늘 방값 기간이어야 열림. 화면이 덮인 사이 도착 지점으로 옮기고, 다 걷히면 조작을 돌려줌
        /// <param name="target">쓴 문 지점</param>
        /// <param name="door">문 도착 지점</param>
        void UseDoor(InteractPointView target, DoorView door)
        {
            if (door.Destination == null)
            {
                Debug.LogError($"[Hub] 문 도착 지점 없음: {target.name}", target);
                return;
            }
            if (string.Equals(target.Id, RoomDoorId, StringComparison.Ordinal) && !_inn.HasRoom(_clock.Day))
            {
                UIManager.Instance.ShowToast(Table, RoomLockedKey);
                return;
            }
            if (!UIManager.Instance.FadeThrough(() => PlacePlayer(door.Destination), () => SetControl(true))) return;
            SetControl(false);
        }
        #endregion

        #region HandleCancel - Esc: 책상이면 책상 캡슐이, 손에 든 코덱스를 펼쳤으면 손이 처리 (그리는 중엔 그리기 취소, 아니면 일어나거나 덮음), 잠 연출 중이면 먹음 (일시정지 메뉴 안 엶). 아니면 처리 안 함
        public override bool HandleCancel() => _view != null && ((_desk != null && _desk.HandleCancel()) || _view.Hands.HandleCancel() || _view.Sleep.IsPlaying);
        #endregion

        #region LineOk - 한마디 + 알았어 (경비병·접수원)
        /// <param name="speakerKey">말한 사람 키</param>
        /// <param name="lineKey">대사 키</param>
        /// <param name="lineArgs">대사 자리 값</param>
        void LineOk(string speakerKey, string lineKey, params object[] lineArgs)
        {
            // 하나뿐인 선택지
            var choices = new[] { new DialogueChoiceEntry(Table, ChoiceOkKey, UIManager.Instance.HideDialogue) };
            UIManager.Instance.ShowDialogue(Table, speakerKey, lineKey, choices, lineArgs);
        }
        #endregion

        #region PartySize - 원정 인원 (플레이어 + 파티 용병)
        int PartySize() => 1 + _recruit.MemberCount;
        #endregion

        #region RefreshParty - 파티 수 표시 갱신 ({0}/{1})
        void RefreshParty()
        {
            _view.PartyText.StringReference.Arguments = new object[] { _recruit.MemberCount, RecruitService.MaxMembers };
            _view.PartyText.RefreshString();
        }
        #endregion

        #region RefreshMoney - 금화·식량 표시 갱신 ({0} 금화, {1} 식량 인분)
        void RefreshMoney()
        {
            _view.MoneyText.StringReference.Arguments = new object[] { Game.Run.Gold, _expedition.Rations };
            _view.MoneyText.RefreshString();
        }
        #endregion

        #region RefreshDate - 날짜 표시 갱신 ({0} 날짜, {1} 주)
        void RefreshDate() => SetArgs(_view.DateText, _clock.Day, _clock.Week);
        #endregion

        #region SetArgs - 글자에 자리 값을 넣고 다시 읽음 (키는 씬에 넣어 둔 것)
        /// <param name="text">넣을 글자</param>
        /// <param name="args">자리 값</param>
        static void SetArgs(LocalizeStringEvent text, params object[] args)
        {
            text.StringReference.Arguments = args;
            text.RefreshString();
        }
        #endregion
    }
}
