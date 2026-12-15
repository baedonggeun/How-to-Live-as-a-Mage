using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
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

    /// <summary>전초기지. 첫 도착이면 역마차 연출부터. 1인칭으로 돌아다니며 상호작용 키(F)로 여관(방값 7일치·식량)·여관 방 책상(코덱스: 룬 주문·다중 룬 마법·주문 연습·연구. 방 밖에선 왼손에 든 코덱스를 C로 펼침. 주문 연습은 코덱스를 편 채 화면 양피지에 그림, 메모라이즈 N은 방에선 책상으로 가서 펼침)·여관 방 침대(자면 다음 날 아침, 마나가 가득 차고 그날 메모라이즈 기회)·길드(영입·게시판·의뢰 보고)·정문(경비병)을 씀 → 숲. 숲에서 죽어 깨어나면 마나가 가득. 들어올 때와 잠 깰 때 주가 바뀌었으면 새 영입 후보·게시판 의뢰가 옴 (여러 주가 지나도 한 번). 시계·여관·원정·영입·의뢰·연구·임무 일지·코덱스·책상·마나·메모라이즈는 캡슐이 맡고, 여기선 캡슐을 만들어 이음 (대화 선택지·금화·보상·토스트·목표·화면 글자·메모라이즈 칸 줄·화면 전환·잠 연출·주문 연습 소리). 단축키 칸은 보이기만 하고 시전은 안 됨</summary>
    public sealed partial class HubState : FlowStateBase
    {
        /// <summary>이 상태의 씬 이름</summary>
        public const string Scene = "Outpost";

        /// <summary>메모라이즈 입력 액션 경로 (전역 액션, N)</summary>
        const string MemorizeModeActionPath = "Player/MemorizeMode";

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

        /// <summary>경비병: 용병이 모자랄 때 대사 키 ({0} 필요한 인원)</summary>
        const string PartyRequiredKey = "hub.party_required";

        /// <summary>의뢰를 받았을 때 토스트 키 ({0} 의뢰 이름)</summary>
        const string QuestTakenKey = "hub.quest_taken";

        /// <summary>게시판에서 의뢰를 바꿨을 때 토스트 키 ({0} 새 의뢰 이름)</summary>
        const string QuestSwitchedKey = "hub.quest_switched";

        /// <summary>경비병: 의뢰 없이 나가려 할 때 대사 키</summary>
        const string QuestRequiredKey = "hub.quest_required";

        /// <summary>방값 기간이 아닐 때 방 문을 쓰면 토스트 키</summary>
        const string RoomLockedKey = "hub.room_locked";

        /// <summary>여관 주인 이름 키 (지점 이름·말한 사람)</summary>
        const string InnkeeperKey = "hub.innkeeper";

        /// <summary>길드 접수원 이름 키</summary>
        const string ClerkKey = "hub.clerk";

        /// <summary>경비병 이름 키</summary>
        const string GuardKey = "hub.guard";

        /// <summary>침대 이름 키 (지점 이름·말한 사람)</summary>
        const string BedKey = "hub.bed";

        /// <summary>여관 주인: 처음 말 걸 때 대사 키</summary>
        const string InnGreetKey = "hub.innkeeper.greet";

        /// <summary>여관 주인: 방을 잡은 뒤 대사 키 (길드를 알려 줌)</summary>
        const string InnRentedKey = "hub.innkeeper.rented";

        /// <summary>여관 주인: 식량을 판 뒤 대사 키 ({0} 지금 식량 인분)</summary>
        const string InnFoodKey = "hub.innkeeper.food_bought";

        /// <summary>여관 주인: 금화가 모자랄 때 대사 키</summary>
        const string InnNoGoldKey = "hub.innkeeper.no_gold";

        /// <summary>길드 접수원: 말 걸 때 대사 키</summary>
        const string ClerkGreetKey = "hub.clerk.greet";

        /// <summary>접수원: 보고 성공 대사 키 ({0} 의뢰 이름, {1} 금화, {2} 보상 코덱스 이름)</summary>
        const string ReportSuccessKey = "hub.clerk.report_success";

        /// <summary>접수원: 보고 성공인데 줄 코덱스가 없을 때 대사 키 ({0} 의뢰 이름, {1} 금화)</summary>
        const string ReportGoldKey = "hub.clerk.report_gold";

        /// <summary>접수원: 아직 소탕 중일 때 대사 키 ({0} 남은 기간 일)</summary>
        const string ReportProgressKey = "hub.clerk.report_wip";

        /// <summary>접수원: 기간이 지나 실패일 때 대사 키 ({0} 의뢰 이름)</summary>
        const string ReportFailedKey = "hub.clerk.report_failed";

        /// <summary>경비병: 식량이 모자랄 때 대사 키 ({0} 필요한 인분)</summary>
        const string GuardNoFoodKey = "hub.guard.no_food";

        /// <summary>경비병: 나갈 수 있을 때 대사 키</summary>
        const string GuardReadyKey = "hub.guard.ready";

        /// <summary>경비병: 숲에서 돌아왔을 때 자막 키</summary>
        const string GuardWelcomeKey = "hub.guard.welcome";

        /// <summary>경비병: 숲에 있는 동안 주가 바뀌어 돌아왔을 때 자막 키</summary>
        const string GuardWelcomeWeekKey = "hub.guard.welcome_week";

        /// <summary>침대: 잘지 묻는 줄 키 ({0} 방값 남은 날)</summary>
        const string BedLineKey = "hub.bed.line";

        /// <summary>침대: 방값 기간이 끝나 못 잘 때 줄 키</summary>
        const string BedLockedKey = "hub.bed.locked";

        /// <summary>숲에서 죽어 여관 방에서 깨어났을 때 토스트 키</summary>
        const string RespawnInnKey = "hub.respawn.inn";

        /// <summary>숲에서 죽어 정문에서 깨어났을 때 토스트 키 (방값 기간이 아닐 때)</summary>
        const string RespawnGateKey = "hub.respawn.gate";

        /// <summary>선택지: 방 잡기 키 ({0} 방값, {1} 날 수)</summary>
        const string ChoiceRentKey = "hub.choice.rent";

        /// <summary>선택지: 식량 하루치 사기 키 ({0} 값)</summary>
        const string ChoiceFoodKey = "hub.choice.food";

        /// <summary>선택지: 용병 구하기 키</summary>
        const string ChoiceRecruitKey = "hub.choice.recruit";

        /// <summary>선택지: 의뢰 보고 키</summary>
        const string ChoiceReportKey = "hub.choice.report";

        /// <summary>선택지: 자기 키</summary>
        const string ChoiceSleepKey = "hub.choice.sleep";

        /// <summary>선택지: 출발 키</summary>
        const string ChoiceDepartKey = "hub.depart";

        /// <summary>선택지: 아직 (안 나감) 키</summary>
        const string ChoiceStayKey = "hub.choice.stay";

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

        /// <summary>상호작용 튜토리얼 id (12시 안내 없음, 처음 상호작용 키를 쓰면 배움)</summary>
        const string InteractTutorialId = "interact";

        /// <summary>목표가 바뀌었을 때 토스트 키 ({0} 목표 이름, Menu 테이블)</summary>
        const string ObjectiveUpdatedKey = "menu.journal.updated";

        /// <summary>주문 그리기 튜토리얼 id (책상 연습·따라 그리기에서 판정하면 배움, 직접 취소는 뺌)</summary>
        const string DrawTutorialId = "draw";

        /// <summary>코덱스 튜토리얼 id (손에 든 코덱스를 펼치면 배움)</summary>
        const string CodexTutorialId = "codex";

        /// <summary>룬·주문을 다 익혀 내 코덱스에 옮겨 적었을 때 토스트 키 ({0} 룬 주문·마법 이름, Codex 테이블)</summary>
        const string ResearchLearnedKey = "codex.toast.learned";

        /// <summary>전초기지 문구 테이블</summary>
        static readonly TableReference Table = "Hub";

        /// <summary>메뉴 창 문구 테이블</summary>
        static readonly TableReference MenuTable = "Menu";

        /// <summary>코덱스 문구 테이블 (연구·메모라이즈 토스트)</summary>
        static readonly TableReference CodexTable = "Codex";

        /// <summary>이 상태의 씬 이름 (빌드 목록과 같음)</summary>
        public override string SceneName => Scene;

        /// <summary>들어올 때 로딩창에 팁을 띄우고 넘기기 버튼을 기다림 (플레이 씬)</summary>
        public override bool WaitsForContinue => true;

        /// <summary>Esc로 일시정지 메뉴를 열 수 있음 (플레이 씬)</summary>
        public override bool UsesPauseMenu => true;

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

        /// <summary>연구 캡슐 (가진 남의 코덱스·하루 한 번 공부)</summary>
        ResearchService _research;

        /// <summary>책상 캡슐</summary>
        DeskService _desk;

        /// <summary>코덱스 캡슐 (판정·이름·등록. 책상 코덱스·메뉴 주문 도감에 넘김)</summary>
        CodexService _codex;

        /// <summary>마나 캡슐 (자고 일어나거나 죽었다 깨어나면 가득. 메모라이즈 칸 줄에 넘김)</summary>
        ManaService _mana;

        /// <summary>메모라이즈 캡슐 (단축키 칸·기회. 메모라이즈 칸 줄에 넘김)</summary>
        MemorizeService _memorize;

        /// <summary>임무 일지 캡슐 (지금 목표)</summary>
        JournalService _journal;

        /// <summary>메모라이즈 입력 (N. 조작을 시작할 때 구독)</summary>
        InputAction _memorizeModeKey;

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

        /// <summary>자는 사이 목표가 바뀌었는지 (잠 연출이 다 걷힌 뒤 알림)</summary>
        bool _wakeObjectiveChanged;

        /// <summary>어떻게 들어왔는지 (생성자로 받음)</summary>
        readonly HubArrival _arrival;

        #region HubState - 전초기지 상태 만들기 (어떻게 들어왔는지를 받음. 숲 귀환·죽음은 숲 상태가 넘김)
        /// <param name="arrival">어떻게 들어왔는지 (기본: 그냥 들어옴)</param>
        public HubState(HubArrival arrival = HubArrival.Normal) => _arrival = arrival;
        #endregion

        #region OnSceneReady - 캡슐(시계·여관·원정·영입·의뢰·임무 일지·코덱스·연구·책상·마나·메모라이즈)을 만들어 잇고 (연구 다 배움 → 코덱스·토스트, 책상·손에 든 코덱스의 연습·따라 그리기 판정 → 소리·튜토리얼, 메모라이즈로 누른 주문 → 칸·토스트, 메모라이즈 켬 → 칸 줄, 기회 없음 → 토스트, 메뉴 임무 일지·주문 도감에 출처), 게시판을 오늘에 맞추고 주가 바뀌었으면 새 후보·의뢰를 받음. 첫 도착이면 플레이어를 하차 지점에 두고 숨김·화면 글자 숨김(연출 뒤 켬), 숲에서 죽었으면 마나를 가득 채우고 여관 방 침대(방값 기간이 아니면 정문 안쪽), 숲에서 돌아왔으면 정문 밖, 아니면 시작 위치. 파티 수·금화·날짜 표시, 안내 글 숨김, 메모라이즈 칸 줄(첫 도착이면 연출 뒤 켬), 코덱스 표지(이름·마법진)·화면 양피지 마법진 장식, 스태미나 막대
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
            _quest = new QuestService(run.Quest);
            _journal = new JournalService(run.Journal);
            _codex = new CodexService(run.Codex, DataManager.Instance.Spells, DataManager.Instance.Runes);
            _research = new ResearchService(run.Research, DataManager.Instance.Runes, DataManager.Instance.Codices, () => _clock.Day);
            _research.RuneLearned += OnRuneLearned;
            _research.SpellLearned += OnSpellLearned;
            _mana = new ManaService(run.Mana);
            _memorize = new MemorizeService(run.Memorize, () => _clock.Day);
            _view.Codex.PracticeCompleted += OnPracticeCompleted;
            _view.Codex.MemorizePicked += OnMemorizePicked;
            _view.Codex.MemorizeModeChanged += OnMemorizeModeChanged;
            _view.Codex.MemorizeNoChance += OnMemorizeNoChance;
            _desk = new DeskService(_view.DeskSequence, _view.Codex, _view.Draw, _view.Player.Head, _view.DeskSeat);
            _desk.Left += OnDeskLeft;
            _view.Hands.Init(_codex, _research, _view.Draw, run.PlayerName, DataManager.Instance.Runes, false, () => _memorize.CanEdit);
            _view.Hands.PracticeCompleted += OnPracticeCompleted;
            _view.Hands.MemorizePicked += OnMemorizePicked;
            _view.Hands.MemorizeModeChanged += OnMemorizeModeChanged;
            _view.Hands.MemorizeNoChance += OnMemorizeNoChance;
            _view.Hands.ReadingChanged += OnReadingChanged;
            _view.MemorizeBar.Bind(_memorize, _mana);
            _arriving = !run.HasArrived;
            _respawning = !_arriving && _arrival == HubArrival.FromDeath;
            if (_respawning) _mana.Refill();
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

        #region Reveal - 커서 잠금. 첫 도착이면 연출을 틀고 끝나면 조작 시작, 아니면 바로 조작 시작·목표를 맞춤. 숲에서 죽어 왔으면 깨어남 토스트. 숲에서 돌아왔으면 경비병 자막(그사이 주가 바뀌었으면 역마차 얘기) → 끝나면 목표 알림 (의뢰는 접수원에게 보고해야 끝남)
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
            if (_respawning)
            {
                UIManager.Instance.ShowToast(Table, _inn.HasRoom(_clock.Day) ? RespawnInnKey : RespawnGateKey);
                return;
            }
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

        #region NotifyObjective - 지금 목표가 있으면 "임무 일지 갱신: 이름" 토스트
        void NotifyObjective()
        {
            // 지금 목표 (임무 일지 캡슐)
            ObjectiveSO objective = _journal.Current;
            if (objective == null) return;
            UIManager.Instance.ShowToast(MenuTable, ObjectiveUpdatedKey, objective.Title.GetLocalizedString());
        }
        #endregion

        #region StartControl - 지점 알림·메모라이즈 키 구독, 조작·지점 찾기 켬 (로딩창을 넘길 때 누른 키는 구독 전이라 안 들어감), 안 배운 조작 안내 알림
        void StartControl()
        {
            _view.Detector.TargetChanged += OnTargetChanged;
            _view.Detector.Interacted += OnInteracted;
            _memorizeModeKey = InputSystem.actions.FindAction(MemorizeModeActionPath);
            if (_memorizeModeKey != null) _memorizeModeKey.performed += OnMemorizeModeKey;
            else Debug.LogError($"[Hub] {MemorizeModeActionPath} 액션 없음. N으로 메모라이즈를 못 켬");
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

        #region Exit - 연출(첫 도착·잠) 중이면 알림 없이 멈춤, 알림·메모라이즈 키 구독 해제, 책상이면 코덱스를 바로 덮고 머리를 바로 되돌림(책상 캡슐), 조작·지점 찾기 끔, 메모라이즈 칸 줄을 놓음, 커서 풀기, 조작 안내·자막 정리, 메뉴 임무 일지·주문 도감 출처를 놓음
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
                _view.Codex.MemorizeModeChanged -= OnMemorizeModeChanged;
                _view.Codex.MemorizeNoChance -= OnMemorizeNoChance;
                if (_desk != null)
                {
                    _desk.Left -= OnDeskLeft;
                    _desk.ForceStop();
                }
                SetControl(false);
                _view.Hands.PracticeCompleted -= OnPracticeCompleted;
                _view.Hands.MemorizePicked -= OnMemorizePicked;
                _view.Hands.MemorizeModeChanged -= OnMemorizeModeChanged;
                _view.Hands.MemorizeNoChance -= OnMemorizeNoChance;
                _view.Hands.ReadingChanged -= OnReadingChanged;
                _view.MemorizeBar.Unbind();
            }
            if (_memorizeModeKey != null) _memorizeModeKey.performed -= OnMemorizeModeKey;
            _memorizeModeKey = null;
            if (_research != null)
            {
                _research.RuneLearned -= OnRuneLearned;
                _research.SpellLearned -= OnSpellLearned;
            }
            TutorialManager.Instance.Clear();
            UIManager.Instance.HideSubtitle();
            UIManager.Instance.ClearJournalSource();
            UIManager.Instance.ClearCodexSource();
            Cursor.lockState = CursorLockMode.None;
        }
        #endregion

        #region OnTargetChanged - 바라보는 지점이 있으면 "[키] 이름", 없으면 숨김 (Play를 끌 때처럼 안내 글이 먼저 지워졌으면 무시)
        /// <param name="target">바라보는 지점 (없으면 null)</param>
        void OnTargetChanged(InteractPointView target)
        {
            // 안내 글 (씬이 내려가는 중이면 없음)
            var prompt = _view != null ? _view.InteractPrompt : null;
            if (prompt == null) return;
            if (target == null)
            {
                prompt.gameObject.SetActive(false);
                return;
            }
            prompt.StringReference.Arguments = new object[] { _view.Detector.KeyName, target.Label.GetLocalizedString() };
            prompt.gameObject.SetActive(true);
            prompt.RefreshString();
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
                case InnkeeperId: TalkInnkeeper(InnGreetKey); break;
                case ClerkId: TalkClerk(); break;
                case BoardId: OpenBoard(); break;
                case GuardId: TalkGuard(); break;
                case CodexId: UseDesk(); break;
                case BedId: TalkBed(); break;
                default: Debug.LogWarning($"[Hub] 모르는 지점 id: {target.Id} ({target.name})"); break;
            }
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

        #region HandleCancel - Esc: 책상이면 책상 캡슐이, 손에 든 코덱스를 펼쳤으면 손이 처리 (그리는 중엔 그리기 취소, 아니면 일어나거나 덮음), 잠 연출 중이면 먹음 (일시정지 메뉴 안 엶). 아니면 처리 안 함
        public override bool HandleCancel() => _view != null && ((_desk != null && _desk.HandleCancel()) || _view.Hands.HandleCancel() || _view.Sleep.IsPlaying);
        #endregion

        #region TalkInnkeeper - 여관 주인 대화: 방 잡기(오늘 방값 기간이 아닐 때, 7일치)·식량 하루치 사기·그만
        /// <param name="lineKey">이번 대사 키</param>
        /// <param name="lineArgs">대사 자리 값</param>
        void TalkInnkeeper(string lineKey, params object[] lineArgs)
        {
            // 이번 선택지
            var choices = new List<DialogueChoiceEntry>();
            if (!_inn.HasRoom(_clock.Day)) choices.Add(new DialogueChoiceEntry(Table, ChoiceRentKey, RentRoom, InnService.RoomPrice, InnService.RoomDays));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceFoodKey, BuyFood, InnService.FoodPrice(PartySize())));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue));
            UIManager.Instance.ShowDialogue(Table, InnkeeperKey, lineKey, choices, lineArgs);
        }
        #endregion

        #region RentRoom - 금화가 되면 방값을 내고 여관 캡슐로 오늘부터 7일치 방을 잡음. 주인이 길드를 알려 주고 목표 갱신
        void RentRoom()
        {
            if (Game.Run.Gold < InnService.RoomPrice)
            {
                TalkInnkeeper(InnNoGoldKey);
                return;
            }
            Game.Run.Gold -= InnService.RoomPrice;
            _inn.Rent(_clock.Day);
            RefreshMoney();
            TalkInnkeeper(InnRentedKey);
            UpdateObjective(true);
        }
        #endregion

        #region BuyFood - 금화가 되면 지금 인원의 하루치 식량을 사서 원정 캡슐에 더함
        void BuyFood()
        {
            // 하루치 값 (금화)
            int price = InnService.FoodPrice(PartySize());
            if (Game.Run.Gold < price)
            {
                TalkInnkeeper(InnNoGoldKey);
                return;
            }
            Game.Run.Gold -= price;
            _expedition.AddRations(PartySize());
            RefreshMoney();
            TalkInnkeeper(InnFoodKey, _expedition.Rations);
        }
        #endregion

        #region TalkClerk - 길드 접수원 대화: 의뢰 보고(받은 의뢰가 있을 때)·용병 구하기·그만
        void TalkClerk()
        {
            // 이번 선택지
            var choices = new List<DialogueChoiceEntry>();
            if (_quest.HasQuest) choices.Add(new DialogueChoiceEntry(Table, ChoiceReportKey, Report));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceRecruitKey, OpenRecruit));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue));
            UIManager.Instance.ShowDialogue(Table, ClerkKey, ClerkGreetKey, choices);
        }
        #endregion

        #region Report - 접수원 보고 (의뢰 캡슐이 보고한 날로 판정): 성공이면 금화와 보상 코덱스(연구 캡슐이 안 가진 남의 코덱스 중에서)를 주고 결과 대사, 기간이 지났으면 실패 대사, 소탕 중이면 남은 기간. 목표 갱신
        void Report()
        {
            // 보고 결과와 보고한 의뢰
            QuestReport result = _quest.Report(_clock.Day, out QuestSO quest);
            switch (result)
            {
                case QuestReport.Success:
                    Game.Run.Gold += quest.RewardGold;
                    RefreshMoney();
                    // 받은 보상 코덱스 (줄 게 없으면 null)
                    OtherCodexSO codex = _research.GiveReward();
                    if (codex != null) LineOk(ClerkKey, ReportSuccessKey, quest.Title.GetLocalizedString(), quest.RewardGold, codex.Name.GetLocalizedString());
                    else LineOk(ClerkKey, ReportGoldKey, quest.Title.GetLocalizedString(), quest.RewardGold);
                    break;
                case QuestReport.Failed:
                    LineOk(ClerkKey, ReportFailedKey, quest.Title.GetLocalizedString());
                    break;
                case QuestReport.InProgress:
                    LineOk(ClerkKey, ReportProgressKey, _quest.DaysLeft(_clock.Day));
                    break;
                default:
                    UIManager.Instance.HideDialogue();
                    return;
            }
            UpdateObjective(true);
        }
        #endregion

        #region OpenRecruit - 영입 창을 엶 (후보는 그 주에 이미 뽑혀 있음. 대화는 창을 연 뒤 닫아서 게임이 안 풀림)
        void OpenRecruit()
        {
            ShowRecruit();
            UIManager.Instance.HideDialogue();
        }
        #endregion

        #region ShowRecruit - 영입 창을 지금 후보·파티 복사본으로 띄움 (영입·내보내기 뒤에도 다시 불러 목록을 새로 넘김)
        void ShowRecruit() => UIManager.Instance.ShowRecruit(_recruit.Candidates, _recruit.Members, RecruitService.MaxMembers, Hire, Dismiss);
        #endregion

        #region Hire - 영입 캡슐이 후보를 파티로 옮기면(자리가 있을 때) 창 목록·파티 수·목표 갱신
        /// <param name="entry">영입할 후보</param>
        void Hire(MercenaryEntry entry)
        {
            if (!_recruit.Hire(entry)) return;
            ShowRecruit();
            RefreshParty();
            UpdateObjective(true);
        }
        #endregion

        #region Dismiss - 영입 캡슐이 파티원을 후보로 되돌리면 창 목록·파티 수·목표 갱신
        /// <param name="entry">내보낼 파티원</param>
        void Dismiss(MercenaryEntry entry)
        {
            if (!_recruit.Dismiss(entry)) return;
            ShowRecruit();
            RefreshParty();
            UpdateObjective(true);
        }
        #endregion

        #region OpenBoard - 게시판 창: 게시판을 오늘에 맞춘 뒤(보고해서 빈 자리 포함) 받은 의뢰와 이번 주 의뢰를 보임 (받기·바꾸기는 의뢰 캡슐이 정함)
        void OpenBoard()
        {
            RefreshWeek();
            UIManager.Instance.ShowQuestBoard(BoardNow(), TakeQuest);
        }
        #endregion

        #region BoardNow - 게시판 창에 보일 것: 의뢰 캡슐의 받은 의뢰·지금 보고하면 어떻게 되는지·남은 기간, 이번 주 의뢰, 받기·바꾸기를 누를 수 있는지, 연구 캡슐에 줄 코덱스가 남았는지
        QuestBoardSpec BoardNow() => new(_quest.Held, _quest.Status(_clock.Day), _quest.DaysLeft(_clock.Day), _quest.Board, _quest.CanTake(_clock.Day), _research.CanGiveReward);
        #endregion

        #region TakeQuest - 의뢰 캡슐로 게시판 의뢰를 받거나 바꿈 (못 받으면 무시). 창을 새로 그리고, 목표가 바뀌면 목표 알림, 아니면 "의뢰를 받았어"·"의뢰를 바꿨어" 토스트
        /// <param name="quest">받을 의뢰</param>
        void TakeQuest(QuestSO quest)
        {
            // 바꾸기인지 (받은 의뢰가 있었는지)
            bool switching = _quest.HasQuest;
            if (!_quest.Take(quest, _clock.Day)) return;
            UIManager.Instance.ShowQuestBoard(BoardNow(), TakeQuest);
            if (!UpdateObjective(true)) UIManager.Instance.ShowToast(Table, switching ? QuestSwitchedKey : QuestTakenKey, quest.Title.GetLocalizedString());
        }
        #endregion

        #region TalkGuard - 정문 경비병: 원정 캡슐이 첫 출발 전 모자란 것(용병·의뢰·식량)을 찾으면 말로 막음. 됐거나 첫 출발 뒤면 출발·아직
        void TalkGuard()
        {
            switch (_expedition.Check(_recruit.MemberCount, RecruitService.MaxMembers, _quest.HasQuest, NeededRations()))
            {
                case ExpeditionBlock.Party:
                    LineOk(GuardKey, PartyRequiredKey, RecruitService.MaxMembers);
                    return;
                case ExpeditionBlock.Quest:
                    LineOk(GuardKey, QuestRequiredKey);
                    return;
                case ExpeditionBlock.Food:
                    LineOk(GuardKey, GuardNoFoodKey, NeededRations());
                    return;
            }
            // 나갈 때 선택지
            var choices = new[]
            {
                new DialogueChoiceEntry(Table, ChoiceDepartKey, Depart),
                new DialogueChoiceEntry(Table, ChoiceStayKey, UIManager.Instance.HideDialogue),
            };
            UIManager.Instance.ShowDialogue(Table, GuardKey, GuardReadyKey, choices);
        }
        #endregion

        #region LineOk - 한마디 + 알았어 (경비병·접수원·침대)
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

        #region Depart - 원정 캡슐이 출발 표시(식량은 숲에서 하루마다 먹음), 대화를 닫고 숲으로
        void Depart()
        {
            _expedition.Depart();
            UpdateObjective(false);
            UIManager.Instance.HideDialogue();
            Game.ChangeState(new FieldState());
        }
        #endregion

        #region TalkBed - 침대: 오늘 방값 기간이면 잘지 묻고 (방값 남은 날), 끝났으면 못 잔다는 줄
        void TalkBed()
        {
            // 오늘 날짜
            int day = _clock.Day;
            if (!_inn.HasRoom(day))
            {
                LineOk(BedKey, BedLockedKey);
                return;
            }
            // 잘지 고르는 선택지
            var choices = new[]
            {
                new DialogueChoiceEntry(Table, ChoiceSleepKey, StartSleep),
                new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue),
            };
            UIManager.Instance.ShowDialogue(Table, BedKey, BedLineKey, choices, _inn.DaysLeft(day));
        }
        #endregion

        #region StartSleep - 자기: 대화를 닫고 잠 연출을 틀면(덮이면 날짜를 넘김, 걷히면 조작을 돌려줌) 조작·화면 글자·메모라이즈 칸 줄을 끔. 이미 도는 중이면 무시
        void StartSleep()
        {
            UIManager.Instance.HideDialogue();
            if (!_view.Sleep.Play(OnSleepBlack, OnSleepDone)) return;
            SetControl(false);
            _view.Hud.SetActive(false);
            _view.MemorizeBar.gameObject.SetActive(false);
        }
        #endregion

        #region OnSleepBlack - 잠 연출이 다 덮음: 시계 캡슐로 다음 날 아침, 마나 가득·그날 메모라이즈 기회, 주가 바뀌었으면 새 후보·게시판, 그날로 방값이 끝났는지, 침대 옆에 세우고 잠 깬 글(날짜·주·새 주·방값 끝)과 날짜 표시·목표를 맞춤
        void OnSleepBlack()
        {
            if (_view == null) return;
            // 자기 전에 방값 기간이었는지 (디버그로 침대 없이 자면 아닐 수 있음)
            bool hadRoom = _inn.HasRoom(_clock.Day);
            // 새 날짜
            int day = _clock.Sleep();
            _mana.Refill();
            _memorize.GrantChance(day);
            // 새 주가 와서 후보·게시판을 받았는지
            bool newWeek = RefreshWeek();
            PlacePlayer(_view.BedPoint);
            SetArgs(_view.SleepDay, day);
            SetArgs(_view.SleepWeek, _clock.Week);
            _view.SleepNewWeek.SetActive(newWeek);
            _view.SleepRentEnded.SetActive(hadRoom && !_inn.HasRoom(day));
            RefreshDate();
            _wakeObjectiveChanged = UpdateObjective(false);
        }
        #endregion

        #region OnSleepDone - 잠 연출이 다 걷힘: 화면 글자·메모라이즈 칸 줄·조작을 켜고, 자는 사이 목표가 바뀌었으면 알림
        void OnSleepDone()
        {
            if (_view == null) return;
            _view.Hud.SetActive(true);
            _view.MemorizeBar.gameObject.SetActive(true);
            SetControl(true);
            if (_wakeObjectiveChanged) NotifyObjective();
        }
        #endregion

        #region RefreshWeek - 지금 주에 영입 캡슐이 새 후보를 아직 안 받았으면 받고, 의뢰 캡슐이 게시판을 오늘에 맞춤 (새 주면 새 의뢰. 여러 주가 지나도 한 번). 첫 주가 아니고 새 주가 왔으면 true (새 주 알림)
        bool RefreshWeek()
        {
            // 지금 주
            int week = _clock.Week;
            // 새 후보를 뽑았는지
            bool candidates = _recruit.RefreshWeek(week, DataManager.Instance.Jobs);
            // 새 주 게시판인지 (첫 출발 전이면 첫 의뢰도 계속 붙음)
            bool board = _quest.RefreshBoard(week, _clock.Day, DataManager.Instance.Quests, !_expedition.HasDeparted);
            return week > 1 && (candidates || board);
        }
        #endregion

        #region PartySize - 원정 인원 (플레이어 + 파티 용병)
        int PartySize() => 1 + _recruit.MemberCount;
        #endregion

        #region NeededRations - 받은 의뢰에 필요한 식량 (인원 × 원정 기간 인분. 의뢰가 없으면 0. 첫 출발 검사)
        int NeededRations() => _quest.NeededDays * PartySize();
        #endregion

        #region NextObjective - 캡슐 상태로 지금 목표를 정함: (받은 의뢰를 끝냈거나 기간이 지났으면) 보고 → 방 → (의뢰를 받고 나간 뒤) 그 의뢰의 소탕 → 길드(파티·의뢰) → 정문 → 없음
        ObjectiveSO NextObjective()
        {
            if (_quest.Status(_clock.Day) is QuestReport.Success or QuestReport.Failed) return _view.ReportObjective;
            if (!_inn.HasRoom(_clock.Day)) return _view.FirstObjective;
            if (_quest.HasQuest && _expedition.HasDeparted) return _quest.Current.Objective;
            if (_recruit.MemberCount < RecruitService.MaxMembers || !_quest.HasQuest) return _quest.HasCompletedAny ? null : _view.GuildObjective;
            return _expedition.HasDeparted ? null : _view.DepartObjective;
        }
        #endregion

        #region UpdateObjective - 캡슐 상태로 정한 목표를 임무 일지 캡슐에 넣고, 바뀌었으면 (notify면) 알림. 바뀌었으면 true
        /// <param name="notify">바뀌면 "임무 일지 갱신" 토스트를 띄울지</param>
        bool UpdateObjective(bool notify)
        {
            if (!_journal.Set(NextObjective())) return false;
            if (notify) NotifyObjective();
            return true;
        }
        #endregion

        #region JournalNow - 메뉴 임무 일지 탭에 보일 것: 임무 일지 캡슐의 목표, 의뢰 캡슐의 받은 의뢰·마감날, 오늘 (탭이 열릴 때마다 부름)
        JournalSpec JournalNow() => new(_journal.Current, _quest.Current, _quest.LastDay, _clock.Day);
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
