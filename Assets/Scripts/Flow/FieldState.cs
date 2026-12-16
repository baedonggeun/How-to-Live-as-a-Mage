using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>숲. 전초기지를 둘러싼 원형 3지역 회색 숲에 마법사·용병·적(쓰러뜨린 적은 쓰러진 자리에 시체), 지역마다 차원문(24m 안에 가면 발견), 1지역 고블린 던전(지하, 보스)을 두고 현장 시전·안개 지도·시계·12시 안내(전투 중엔 숨김)를 켬. 숲이 70% 넘게 빈 채 나갔으면 들어올 때 가장 가까운 차원문의 리셋 연출 뒤 시체가 일어남. 숲 가운데 전초기지 정문에서 F로 귀환, 소탕 대상을 다 쓰러뜨리면 의뢰 목표 달성 (기간은 접수원 보고 때 따짐). 하루가 지날 때마다 원정 식량을 인원만큼 먹고 모자라면 굶음. 왼손에 든 코덱스를 C로 펼쳐 연구를 공부하고 메모라이즈 모드로 그린 주문을 단축키 칸에 넣음 (시간은 계속 흐름). 단축키(` 1~9 0)를 누르면 그 칸 주문을 HUD 양피지에 띄워 시전 (펼친 코덱스는 덮음). 죽으면 금화를 떨구고 덮개 밑에서 용병 도망을 빠르게 돌린 뒤 여관 방 침대(방값 기간이 아니면 정문)에서 부활. 숲 적·의뢰·원정·용병·던전·숲 리셋·차원문·떨어진 금화·임무 일지·코덱스·연구·마나·메모라이즈는 캡슐이 맡고, 여기선 캡슐을 만들어 이음 (토스트·금화·목표·튜토리얼·화면 전환·시전 소리·벌칙·조작 잠금)</summary>
    public sealed partial class FieldState : FlowStateBase
    {
        /// <summary>이 상태의 씬 이름 (지역이 늘면 의뢰 데이터에서 받음)</summary>
        public const string Scene = "Forest";

        /// <summary>지도 탭 입력 액션 경로 (전역 액션, M. 누르면 지도 튜토리얼 배움)</summary>
        const string MapActionPath = "UI/Map";

        /// <summary>단축키 입력 액션 경로 (전역 액션, ` 1~9 0. 칸 번호 = 바인딩 순서)</summary>
        const string MemorizeActionPath = "Player/Memorize";

        /// <summary>메모라이즈 입력 액션 경로 (전역 액션, N)</summary>
        const string MemorizeModeActionPath = "Player/MemorizeMode";

        /// <summary>지도 튜토리얼 id</summary>
        const string MapTutorialId = "map";

        /// <summary>코덱스 튜토리얼 id (12시 안내, 손에 든 코덱스를 펼치면 배움)</summary>
        const string CodexTutorialId = "codex";

        /// <summary>주문 그리기 튜토리얼 id (화면 양피지에서 주문을 완성하면 배움: 코덱스 따라 그리기·시전. 취소는 뺌)</summary>
        const string DrawTutorialId = "draw";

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

        /// <summary>이 씬의 화면 참조</summary>
        FieldView _view;

        /// <summary>현장 규칙</summary>
        FieldService _service;

        /// <summary>안개 지도</summary>
        FogMapService _fog;

        /// <summary>숲 적 캡슐</summary>
        ForestEnemyService _forest;

        /// <summary>의뢰 캡슐 (숲 쪽)</summary>
        FieldQuestService _quest;

        /// <summary>용병 파티 캡슐 (숲 쪽)</summary>
        FieldPartyService _party;

        /// <summary>고블린 던전 캡슐</summary>
        DungeonService _dungeon;

        /// <summary>숲 리셋 캡슐</summary>
        ForestResetService _reset;

        /// <summary>차원문 캡슐</summary>
        PortalService _portals;

        /// <summary>떨어진 금화 캡슐</summary>
        FieldLootHandler _loot;

        /// <summary>코덱스 캡슐 (판정·이름·등록. 현장 시전·손에 든 코덱스·메뉴 주문 도감에 넘김)</summary>
        CodexService _codex;

        /// <summary>연구 캡슐 (가진 남의 코덱스·하루 한 번 공부. 손에 든 코덱스에 넘김)</summary>
        ResearchService _research;

        /// <summary>임무 일지 캡슐 (지금 목표)</summary>
        JournalService _journal;

        /// <summary>원정 캡슐 (식량, 하루마다 먹음)</summary>
        ExpeditionService _expedition;

        /// <summary>마나 캡슐 (현장 시전·메모라이즈 칸 줄에 넘김)</summary>
        ManaService _mana;

        /// <summary>메모라이즈 캡슐 (단축키 칸. 메모라이즈 칸 줄에 넘김)</summary>
        MemorizeService _memorize;

        /// <summary>지도 탭 입력 (Exit에서 구독 해제)</summary>
        InputAction _map;

        /// <summary>단축키 입력 (Exit에서 구독 해제)</summary>
        InputAction _memorizeKey;

        /// <summary>메모라이즈 입력 (N. Exit에서 구독 해제)</summary>
        InputAction _memorizeModeKey;

        /// <summary>죽은 뒤 도망 시뮬 코루틴 (GameManager가 돌림. 없으면 null)</summary>
        Coroutine _death;

        /// <summary>차원문 발견 확인 코루틴 (GameManager가 돌림. 없으면 null)</summary>
        Coroutine _portalCheck;

        /// <summary>죽어서 마을로 가는 중인지</summary>
        bool _dying;

        /// <summary>들어올 때 목표가 바뀌었는지 (Reveal에서 알림)</summary>
        bool _objectiveChanged;

        #region OnSceneReady - 현장 규칙(보관 장소 = 던전 입구 밖)·숲 지역·안개 지도(둥근 숲 안만 진행도)와 캡슐(의뢰·임무 일지·원정·숲 리셋·차원문·숲 적·용병·던전·떨어진 금화·코덱스·연구)을 만들어 잇고(숲 적 → 의뢰 소탕 대상·리셋 시체, 차원문 발견 → 토스트, 몬스터가 보관한 금화 → 던전, 시전 성공·실패 → 소리·벌칙, 시전 조작 잠금·방호막 → 플레이어·몸·감지기, 손에 든 코덱스 판정 → 소리·튜토리얼, 손에 든 코덱스에서 누른 주문 → 덮고 현장 시전, 메모라이즈로 누른 주문 → 칸·토스트, 메모라이즈 켬 → 칸 줄, 기회 없음 → 토스트, 시전 끝 → 칸 테두리, 연구 다 배움 → 코덱스·토스트, 메뉴 임무 일지·주문 도감·지도에 출처), 차원문을 놓고, 마법사를 입구에, 용병·숲 적·던전·떨어진 금화를 놓고, 시전·안개·시계·HUD·지도(발견한 차원문 포함)를 연결, 목표를 정함 (덮개 밑)
        protected override void OnSceneReady()
        {
            _view = FindView<FieldView>();
            if (_view == null) return;
            // 이번 판 데이터
            RunEntry run = Game.Run;
            // 숲 지역 (전초기지 둘레 원형)
            ForestRegionSpec regions = Regions();
            _service = new FieldService(_view.PlayerUnit) { StashPoint = _view.Dungeon.Outside };
            _fog = new FogMapService(_view.MapArea, run.Fog, regions.OuterRadius);
            _quest = new FieldQuestService(run.Quest);
            _quest.Cleared += OnQuestCleared;
            _journal = new JournalService(run.Journal);
            _expedition = new ExpeditionService(run.Expedition);
            _reset = new ForestResetService(run.ForestReset, _view.ResetSequence, _service, regions, _view.Entry.position);
            _reset.Finished += OnResetFinished;
            _portals = new PortalService(run.Portal, _view.Portals, regions, _view.Entry.position);
            _portals.Found += OnPortalFound;
            _forest = new ForestEnemyService(run.Forest, _view.SpawnPoints, _view.EnemyPrefab, _service);
            _forest.EnemySpawned += _quest.Track;
            _forest.EnemyDied += _quest.Untrack;
            _forest.CorpseSpawned += _reset.AddCorpse;
            _party = new FieldPartyService(run.Party, _view.MercenaryPrefab, _service, _view.Player.transform);
            _party.Lost += OnMercenaryLost;
            _dungeon = new DungeonService(run.Dungeon, _view.Dungeon, _service);
            _dungeon.Cleared += OnDungeonCleared;
            _loot = new FieldLootHandler(run.Loot, _service, _view.GoldPilePrefab);
            _service.LootStored += _dungeon.AddStash;
            _portals.Place();
            _view.Player.PlaceAt(_view.Entry);
            _view.PlayerUnit.Init(PlayerMaxHp);
            _party.Spawn(_view.Entry);
            _forest.Spawn();
            _dungeon.Spawn();
            _loot.Spawn();
            _codex = new CodexService(run.Codex, DataManager.Instance.Spells, DataManager.Instance.Runes);
            _mana = new ManaService(run.Mana);
            _view.Cast.Init(_service, _view.PlayerUnit, _mana);
            _view.Cast.CastAccepted += OnCastAccepted;
            _view.Cast.CastEnded += OnCastEnded;
            _view.Cast.ControlLockChanged += OnCastControlLock;
            _view.Cast.InteractLockChanged += OnCastInteractLock;
            _view.Cast.ShieldChanged += OnCastShieldChanged;
            _research = new ResearchService(run.Research, DataManager.Instance.Runes, DataManager.Instance.Codices, () => _view.Clock.Day);
            _research.RuneLearned += OnRuneLearned;
            _research.SpellLearned += OnSpellLearned;
            _memorize = new MemorizeService(run.Memorize, () => _view.Clock.Day);
            _view.Draw.SetDecoration(MagicCircleLayoutCalculator.Decoration(DataManager.Instance.Runes));
            _view.Hands.Init(_codex, _research, _view.Draw, run.PlayerName, DataManager.Instance.Runes, true, () => _memorize.CanEdit);
            _view.Hands.PracticeCompleted += OnPracticeCompleted;
            _view.Hands.MagicCast += OnMagicCast;
            _view.Hands.MemorizePicked += OnMemorizePicked;
            _view.Hands.MemorizeModeChanged += OnMemorizeModeChanged;
            _view.Hands.MemorizeNoChance += OnMemorizeNoChance;
            _view.Hands.ReadingChanged += OnReadingChanged;
            _view.MemorizeBar.Bind(_memorize, _mana);
            _view.FogReveal.Init(_fog);
            _view.Clock.Init(run.Clock);
            _view.HudBinder.Bind(_view.PlayerUnit, _view.Player, _view.Cast, _party.Mercenaries, _service, _fog, RegionAt, () => _view.Clock.Day);
            _view.Hud.Minimap.Bind(_fog, _view.Player.transform, ObjectivePosition, _view.Entry.position, _portals.CopyFound);
            UIManager.Instance.SetMapSource(_fog, _view.Player.transform, ObjectivePosition, _view.Entry.position, _portals.CopyFound);
            UIManager.Instance.SetJournalSource(JournalNow);
            UIManager.Instance.SetCodexSource(_codex, run.PlayerName, DataManager.Instance.Runes);
            _view.Hud.InteractPrompt.gameObject.SetActive(false);
            if (!_reset.IsResetting) _quest.SettleIfEmpty();
            _objectiveChanged = UpdateObjective(false);
        }
        #endregion

        #region Reveal - 커서 잠금, 지점·죽음·전투 상황 구독, 시계 하루 → 식량, M·단축키·N 구독, 차원문 발견 확인 시작. 리셋이면 조작·HUD를 끄고 마법사에서 가장 가까운 차원문으로 연출 → 끝나면 OnResetFinished, 아니면 바로 조작 시작 (로딩창을 넘길 때 누른 키는 구독 전이라 안 들어감)
        public override void Reveal()
        {
            if (_view == null) return;
            Cursor.lockState = CursorLockMode.Locked;
            _view.Detector.TargetChanged += OnTargetChanged;
            _view.Detector.Interacted += OnInteracted;
            _view.PlayerUnit.Died += OnPlayerDied;
            _service.CombatChanged += OnCombatChanged;
            _view.Clock.DayPassed += OnDayPassed;
            _map = InputSystem.actions.FindAction(MapActionPath);
            if (_map != null) _map.performed += OnMapPressed;
            else Debug.LogError($"[Field] {MapActionPath} 액션 없음. 지도 튜토리얼을 못 배움");
            _memorizeKey = InputSystem.actions.FindAction(MemorizeActionPath);
            if (_memorizeKey != null) _memorizeKey.performed += OnMemorizeKey;
            else Debug.LogError($"[Field] {MemorizeActionPath} 액션 없음. 단축키 시전을 못 함");
            _memorizeModeKey = InputSystem.actions.FindAction(MemorizeModeActionPath);
            if (_memorizeModeKey != null) _memorizeModeKey.performed += OnMemorizeModeKey;
            else Debug.LogError($"[Field] {MemorizeModeActionPath} 액션 없음. N으로 메모라이즈를 못 켬");
            _portalCheck = Game.StartCoroutine(PortalCheckRoutine());
            if (_reset.IsResetting)
            {
                SetControl(false);
                _view.HudCanvas.enabled = false;
                _reset.Play(_portals.Nearest(_view.Player.transform.position), _view.Player.transform);
                return;
            }
            StartControl();
        }
        #endregion

        #region StartControl - 조작 켬, 안 배운 12시 안내(지도·코덱스) 알림, 들어올 때 목표가 바뀌었으면 알림
        void StartControl()
        {
            SetControl(true);
            TutorialManager.Instance.Notify(MapTutorialId);
            TutorialManager.Instance.Notify(CodexTutorialId);
            if (_objectiveChanged) NotifyObjective();
        }
        #endregion

        #region Exit - 도망 시뮬·차원문 확인을 멈추고 게임 속도를 되돌림, 구독·캡슐 연결 해제, 조작 끔, HUD·메모라이즈 칸 줄·지도·임무 일지·주문 도감 출처를 놓음, 안내 숨김 풀고 정리, 자막 숨김, 커서 풂
        public override void Exit()
        {
            if (_death != null)
            {
                Game.StopCoroutine(_death);
                _death = null;
            }
            if (_portalCheck != null)
            {
                Game.StopCoroutine(_portalCheck);
                _portalCheck = null;
            }
            Game.SetGameSpeed(1f);
            if (_view != null)
            {
                _view.Detector.TargetChanged -= OnTargetChanged;
                _view.Detector.Interacted -= OnInteracted;
                _view.PlayerUnit.Died -= OnPlayerDied;
                _view.Clock.DayPassed -= OnDayPassed;
                _view.HudCanvas.enabled = true;
                SetControl(false);
                _view.HudBinder.Unbind();
                _view.Hud.Minimap.Unbind();
                _view.MemorizeBar.Unbind();
            }
            if (_service != null) _service.CombatChanged -= OnCombatChanged;
            Unwire();
            if (_map != null) _map.performed -= OnMapPressed;
            if (_memorizeKey != null) _memorizeKey.performed -= OnMemorizeKey;
            if (_memorizeModeKey != null) _memorizeModeKey.performed -= OnMemorizeModeKey;
            UIManager.Instance.ClearMapSource();
            UIManager.Instance.ClearJournalSource();
            UIManager.Instance.ClearCodexSource();
            TutorialManager.Instance.SetSuppressed(false);
            TutorialManager.Instance.Clear();
            UIManager.Instance.HideSubtitle();
            Cursor.lockState = CursorLockMode.None;
        }
        #endregion

        #region Unwire - OnSceneReady에서 이은 캡슐 연결을 끊음 (안 만든 캡슐은 건너뜀)
        void Unwire()
        {
            if (_quest != null) _quest.Cleared -= OnQuestCleared;
            if (_reset != null) _reset.Finished -= OnResetFinished;
            if (_portals != null) _portals.Found -= OnPortalFound;
            if (_forest != null)
            {
                if (_quest != null)
                {
                    _forest.EnemySpawned -= _quest.Track;
                    _forest.EnemyDied -= _quest.Untrack;
                }
                if (_reset != null) _forest.CorpseSpawned -= _reset.AddCorpse;
            }
            if (_party != null) _party.Lost -= OnMercenaryLost;
            if (_dungeon != null)
            {
                _dungeon.Cleared -= OnDungeonCleared;
                if (_service != null) _service.LootStored -= _dungeon.AddStash;
            }
            if (_view != null)
            {
                _view.Cast.CastAccepted -= OnCastAccepted;
                _view.Cast.CastEnded -= OnCastEnded;
                _view.Cast.ControlLockChanged -= OnCastControlLock;
                _view.Cast.InteractLockChanged -= OnCastInteractLock;
                _view.Cast.ShieldChanged -= OnCastShieldChanged;
                _view.Hands.PracticeCompleted -= OnPracticeCompleted;
                _view.Hands.MagicCast -= OnMagicCast;
                _view.Hands.MemorizePicked -= OnMemorizePicked;
                _view.Hands.MemorizeModeChanged -= OnMemorizeModeChanged;
                _view.Hands.MemorizeNoChance -= OnMemorizeNoChance;
                _view.Hands.ReadingChanged -= OnReadingChanged;
            }
            if (_research != null)
            {
                _research.RuneLearned -= OnRuneLearned;
                _research.SpellLearned -= OnSpellLearned;
            }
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

        #region OnTargetChanged - 바라보는 지점이 있으면 "[키] 이름", 없으면 숨김 (Play를 끌 때처럼 안내 글이 먼저 지워졌으면 무시)
        /// <param name="target">바라보는 지점 (없으면 null)</param>
        void OnTargetChanged(InteractPointView target)
        {
            // 안내 글 (씬이 내려가는 중이면 없음)
            var prompt = _view != null && _view.Hud != null ? _view.Hud.InteractPrompt : null;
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

        #region RegionAt - 플레이어가 있는 지역 번호 (전초기지 가운데에서 잰 거리, 1~지역 수)
        int RegionAt() => Regions().RegionOf(_view.Player.transform.position);
        #endregion

        #region Regions - 숲 화면 값(지역 가운데·1지역 반지름·지역 폭·지역 수)으로 만든 숲 지역
        ForestRegionSpec Regions() => new(_view.RegionCenter, _view.RegionInner, _view.RegionWidth, _view.RegionCount);
        #endregion

        #region OnMapPressed - M을 누르면 지도 배움
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnMapPressed(InputAction.CallbackContext context) => TutorialManager.Instance.MarkLearned(MapTutorialId);
        #endregion
    }
}
