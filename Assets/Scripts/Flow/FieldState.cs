using System.Collections;
using System.Collections.Generic;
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

        /// <summary>전투 설명창 튜토리얼 id (첫 전투에 한 번)</summary>
        const string CombatTutorialId = "combat";

        /// <summary>지도 튜토리얼 id</summary>
        const string MapTutorialId = "map";

        /// <summary>상호작용 튜토리얼 id (12시 안내 없음, 처음 F를 쓰면 배움)</summary>
        const string InteractTutorialId = "interact";

        /// <summary>코덱스 튜토리얼 id (12시 안내, 손에 든 코덱스를 펼치면 배움)</summary>
        const string CodexTutorialId = "codex";

        /// <summary>주문 그리기 튜토리얼 id (화면 양피지에서 주문을 완성하면 배움: 코덱스 따라 그리기·시전. 취소는 뺌)</summary>
        const string DrawTutorialId = "draw";

        /// <summary>정문 지점 id (귀환. 숲 가운데 닫힌 정문)</summary>
        const string ExitId = "forest_exit";

        /// <summary>떨어진 금화 지점 id (줍기)</summary>
        const string GoldId = "gold";

        /// <summary>던전 입구 지점 id (들어가기)</summary>
        const string DungeonEnterId = "dungeon_enter";

        /// <summary>던전 안 나가는 문 지점 id</summary>
        const string DungeonExitId = "dungeon_exit";

        /// <summary>던전 보관함 지점 id</summary>
        const string StashId = "stash";

        /// <summary>마법사 최대 체력 (v1: 100 + 생존 4 × 6, 임시)</summary>
        const float PlayerMaxHp = 124f;

        /// <summary>죽은 뒤 도망 시뮬 게임 속도 (임시)</summary>
        const float DeathGameSpeed = 6f;

        /// <summary>죽은 뒤 도망 시뮬 최대 게임 시간 (초, 임시)</summary>
        const float DeathMaxSeconds = 40f;

        /// <summary>차원문 발견을 확인하는 간격 (초, 게임 시간이라 일시정지·로딩창엔 멈춤)</summary>
        const float PortalCheckSeconds = 0.5f;

        /// <summary>소탕 목표 달성 토스트 키 ({0} 의뢰 이름)</summary>
        const string QuestClearedKey = "field.quest_cleared";

        /// <summary>금화를 주웠을 때 토스트 키 ({0} 금화)</summary>
        const string GoldPickedKey = "field.gold_picked";

        /// <summary>동료를 잃었을 때 토스트 키 ({0} 이름)</summary>
        const string MercenaryLostKey = "field.mercenary_lost";

        /// <summary>보관함에서 금화를 챙겼을 때 토스트 키 ({0} 금화)</summary>
        const string StashTakenKey = "field.stash_taken";

        /// <summary>보관함이 비었을 때 토스트 키</summary>
        const string StashEmptyKey = "field.stash_empty";

        /// <summary>차원문을 발견했을 때 토스트 키 ({0} 지역 번호)</summary>
        const string PortalFoundKey = "field.portal_found";

        /// <summary>하루가 지나 식량을 먹었을 때 토스트 키 ({0} 날짜, {1} 먹은 인분, {2} 남은 인분)</summary>
        const string MealKey = "field.meal";

        /// <summary>식량이 모자라 굶었을 때 토스트 키 ({0} 날짜, {1} 먹은 인분, {2} 인원)</summary>
        const string StarveKey = "field.starve";

        /// <summary>던전 보스를 쓰러뜨렸을 때 토스트 키</summary>
        const string DungeonClearedKey = "field.dungeon_cleared";

        /// <summary>목표가 바뀌었을 때 토스트 키 ({0} 목표 이름, Menu 테이블)</summary>
        const string ObjectiveUpdatedKey = "menu.journal.updated";

        /// <summary>룬·주문을 다 익혀 내 코덱스에 옮겨 적었을 때 토스트 키 ({0} 룬 주문·마법 이름, Codex 테이블)</summary>
        const string ResearchLearnedKey = "codex.toast.learned";

        /// <summary>숲 문구 테이블</summary>
        static readonly TableReference Table = "Field";

        /// <summary>메뉴 창 문구 테이블</summary>
        static readonly TableReference MenuTable = "Menu";

        /// <summary>코덱스 문구 테이블 (연구 토스트)</summary>
        static readonly TableReference CodexTable = "Codex";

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

        #region OnInteracted - 처음 쓰면 상호작용 배움. 정문이면 귀환, 떨어진 금화면 줍기, 던전 입구·나가는 문이면 드나들기, 보관함이면 챙기기. 모르는 id는 경고
        /// <param name="target">상호작용 키를 누를 때 바라본 지점</param>
        void OnInteracted(InteractPointView target)
        {
            TutorialManager.Instance.MarkLearned(InteractTutorialId);
            switch (target.Id)
            {
                case ExitId: Return(); break;
                case GoldId: PickGold(); break;
                case DungeonEnterId: MoveParty(_view.Dungeon.StartPoint); break;
                case DungeonExitId: MoveParty(_view.Dungeon.Outside); break;
                case StashId: TakeStash(); break;
                default: Debug.LogWarning($"[Field] 모르는 지점 id: {target.Id} ({target.name})"); break;
            }
        }
        #endregion

        #region Return - 정문에서 귀환해 전초기지로 (정문 밖에서 시작)
        void Return()
        {
            if (_dying) return;
            MarkLeaving();
            Game.ChangeState(new HubState(HubArrival.FromField));
        }
        #endregion

        #region PickGold - 떨어진 금화를 다 주워 금화에 더함 (지점은 금화 캡슐이 지움)
        void PickGold()
        {
            // 주운 금화
            int gold = _loot.Pick();
            if (gold <= 0) return;
            Game.Run.Gold += gold;
            UIManager.Instance.ShowToast(Table, GoldPickedKey, gold);
        }
        #endregion

        #region OnQuestCleared - 소탕 대상을 다 쓰러뜨림 (의뢰 캡슐이 끝냄 표시): 목표를 '정문으로 돌아가기'로, 토스트
        /// <param name="quest">끝낸 의뢰</param>
        void OnQuestCleared(QuestSO quest)
        {
            UpdateObjective(false);
            UIManager.Instance.ShowToast(Table, QuestClearedKey, quest.Title.GetLocalizedString());
        }
        #endregion

        #region UpdateObjective - 받은 의뢰가 없으면 없음, 목표를 안 끝냈으면 그 의뢰의 소탕 목표, 끝냈으면 돌아가기. 임무 일지 캡슐에 넣고, 바뀌었으면 (notify면) 알림. 바뀌었으면 true
        /// <param name="notify">바뀌면 "임무 일지 갱신" 토스트를 띄울지</param>
        bool UpdateObjective(bool notify)
        {
            // 정한 목표
            ObjectiveSO next = !_quest.HasQuest ? null : _quest.IsCleared ? _view.ReturnObjective : _quest.Current.Objective;
            if (!_journal.Set(next)) return false;
            if (notify) NotifyObjective();
            return true;
        }
        #endregion

        #region JournalNow - 메뉴 임무 일지 탭에 보일 것: 임무 일지 캡슐의 목표, 의뢰 캡슐의 받은 의뢰·마감날, 오늘 (탭이 열릴 때마다 부름)
        JournalSpec JournalNow() => new(_journal.Current, _quest.Current, _quest.LastDay, Game.Run.Clock.Day);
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

        #region ObjectivePosition - 지도 목표 표시: 소탕 중이면 남은 대상 집의 가운데(의뢰 캡슐), 끝냈으면 숲 입구, 아니면 없음
        Vector3? ObjectivePosition()
        {
            if (!_quest.HasQuest) return null;
            return _quest.IsCleared ? _view.Entry.position : _quest.TargetCenter();
        }
        #endregion

        #region RegionAt - 플레이어가 있는 지역 번호 (전초기지 가운데에서 잰 거리, 1~지역 수)
        int RegionAt() => Regions().RegionOf(_view.Player.transform.position);
        #endregion

        #region Regions - 숲 화면 값(지역 가운데·1지역 반지름·지역 폭·지역 수)으로 만든 숲 지역
        ForestRegionSpec Regions() => new(_view.RegionCenter, _view.RegionInner, _view.RegionWidth, _view.RegionCount);
        #endregion

        #region OnCombatChanged - 전투 상황이면 12시 안내를 숨기고 (이 PC가 처음이면) 게임을 멈추고 설명창. 끝나면 안내를 다시 보임
        /// <param name="inCombat">전투 상황인지</param>
        void OnCombatChanged(bool inCombat)
        {
            TutorialManager.Instance.SetSuppressed(inCombat);
            if (inCombat) TryShowCombatTutorial();
        }
        #endregion

        #region TryShowCombatTutorial - 이 PC가 아직 안 본 전투 설명창이면 게임을 멈추고 띄움 (닫으면 배움). 죽어서 가는 중엔 안 띄움
        void TryShowCombatTutorial()
        {
            if (_dying || TutorialManager.Instance.IsLearned(CombatTutorialId)) return;
            // 전투 설명창 튜토리얼
            TutorialSO tutorial = DataManager.Instance.FindTutorial(CombatTutorialId);
            if (tutorial == null)
            {
                Debug.LogWarning($"[Field] 모르는 튜토리얼 id: {CombatTutorialId}");
                return;
            }
            UIManager.Instance.ShowTutorialWindow(tutorial, () => TutorialManager.Instance.MarkLearned(CombatTutorialId));
        }
        #endregion

        #region OnMapPressed - M을 누르면 지도 배움
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnMapPressed(InputAction.CallbackContext context) => TutorialManager.Instance.MarkLearned(MapTutorialId);
        #endregion

        #region OnMercenaryLost - 용병을 잃음 (파티에서는 용병 캡슐이 뺌): 토스트
        /// <param name="entry">잃은 용병</param>
        void OnMercenaryLost(MercenaryEntry entry) => UIManager.Instance.ShowToast(Table, MercenaryLostKey, entry.Name.GetLocalizedString());
        #endregion

        #region OnPlayerDied - 한 번만: 조작 끔, 금화를 떨굼, 안내 정리, 덮개를 덮고 도망 시뮬 시작
        /// <param name="unit">죽은 몸 (마법사)</param>
        void OnPlayerDied(FieldUnitController unit)
        {
            if (_dying) return;
            _dying = true;
            SetControl(false);
            DropGold(Game.Run);
            TutorialManager.Instance.Clear();
            TransitionManager.Instance.ShowCover();
            _death = Game.StartCoroutine(DeathRoutine());
        }
        #endregion

        #region DropGold - 들고 있던 금화를 죽은 자리에 떨굼 (금화 캡슐이 앞 금화를 지우고 다음 진입 때 놓음. 없으면 떨어진 것 없음)
        /// <param name="run">이번 판 데이터</param>
        void DropGold(RunEntry run)
        {
            _loot.DropOnDeath(_view.Player.transform.position, run.Gold);
            run.Gold = 0;
        }
        #endregion

        #region DeathRoutine - 게임 속도를 올리고 살아 있는 용병을 숲 입구로 도망치게 해 돌림 (용병 캡슐이 무사·죽음을 정함). 다 정해지거나 40초가 지나면 속도를 되돌리고 죽어서 깨어남으로 전초기지로
        IEnumerator DeathRoutine()
        {
            _party.StartFlee(_view.ExitPoint);
            // 지난 게임 시간 (초)
            float elapsed = 0f;
            Game.SetGameSpeed(DeathGameSpeed);
            while (elapsed < DeathMaxSeconds)
            {
                yield return null;
                // 이번 프레임 게임 시간 (초)
                float dt = Time.deltaTime;
                elapsed += dt;
                if (!_party.UpdateFlee(dt)) break;
            }
            Game.SetGameSpeed(1f);
            _death = null;
            MarkLeaving();
            Game.ChangeState(new HubState(HubArrival.FromDeath));
        }
        #endregion

        #region OnResetFinished - 리셋 연출이 끝나 시체가 일어남: 살아난 적을 숲 적 캡슐에 다시 넘기고(의뢰 캡슐이 소탕 대상이면 다시 셈), 남은 대상이 없으면 목표를 끝냄, HUD를 켜고 조작 시작
        /// <param name="revived">살아난 적</param>
        void OnResetFinished(IReadOnlyList<EnemyController> revived)
        {
            if (_view == null) return;
            _forest.Adopt(revived);
            _quest.SettleIfEmpty();
            if (UpdateObjective(false)) _objectiveChanged = true;
            _view.HudCanvas.enabled = true;
            StartControl();
        }
        #endregion

        #region PortalCheckRoutine - 0.5초(게임 시간)마다 마법사 자리로 차원문 발견을 확인 (Exit에서 멈춤, 씬이 내려가면 끝)
        IEnumerator PortalCheckRoutine()
        {
            // 확인 간격
            var wait = new WaitForSeconds(PortalCheckSeconds);
            while (_view != null)
            {
                yield return wait;
                if (_view == null) yield break;
                _portals.Check(_view.Player.transform.position);
            }
        }
        #endregion

        #region OnPortalFound - 차원문을 발견함 (차원문 캡슐이 자리를 남김): 토스트
        /// <param name="region">발견한 차원문 지역 번호</param>
        void OnPortalFound(int region) => UIManager.Instance.ShowToast(Table, PortalFoundKey, region);
        #endregion

        #region OnDungeonCleared - 던전 보스가 쓰러짐: 토스트
        void OnDungeonCleared() => UIManager.Instance.ShowToast(Table, DungeonClearedKey);
        #endregion

        #region OnCastAccepted - 맞는 주문을 받아들임 (현장 시전 알림, 양피지를 완성한 뒤 조준·방호막 전): 그 주문의 성공 사운드를 2D로 냄 (소리를 안 넣었으면 조용히 넘어감), 주문 그리기 배움, 손에 든 코덱스를 덮음 (앞을 보고 조준하게. 조준을 취소한 갈무리도 덮인 채. 씬이 내려갔으면 덮기는 무시)
        /// <param name="cast">받아들여진 주문</param>
        void OnCastAccepted(FieldCastSpec cast)
        {
            // 소리를 낼 곳 (없으면 무음)
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.Play(cast.Sound);
            TutorialManager.Instance.MarkLearned(DrawTutorialId);
            if (_view != null) _view.Hands.Close();
        }
        #endregion

        #region OnCastEnded - 양피지·조준이 끝남 (현장 시전 알림): 메모라이즈 칸 테두리를 끔 (씬이 내려갔으면 무시)
        void OnCastEnded()
        {
            if (_view == null) return;
            _view.MemorizeBar.SetActive(-1);
        }
        #endregion

        #region OnMemorizeKey - 단축키(` 1~9 0): 그 칸에 주문이 있고 현장 시전이 받을 수 있으면 (펼친 코덱스는 덮고) HUD 양피지에 띄워 그리기 시작, 칸 테두리. 빈 칸·양피지·조준·갈무리 중·조작이 꺼졌거나 못 덮으면 무시 (마나 모자람·효과 없음은 현장 시전이 알림)
        /// <param name="context">입력 정보 (누른 키)</param>
        void OnMemorizeKey(InputAction.CallbackContext context)
        {
            if (_view == null || _dying) return;
            // 누른 칸 (바인딩 순서)
            int slot = context.action.GetBindingIndexForControl(context.control);
            if (!_memorize.TryGet(slot, out SpellSO spell, out RuneSO rune)) return;
            if (!_view.Cast.CanBegin(spell, rune) || !_view.Hands.TryClose()) return;
            if (_view.Cast.Begin(spell, rune)) _view.MemorizeBar.SetActive(slot);
        }
        #endregion

        #region OnMemorizeModeKey - 메모라이즈 키(N): 손에 든 코덱스에서 켰으면 끔. 켤 때 오늘 기회가 없으면 '기회 없음' 토스트만, 있으면 펼친 코덱스에서 켜거나 펼치며 켬. 죽어 가는 중·조작이 꺼졌거나 양피지·조준 중이면 무시
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnMemorizeModeKey(InputAction.CallbackContext context)
        {
            if (_view == null || _dying || !_view.Hands.isActiveAndEnabled || _view.Cast.IsBusy) return;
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
            _view.Hands.StartMemorize();
        }
        #endregion

        #region OnCastControlLock - 현장 시전이 조작 잠금을 바꿈 (조준·갈무리): 손에 넣음 (손이 코덱스를 펼쳤는지에 맞춰 플레이어 이동·시점·커서를 맞춤. 씬이 내려갔으면 무시)
        /// <param name="move">이동 잠금</param>
        /// <param name="look">시점 잠금</param>
        void OnCastControlLock(bool move, bool look)
        {
            if (_view == null) return;
            _view.Hands.SetCastLock(move, look);
        }
        #endregion

        #region OnCastInteractLock - 현장 시전 그리기·조준·갈무리 동안 상호작용을 막음: 상호작용 감지기를 끄고 켬 (코덱스를 펼쳐 보는 중이면 꺼 둔 채. 씬이 내려갔으면 무시)
        /// <param name="locked">막을지</param>
        void OnCastInteractLock(bool locked)
        {
            if (_view == null) return;
            _view.Detector.enabled = !locked && !_view.Hands.IsReading;
        }
        #endregion

        #region OnCastShieldChanged - 방호막이 켜지거나 끝남 (현장 시전 알림): 마법사 몸이 받는 피해 배율에 넣음 (끝나면 1. 씬이 내려갔으면 무시)
        /// <param name="damageScale">받는 피해 배율</param>
        void OnCastShieldChanged(float damageScale)
        {
            if (_view == null) return;
            _view.PlayerUnit.DamageScale = damageScale;
        }
        #endregion

        #region OnReadingChanged - 손에 든 코덱스를 펼치거나 덮음 (손 알림): 펼친 동안 조준점을 숨김, 펼치면 코덱스 튜토리얼 배움, 덮으면 메모라이즈 바꾸기 끝 (Play를 끌 때처럼 HUD가 먼저 지워졌으면 무시)
        /// <param name="reading">펼쳤는지</param>
        void OnReadingChanged(bool reading)
        {
            if (_view == null || _view.Hud == null) return;
            _view.Cast.SetReading(reading);
            if (reading) TutorialManager.Instance.MarkLearned(CodexTutorialId);
            else _memorize.EndEditing();
        }
        #endregion

        #region OnPracticeCompleted - 손에 든 코덱스의 연습·따라 그리기 마법진 완성 (코덱스 알림): 그 주문의 성공 사운드 (책상과 같게. 소리를 안 넣었으면 조용히 넘어감), 주문 그리기 배움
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

        #region OnMemorizePicked - 손에 든 코덱스에서 메모라이즈를 켠 채 주문을 누름 (코덱스 알림): 메모라이즈 캡슐에 넣고 (빈 칸 맨 앞) 결과 토스트 (넣음·칸이 다 참·이미 넣음·기회 없음)
        /// <param name="spell">누른 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">누른 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnMemorizePicked(SpellSO spell, RuneSO rune)
        {
            // 넣은 결과
            MemorizeResult result = _memorize.Memorize(spell, rune);
            UIManager.Instance.ShowToast(CodexTable, MemorizeService.ResultKey(result), spell != null ? spell.Name.GetLocalizedString() : CodexService.RuneSpellName(rune));
        }
        #endregion

        #region OnMemorizeModeChanged - 손에 든 코덱스에서 메모라이즈를 켰는지가 바뀜 (코덱스 알림): 메모라이즈 칸 줄에 넣음 (씬이 내려갔으면 무시)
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

        #region OnMagicCast - 손에 든 코덱스에서 주문을 누름 (코덱스 알림): 현장 시전이 받을 수 있으면 코덱스를 덮고 HUD 양피지에 띄워 그리기 시작 (그 뒤는 단축키 시전과 같음). 마나 모자람·효과 없음이면 현장 시전 알림만 (코덱스는 펼친 채). 죽어 가는 중·씬이 내려갔으면 무시
        /// <param name="spell">누른 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">누른 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnMagicCast(SpellSO spell, RuneSO rune)
        {
            if (_view == null || _dying || !_view.Cast.CanBegin(spell, rune)) return;
            _view.Hands.Close();
            _view.Cast.Begin(spell, rune);
        }
        #endregion

        #region OnRuneLearned - 남의 코덱스의 룬을 다 배움 (연구 캡슐 알림): 코덱스 캡슐이 그 룬을 익힘 (내 코덱스에 옮겨 적음. 바로 시전할 수 있음), 토스트
        /// <param name="rune">다 배운 룬</param>
        void OnRuneLearned(RuneSO rune)
        {
            _codex.LearnRune(rune);
            UIManager.Instance.ShowToast(CodexTable, ResearchLearnedKey, CodexService.RuneSpellName(rune));
        }
        #endregion

        #region OnSpellLearned - 남의 코덱스의 다중 룬 마법을 다 배움 (연구 캡슐 알림): 코덱스 캡슐에 등록 (내 코덱스에 옮겨 적음. 바로 시전할 수 있음), 토스트
        /// <param name="spell">다 배운 다중 룬 마법</param>
        void OnSpellLearned(SpellSO spell)
        {
            _codex.RegisterSpell(spell);
            UIManager.Instance.ShowToast(CodexTable, ResearchLearnedKey, spell.Name.GetLocalizedString());
        }
        #endregion

        #region MoveParty - 화면이 덮인 사이 마법사·살아 있는 용병을 그 자리로 옮기고, 다 걷히면 조작을 돌려줌 (던전 드나들기)
        /// <param name="point">옮길 자리</param>
        void MoveParty(Transform point)
        {
            if (_dying || point == null) return;
            if (!UIManager.Instance.FadeThrough(() => PlaceParty(point), () => { if (!_dying) SetControl(true); })) return;
            SetControl(false);
        }
        #endregion

        #region PlaceParty - 마법사를 그 자리에, 살아 있는 용병을 그 뒤 양옆에 순간이동 (용병 캡슐)
        /// <param name="point">옮길 자리</param>
        void PlaceParty(Transform point)
        {
            if (_view == null) return;
            _view.Player.PlaceAt(point);
            _party.WarpTo(point);
        }
        #endregion

        #region TakeStash - 던전 보관 금화가 있으면 다 챙겨 금화에 더함 (없으면 비었다)
        void TakeStash()
        {
            // 챙긴 보관 금화
            int gold = _dungeon.TakeStash();
            if (gold <= 0)
            {
                UIManager.Instance.ShowToast(Table, StashEmptyKey);
                return;
            }
            Game.Run.Gold += gold;
            UIManager.Instance.ShowToast(Table, StashTakenKey, gold);
        }
        #endregion

        #region MarkLeaving - 숲을 나갈 때(입구 귀환·죽음): 리셋 캡슐에 숲 적 자리 대비 쓰러뜨린 수를 넘기고(70% 이상이면 다음에 리셋), 던전 캡슐에 알림(클리어했으면 새 던전·보관 금화는 사라짐), 의뢰 캡슐에 하나도 안 남은 몬스터를 넘김(다음에 리셋될 차례면 없음. 게시판이 그 의뢰를 안 붙임)
        void MarkLeaving()
        {
            _reset.MarkLeaving(_forest.DeadCount, _forest.Total);
            _dungeon.MarkLeaving();
            _quest.SetWiped(_reset.IsPending ? null : _forest.WipedOut());
        }
        #endregion

        #region OnDayPassed - 숲에서 하루가 지남 (시계 알림): 원정 캡슐이 마법사 + 살아 있는 용병만큼 먹음. 다 먹었으면 남은 식량, 모자라면 굶었다 토스트 (굶주림 벌칙은 아직 없음). 죽어서 가는 중엔 안 먹음
        /// <param name="day">새 날짜</param>
        void OnDayPassed(int day)
        {
            if (_dying || _view == null) return;
            // 먹을 인원
            int people = 1 + _party.MemberCount;
            // 먹은 인분
            int eaten = _expedition.Eat(people);
            if (eaten < people) UIManager.Instance.ShowToast(Table, StarveKey, day, eaten, people);
            else UIManager.Instance.ShowToast(Table, MealKey, day, eaten, _expedition.Rations);
        }
        #endregion
    }
}
