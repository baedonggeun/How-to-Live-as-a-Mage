using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>전초기지 밖. 바다로 둘러싸인 섬에 마법사·용병·무리(사는 자리에 가까이 가면 생태계가 센 수만큼 나타나고 멀어지면 사라짐. 쓰러뜨린 것은 며칠 시체로 남음), 차원문 넷(후보 자리 중 그 판에 열린 곳, 36m 안에 가면 발견), 1지역 고블린 던전(지하, 보스)을 두고 현장 시전·안개 지도·시계·하늘(때와 날씨)·12시 안내(전투 중엔 숨김)를 켬. 전초기지 정문에서 F로 귀환, 의뢰에 적힌 무리를 다 쓰러뜨리면 의뢰 목표 달성 (기간은 접수원 보고 때 따짐). 하루가 지날 때마다 원정 식량을 인원만큼 먹고 모자라면 굶음. 왼손에 든 코덱스를 C로 펼쳐 연구를 공부하고 메모라이즈 모드로 그린 주문을 단축키 칸에 넣음 (시간은 계속 흐름). 단축키(` 1~9 0)를 누르면 그 칸 주문을 HUD 양피지에 띄워 시전 (펼친 코덱스는 덮음). 죽으면 금화를 떨구고 덮개 밑에서 용병 도망을 빠르게 돌린 뒤 여관 방 침대(방값 기간이 아니면 정문)에서 부활. 땅 지도·무리·거미굴·드라이어드 숲·의뢰·원정·용병·던전·차원문·떨어진 금화·횃불·날씨·임무 일지·코덱스·연구·마나·메모라이즈는 캡슐이 맡고, 여기선 캡슐을 만들어 이음 (토스트·금화·목표·튜토리얼·화면 전환). 손에 든 코덱스·메모라이즈 칸 줄·연구 다 배움·목표 알림·상호작용 안내 글처럼 전초기지와 같은 연결은 부모 PlayStateBase(플레이 공통)에, 현장 시전 연결(시전 소리·조작 잠금·방호막·단축키·코덱스에서 누른 주문)은 하위 상태 CastSubState에, F로 하는 일(정문 귀환·금화 줍기·던전 드나들기·보관함·횃불)은 하위 상태 InteractSubState에, 바깥 세계(무리가 나타나고 사라짐·차원문 발견·던전 클리어·밟은 땅과 떨어짐·나갈 때 기록)는 하위 상태 WorldSubState에 있음</summary>
    public sealed partial class FieldState : PlayStateBase
    {
        /// <summary>이 상태의 씬 이름 (지역이 늘면 의뢰 데이터에서 받음)</summary>
        public const string Scene = "Island";

        /// <summary>지도 탭 입력 액션 경로 (전역 액션, M. 누르면 지도 튜토리얼 배움)</summary>
        const string MapActionPath = "UI/Map";

        /// <summary>지도 튜토리얼 id</summary>
        const string MapTutorialId = "map";

        /// <summary>마법사 최대 체력 (v1: 100 + 생존 4 × 6, 임시)</summary>
        const float PlayerMaxHp = 124f;

        /// <summary>숲 문구 테이블</summary>
        static readonly TableReference Table = "Field";

        /// <summary>이 상태의 씬 이름 (빌드 목록과 같음)</summary>
        public override string SceneName => Scene;

        /// <summary>들어올 때 로딩창에 팁을 띄우고 넘기기 버튼을 기다림 (플레이 씬)</summary>
        public override bool WaitsForContinue => true;

        /// <summary>Esc로 일시정지 메뉴를 열 수 있음 (죽은 뒤 도망 시뮬 중엔 못 엶)</summary>
        public override bool UsesPauseMenu => !_dying;

        /// <summary>씬이 내려갔는지 (뷰가 없으면 true)</summary>
        protected override bool IsSceneGone => _view == null;

        /// <summary>HUD가 지워졌는지 (Play를 끌 때처럼 씬이 내려가는 중이면 true)</summary>
        protected override bool IsHudGone => _view == null || _view.Hud == null;

        /// <summary>상호작용 안내 글 (HUD 안. 씬이 내려가는 중이면 null)</summary>
        protected override LocalizeStringEvent InteractPrompt => _view != null && _view.Hud != null ? _view.Hud.InteractPrompt : null;

        /// <summary>이 씬의 화면 참조</summary>
        FieldView _view;

        /// <summary>현장 규칙</summary>
        FieldService _service;

        /// <summary>땅 지도 캡슐 (자리마다 땅·지역·바닥)</summary>
        LandMapService _land;

        /// <summary>안개 지도</summary>
        FogMapService _fog;

        /// <summary>지도 그림 캡슐 (미니맵과 메뉴 지도가 같이 씀)</summary>
        MapPictureService _picture;

        /// <summary>전초기지 밖 무리 캡슐 (사는 자리에 가까이 가면 나타남)</summary>
        HerdService _herds;

        /// <summary>무리의 건물 캡슐</summary>
        CampService _camps;

        /// <summary>거미굴 캡슐 (거미줄)</summary>
        DenService _dens;

        /// <summary>드라이어드 숲 캡슐 (거미굴 둘레의 나무도)</summary>
        GroveService _groves;

        /// <summary>의뢰 캡슐 (숲 쪽)</summary>
        FieldQuestService _quest;

        /// <summary>용병 파티 캡슐 (숲 쪽)</summary>
        FieldPartyService _party;

        /// <summary>고블린 던전 캡슐</summary>
        DungeonService _dungeon;

        /// <summary>차원문 캡슐</summary>
        PortalService _portals;

        /// <summary>떨어진 금화 캡슐</summary>
        FieldLootHandler _loot;

        /// <summary>횃불 캡슐</summary>
        TorchHandler _torch;

        /// <summary>원정 캡슐 (식량, 하루마다 먹음)</summary>
        ExpeditionService _expedition;

        /// <summary>날씨 캡슐 (하루에 한 번 뽑음)</summary>
        WeatherService _weather;

        /// <summary>밟은 땅 캡슐 (진흙·뜨거운 땅·오르막·깊은 물)</summary>
        GroundService _ground;

        /// <summary>현장 시전 하위 상태 (시전 알림·단축키·코덱스에서 누른 주문)</summary>
        CastSubState _castSubState;

        /// <summary>상호작용(F) 하위 상태 (정문 귀환·금화 줍기·던전 드나들기·보관함·횃불)</summary>
        InteractSubState _interactSubState;

        /// <summary>바깥 세계 하위 상태 (무리가 나타나고 사라짐·차원문 발견·던전 클리어·나갈 때 기록)</summary>
        WorldSubState _worldSubState;

        /// <summary>지도 탭 입력 (Exit에서 구독 해제)</summary>
        InputAction _map;

        /// <summary>죽은 뒤 도망 시뮬 코루틴 (GameManager가 돌림. 없으면 null)</summary>
        Coroutine _death;

        /// <summary>죽어서 마을로 가는 중인지</summary>
        bool _dying;

        /// <summary>들어올 때 목표가 바뀌었는지 (Reveal에서 알림)</summary>
        bool _objectiveChanged;

        /// <summary>마법사가 마지막으로 있던 지역 번호 (바닷가 끝 칸은 바다라 지역이 없음)</summary>
        int _region = 1;

        #region OnSceneReady - 현장 규칙(보관 장소 = 던전 입구 밖, 플레이어 화면 카메라, 주문 쓰는 중인지)·땅 지도·안개 지도(바다 말고 땅만 진행도)·지도 그림과 캡슐(날씨·의뢰·임무 일지·원정·생태계·차원문·무리·무리의 건물·거미굴·드라이어드 숲·용병·던전·떨어진 금화·횃불·밟은 땅·코덱스·연구)과 현장 시전·상호작용·바깥 세계 하위 상태를 만들어 잇고(생태계가 뽑은 후보 → 차원문이 열린 자리와 거기 딸린 자원 군락, 자리마다 사는 수와 단계 → 무리와 그 건물, 거미줄을 친 만큼과 비와 때 → 거미굴의 거미줄, 굴에 살지만 안 놓인 거미 → 묶인 사람이 스스로 못 풂, 의뢰의 남은 대상, 나와 있는 무리와 받은 의뢰의 대상 → 생태계가 지킬 자리, 놓은 적·시체 → 하늘의 밤 윤곽, 용병 → 해를 볼 때 앞면을 비추는 빛, 화면 밝기 → 횃불과 밤 불빛의 빛, 켜진 밤 불빛 → 하늘의 밤 어둠과 윤곽, 야영지에 사는 오크 → 모닥불, 해 → 낮과 밤에 모습이 다른 자원, 용병이 쓰러지며 놓은 횃불 → 그 자리에 떨어짐, 몬스터가 보관한 금화 → 던전, 손에 든 코덱스 판정 → 소리·튜토리얼, 메모라이즈로 누른 주문 → 칸·토스트, 메모라이즈 켬 → 칸 줄, 기회 없음 → 토스트, 연구 다 배움 → 코덱스·토스트, 메뉴 임무 일지·주문 도감·지도에 출처. 손에 든 코덱스·연구·칸 줄은 BindPlay), 차원문을 놓고, 마법사를 입구에, 용병(거미굴에 묶인 채 두고 온 용병은 그 자리에 다시 묶음)·둘레의 무리·던전·떨어진 금화를 놓고, 시전·안개·시계·하늘·HUD·지도(발견한 차원문 포함)를 연결, 목표를 정함 (덮개 밑)
        protected override void OnSceneReady()
        {
            _view = FindView<FieldView>();
            if (_view == null) return;
            // 이번 판 데이터
            RunEntry run = Game.Run;
            _service = new FieldService(_view.PlayerUnit)
            {
                StashPoint = _view.Dungeon.Outside,
                Eye = _view.Player.Head.GetComponent<Camera>(),
                CastingSource = () => _view.Hands.IsReading || _view.Cast.IsBusy,
                WeatherNow = WeatherHere,
                NightNow = () => _view.Clock.Part == DayPart.Night,
            };
            _service.EnemyRegistered += OnEnemyRegistered;
            foreach (HideoutView hideout in _view.Hideouts) _service.RegisterHideout(hideout);
            _weather = new WeatherService(run.Weather);
            _weather.Refresh(run.Clock.Day);
            _land = new LandMapService(_view.LandMap);
            _fog = new FogMapService(_land.Area, run.Fog, _land.IsLand);
            _picture = new MapPictureService(_fog, _land);
            _quest = new FieldQuestService(run.Quest, id => _ecosystem.CountAt(id), id => _herds.PositionOf(id));
            _quest.Cleared += OnQuestCleared;
            _journal = new JournalService(run.Journal);
            _expedition = new ExpeditionService(run.Expedition);
            OpenEcosystem(_quest.IsWanted);
            _portals = new PortalService(run.Portal, _view.Portals, _ecosystem.OpenedSite);
            _herds = new HerdService(run.Herd, _view.SpawnPoints, _view.Herds, _view.EnemyPrefab, _service, _ecosystem.Look, () => run.Clock.Day, () => DayPartCalculator.PartAt(DayPartCalculator.TimeOfDay(run.Clock.PlaySeconds)))
            {
                IsWanted = _quest.IsWanted,
                CanHunt = _ecosystem.CanHunt,
                Region = RegionAt,
                IsClaimed = (id, distance) => _ecosystem.IsLandOf(id, RegionAt(), distance),
            };
            _herds.CorpseSpawned += OnCorpseSpawned;
            _camps = new CampService(_view.Camps, _ecosystem.Look);
            _ecosystem.IsOut = _herds.IsOut;
            _party = new FieldPartyService(run.Party, _view.MercenaryPrefab, _view.CocoonPrefab, _service, _view.Player.transform);
            _party.Lost += OnMercenaryLost;
            _dungeon = new DungeonService(run.Dungeon, _view.Dungeon, _service);
            _loot = new FieldLootHandler(run.Loot, _service, _view.GoldPilePrefab);
            _torch = new TorchHandler(run.Torch, _view.TorchPrefab);
            _party.TorchDropped += _torch.Drop;
            _party.TorchRelit += _torch.Relight;
            _service.LitTorches = () => _torch.Lit;
            _service.TorchesBlownOut += _torch.BlowOut;
            _service.LootStored += _dungeon.AddStash;
            _portals.Place();
            _portals.Spread(run.Clock.Day);
            foreach (PortalView portal in _view.Portals) _service.RegisterSpread(portal != null ? portal.Spread : null);
            _service.ShadeSource = new TreeShadeService(Terrain.activeTerrains).Covers;
            _dens = new DenService(_view.Dens, _service, _ecosystem.Look, () => _weather.Now == Weather.Rain, () => _view.Clock.Part);
            _service.IsLivedIn = den => den.Point != null && _ecosystem.CountAt(den.Point.Id) > 0;
            _groves = new GroveService(_view.Groves, _service);
            _view.Player.PlaceAt(_view.Entry);
            _health = new HealthService(run.Health);
            _view.PlayerUnit.Init(PlayerMaxHp);
            _view.PlayerUnit.SetHpRatio(_health.Player);
            _party.Spawn(_view.Entry);
            foreach (MercenaryController mercenary in _party.Mercenaries) mercenary.Unit.SetHpRatio(_health.Of(mercenary.Entry));
            _party.RestoreTied();
            _camps.Open(_view.Entry.position);
            _herds.LayCorpses(_ecosystem.FindUnseen());
            _herds.Open(_view.Entry.position);
            _dungeon.Spawn();
            _loot.Spawn();
            _ground = new GroundService(_view.PlayerUnit, _land.GroundAt, _land.IsMountain);
            foreach (MercenaryController mercenary in _party.Mercenaries) _ground.Add(mercenary.Unit);
            _view.Player.MoveScaleSource = () => _view.PlayerUnit.MoveScale;
            _view.Player.ShoreSource = _ground.IsShore;
            _codex = new CodexService(run.Codex, DataManager.Instance.Spells, DataManager.Instance.Runes);
            _mana = new ManaService(run.Mana);
            _view.Cast.Init(_service, _view.PlayerUnit, _mana);
            _research = new ResearchService(run.Research, DataManager.Instance.Runes, DataManager.Instance.Codices, () => _view.Clock.Day);
            _memorize = new MemorizeService(run.Memorize, () => _view.Clock.Day);
            _view.Draw.SetDecoration(MagicCircleLayoutCalculator.Decoration(DataManager.Instance.Runes));
            BindPlay(_view.Hands, _view.MemorizeBar, _view.Detector, _view.Draw, true);
            _castSubState = new CastSubState(_view.Cast, _view.Hands, _view.MemorizeBar, _view.Detector, _view.PlayerUnit, _view.Player, _memorize, () => _dying);
            _interactSubState = new InteractSubState(_view.Detector, _view.Player, _view.PlayerUnit, _view.Dungeon, _party, _dungeon, _loot, _torch, () => _dying);
            _interactSubState.Returned += OnReturned;
            _interactSubState.ControlChanged += SetControl;
            _worldSubState = new WorldSubState(_view.Player, _view.PlayerUnit, _view.Clock, _ecosystem, _herds, _camps, _dens, _groves, _quest, _party, _dungeon, _portals, _torch, _ground, _health);
            _view.FogReveal.Init(_fog);
            _view.Clock.Init(run.Clock);
            OpenBirds();
            _view.Sky.ExposureChanged += _torch.SetExposure;
            _view.Sky.ExposureChanged += _view.NightLights.SetExposure;
            _view.Sky.Init(_view.Player.Head, Terrain.activeTerrains, HasMotes, () => _view.Clock.TimeOfDay, () => _weather.Now, IsUnderground);
            _view.Sky.SetTorches(_torch.Lit);
            _view.NightLights.Init(() => SkyCalculator.IsSunUp(_view.Clock.TimeOfDay), id => _ecosystem.CountAt(id) > 0);
            _view.Sky.SetNightLights(_view.NightLights.Lit, () => _view.NightLights.Power);
            _view.Resources.Init(_ecosystem.OpenedSite, () => SkyCalculator.IsSunUp(_view.Clock.TimeOfDay));
            if (_view.Grass != null) _view.Grass.Init(Terrain.activeTerrains, IsUnderground);
            foreach (MercenaryController mercenary in _party.Mercenaries) _view.Sky.AddFill(mercenary);
            _view.HudBinder.Bind(_view.PlayerUnit, _view.Player, _view.Cast, _party.Mercenaries, _service, _fog, RegionAt, () => _view.Clock.Day);
            _view.Hud.Minimap.Bind(_fog, _picture, _view.Player.transform, ObjectivePosition, _view.Entry.position, _portals.CopyFound);
            UIManager.Instance.SetMapSource(_fog, _picture, _view.Player.transform, ObjectivePosition, _view.Entry.position, _portals.CopyFound);
            UIManager.Instance.SetJournalSource(JournalNow);
            UIManager.Instance.SetCodexSource(_codex, run.PlayerName, DataManager.Instance.Runes);
            _view.Hud.InteractPrompt.gameObject.SetActive(false);
            _quest.SettleIfEmpty();
            _objectiveChanged = UpdateObjective(false);
        }
        #endregion

        #region Reveal - 커서 잠금, 지점·죽음·전투 상황 구독, 시계 하루 → 식량, M·단축키·N 구독, 바깥 세계(하루가 지남·무리에서 하나가 쓰러짐·차원문 발견·던전 클리어) 구독과 차원문 발견 확인 시작, 조작 켬, 안 배운 12시 안내(지도·코덱스) 알림, 들어올 때 목표가 바뀌었으면 알림 (로딩창을 넘길 때 누른 키는 구독 전이라 안 들어감)
        public override void Reveal()
        {
            if (_view == null) return;
            Cursor.lockState = CursorLockMode.Locked;
            _view.Detector.TargetChanged += OnTargetChanged;
            _interactSubState.Listen();
            _view.PlayerUnit.Died += OnPlayerDied;
            _view.PlayerUnit.Pushed += _view.Player.Push;
            _service.CombatChanged += OnCombatChanged;
            _view.Clock.DayPassed += OnDayPassed;
            _map = InputSystem.actions.FindAction(MapActionPath);
            if (_map != null) _map.performed += OnMapPressed;
            else Debug.LogError($"[Field] {MapActionPath} 액션 없음. 지도 튜토리얼을 못 배움");
            _castSubState.ListenKey();
            ListenMemorizeModeKey();
            _worldSubState.Listen();
            _birdSubState.Listen();
            SetControl(true);
            TutorialManager.Instance.Notify(MapTutorialId);
            TutorialManager.Instance.Notify(CodexTutorialId);
            if (_objectiveChanged) NotifyObjective();
        }
        #endregion

        #region OnReturned - 정문에서 귀환함 (상호작용 하위 상태 알림): 나갈 때 기록을 남기고 (바깥 세계 하위 상태) 전초기지로 (정문 밖에서 시작)
        void OnReturned()
        {
            _worldSubState.MarkLeaving();
            Game.ChangeState(new HubState(HubArrival.FromField));
        }
        #endregion

        #region Exit - 도망 시뮬을 멈추고 게임 속도를 되돌림, 몬스터가 들고 가던 금화를 그 자리에 남김, 구독·캡슐 연결 해제, 조작 끔, HUD·메모라이즈 칸 줄·지도·임무 일지·주문 도감 출처를 놓음 (손 알림·메모라이즈 키·칸 줄·연구 알림은 조작을 끈 뒤 UnbindPlay), 안내 숨김 풀고 정리, 자막 숨김, 커서 풂
        public override void Exit()
        {
            if (_death != null)
            {
                Game.StopCoroutine(_death);
                _death = null;
            }
            Game.SetGameSpeed(1f);
            _loot?.Leave();
            if (_view != null)
            {
                _view.Detector.TargetChanged -= OnTargetChanged;
                _view.PlayerUnit.Died -= OnPlayerDied;
                _view.PlayerUnit.Pushed -= _view.Player.Push;
                _view.Clock.DayPassed -= OnDayPassed;
                SetControl(false);
                _view.HudBinder.Unbind();
                _view.Hud.Minimap.Unbind();
            }
            if (_service != null)
            {
                _service.CombatChanged -= OnCombatChanged;
                _service.EnemyRegistered -= OnEnemyRegistered;
            }
            Unwire();
            UnbindPlay();
            if (_map != null) _map.performed -= OnMapPressed;
            UIManager.Instance.ClearMapSource();
            _picture?.Dispose();
            UIManager.Instance.ClearJournalSource();
            UIManager.Instance.ClearCodexSource();
            TutorialManager.Instance.SetSuppressed(false);
            TutorialManager.Instance.Clear();
            UIManager.Instance.HideSubtitle();
            Cursor.lockState = CursorLockMode.None;
        }
        #endregion

        #region Unwire - OnSceneReady에서 이은 캡슐 연결을 끊음 (안 만든 캡슐은 건너뜀. 시전 알림·단축키는 현장 시전 하위 상태가, 지점 알림은 상호작용 하위 상태가, 하루가 지남·무리에서 하나가 쓰러짐·차원문 발견·던전 클리어 알림과 무리·차원문 발견 확인은 바깥 세계 하위 상태가 스스로 끊음. BindPlay로 이은 손에 든 코덱스·연구는 UnbindPlay)
        void Unwire()
        {
            if (_quest != null) _quest.Cleared -= OnQuestCleared;
            if (_herds != null) _herds.CorpseSpawned -= OnCorpseSpawned;
            if (_party != null)
            {
                _party.Lost -= OnMercenaryLost;
                if (_torch != null)
                {
                    _party.TorchDropped -= _torch.Drop;
                    _party.TorchRelit -= _torch.Relight;
                }
            }
            if (_service != null && _torch != null) _service.TorchesBlownOut -= _torch.BlowOut;
            if (_view != null && _torch != null) _view.Sky.ExposureChanged -= _torch.SetExposure;
            if (_view != null) _view.Sky.ExposureChanged -= _view.NightLights.SetExposure;
            if (_dungeon != null && _service != null) _service.LootStored -= _dungeon.AddStash;
            _castSubState?.Unbind();
            _worldSubState?.Unbind();
            CloseBirds();
            if (_interactSubState == null) return;
            _interactSubState.Unbind();
            _interactSubState.Returned -= OnReturned;
            _interactSubState.ControlChanged -= SetControl;
        }
        #endregion

        #region HandleCancel - 죽어서 마을로 가는 중엔 Esc를 먹고, 양피지에 시전을 그리거나 조준하는 중이면 안 먹음 (일시정지 메뉴, 그림·조준은 남음), 코덱스를 펼쳤으면 손이 처리 (따라 그리는 중엔 그리기 취소, 아니면 덮음. 일시정지 메뉴 안 엶)
        public override bool HandleCancel() => _dying || (_view != null && !_view.Cast.IsBusy && _view.Hands.HandleCancel());
        #endregion

        #region SetControl - 손(코덱스 키)·조작·지점 찾기·현장 시전 켜고 끄기 (손을 먼저 꺼야 펼친 코덱스를 덮으며 켠 지점 찾기가 다시 꺼짐. 씬이 내려갔으면 무시)
        /// <param name="on">켤지</param>
        void SetControl(bool on)
        {
            if (_view == null) return;
            _view.Hands.enabled = on;
            _view.Player.enabled = on;
            _view.Detector.enabled = on;
            _view.Cast.enabled = on;
        }
        #endregion

        #region RegionAt - 마법사가 있는 지역 번호 (1~3. 바다면 마지막으로 있던 지역)
        int RegionAt()
        {
            // 지금 자리의 지역
            int region = _land.RegionAt(_view.Player.transform.position);
            if (region > 0) _region = region;
            return _region;
        }
        #endregion

        #region OnMapPressed - M을 누르면 지도 배움
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnMapPressed(InputAction.CallbackContext context) => TutorialManager.Instance.MarkLearned(MapTutorialId);
        #endregion
    }
}
