#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>숲 상태 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 디버그 패널(DebugWindow)에 붙일 곳(이 상태·현장 규칙·시계·캡슐)을 넘기고, 캡슐 여럿에 걸치는 조작(금화·무적·식량·소탕 끝냄·죽기·나갔다 다시 들어오기·파티 옮기기(차원문·거미굴·드라이어드 숲·밤 불빛·자원 근처, 시험용 평지 포함)·의뢰 마감날·의뢰 대상 쓰러뜨리기·새 섬·코덱스 주문으로 단축키 칸 채우기)을 캡슐 진입점과 실제 경로(OnPlayerDied·MarkLeaving·MoveParty·피해)로 만듦</summary>
    public sealed partial class FieldState
    {
        /// <summary>보스방 앞에서 보스까지 거리 (m)</summary>
        const float DebugBossFrontGap = 12f;

        /// <summary>'의뢰 무리 1마리만 남기기'에서 남길 소탕 대상 수</summary>
        const int DebugKeepTargets = 1;

        /// <summary>'모두 체력 절반으로'에서 남길 체력 (전체 체력 대비)</summary>
        const float DebugHurtRatio = 0.5f;

        /// <summary>차원문이나 무리를 보러 갈 때 띄워 세울 거리 (m, 발견 36m 밖)</summary>
        const float DebugLookGap = 50f;

        /// <summary>띄워 세울 쪽을 찾아볼 수</summary>
        const int DebugLookTurns = 8;

        /// <summary>띄워 세울 데 둘레에서 걸을 수 있는 곳을 찾는 거리 (m)</summary>
        const float DebugLookSample = 20f;

        /// <summary>자원을 보러 갈 때 군락에서 가장 가까운 것과 띄워 세울 거리와, 그 둘레에서 걸을 수 있는 곳을 찾는 거리 (m)</summary>
        const float DebugResourceGap = 7f, DebugResourceSample = 4f;

        /// <summary>자원을 보러 가서 설 데: 걸을 수 있는 땅의 가장자리에서 이만큼은 안쪽이고, 자원과 높이 차가 이보다 작은 데 (m)</summary>
        const float DebugResourceEdge = 0.5f, DebugResourceRise = 3.5f;

        /// <summary>임시 옮길 자리 (보스방 앞·방A 위. 숲 씬에 두어 씬과 같이 지워짐)</summary>
        Transform _debugPoint;

        /// <summary>시험용 평지 (처음 물을 때 만듦. 평지는 [시험용 평지로]를 눌러야 꺼냄)</summary>
        TestGroundService _testGround;

        /// <summary>시험용 평지 (숲마다 하나)</summary>
        TestGroundService DebugGround => _testGround ??= new TestGroundService(_service, _view.gameObject.scene);

        /// <summary>조작을 막을지 (씬 준비 전·죽는 중)</summary>
        public override bool DebugBusy => _view == null || _dying;

        #region DebugTargets - 조작을 붙일 곳: 기본(이 상태·튜토리얼 담당), 현장 규칙, 시계, 날씨·하늘·횃불·밤 불빛·자원·밟은 땅·풀, 의뢰·생태계·무리·무리의 건물·거미굴·드라이어드 숲·용병·차원문·떨어진 금화·던전·코덱스·연구 캡슐, 현장 시전, 메모라이즈·마나 캡슐, 시험용 평지 (씬 준비 전엔 기본만)
        public override IEnumerable<object> DebugTargets()
        {
            foreach (object target in base.DebugTargets()) yield return target;
            if (_view == null) yield break;
            yield return _service;
            yield return _view.Clock;
            yield return _weather;
            yield return _view.Sky;
            yield return _torch;
            yield return _view.NightLights;
            yield return _view.Resources;
            yield return _ground;
            if (_view.Grass != null) yield return _view.Grass;
            yield return _quest;
            yield return _ecosystem;
            yield return _herds;
            yield return _camps;
            yield return _dens;
            yield return _groves;
            yield return _birds;
            yield return _party;
            yield return _portals;
            yield return _loot;
            yield return _dungeon;
            yield return _codex;
            yield return _research;
            yield return _view.Cast;
            yield return _memorize;
            yield return _mana;
            yield return DebugGround;
        }
        #endregion

        #region DebugFillSlots - 코덱스의 다중 룬 마법(도감 순서)으로 빈 단축키 칸을 채움 (오늘 기회를 주고 메모라이즈 캡슐 진입점으로 넣은 뒤 바꾸기 끝. 하나라도 넣으면 그날 기회는 씀)
        [DebugControl("메모라이즈", "코덱스 주문으로 칸 채우기")]
        string DebugFillSlots()
        {
            _memorize.GrantChance(_view.Clock.Day);
            // 넣은 수
            int count = 0;
            foreach (SpellSO spell in _codex.CollectedSpells())
                if (_memorize.Memorize(spell, null) == MemorizeResult.Done) count++;
            _memorize.EndEditing();
            return string.Format(CultureInfo.InvariantCulture, "{0}칸 채움", count);
        }
        #endregion

        #region DebugNewIsland - 생태계 캡슐에 고른 씨앗으로 섬을 새로 뽑고 오늘까지 센 뒤, 차원문을 새로 열린 자리로 옮기고 (발견 기록도 지움) 거기 딸린 자원과 무리의 건물과 둘레의 무리를 다시 놓음
        [DebugControl("생태계", "그 씨앗으로 새 섬")]
        string DebugNewIsland()
        {
            if (DebugBusy) return "지금은 안 됨";
            _herds.DebugHide();
            // 한 일
            string done = _ecosystem.DebugRestart(_view.Clock.Day);
            _portals.DebugForget();
            _portals.Place();
            _view.Resources.DebugReopen();
            _quest.SettleIfEmpty();
            _camps.Open(_view.Player.transform.position);
            _herds.Open(_view.Player.transform.position);
            return done;
        }
        #endregion

        #region DebugGold - 가진 금화 (넣으면 0 이상으로 자름. 숲 HUD엔 금화가 없음)
        [DebugControl("판", "금화")]
        int DebugGold
        {
            get => Game.Run.Gold;
            set => Game.Run.Gold = Mathf.Max(0, value);
        }
        #endregion

        #region DebugWhere - 마법사가 있는 곳 ("N지역 땅 이름", "시험용 평지", "던전 안")
        [DebugControl("숲", "위치")]
        string DebugWhere => FieldService.IsOutside(_view.Player.transform.position)
            ? string.Format(CultureInfo.InvariantCulture, "{0}지역 {1}", RegionAt(), _land.DebugNameAt(_view.Player.transform.position))
            : DebugGround.Contains(_view.Player.transform.position) ? "시험용 평지" : "던전 안";
        #endregion

        #region DebugMutatedArea - 마법사가 어느 변이한 지역 안에 섰는지와 그 문에서의 거리
        [DebugControl("변이한 지역", "지금 선 곳")]
        string DebugMutatedArea => FieldService.IsOutside(_view.Player.transform.position) ? _portals.DebugAreaAt(_view.Player.transform.position) : "섬 위가 아님";
        #endregion

        #region DebugInvincible - 마법사가 피해를 안 받는지 (방호막과 따로)
        [DebugControl("숲", "무적")]
        bool DebugInvincible
        {
            get => _view.PlayerUnit.DebugInvincible;
            set => _view.PlayerUnit.DebugInvincible = value;
        }
        #endregion

        #region DebugHurt - 마법사와 살아 있는 모험가의 체력을 절반으로 (나갔다 와도 남는지, 자면 차는지 볼 때)
        [DebugControl("숲", "모두 체력 절반으로")]
        string DebugHurt()
        {
            if (DebugBusy) return "지금은 안 됨";
            _view.PlayerUnit.SetHpRatio(DebugHurtRatio);
            foreach (MercenaryController mercenary in _party.Mercenaries)
                if (mercenary.Unit.IsAlive) mercenary.Unit.SetHpRatio(DebugHurtRatio);
            return "마법사와 모험가의 체력이 절반";
        }
        #endregion

        #region DebugRations - 원정 식량 (인분, 원정 캡슐. 0 이상. 하루가 지날 때 먹는 식량)
        [DebugControl("숲", "식량 (인분)")]
        int DebugRations
        {
            get => _expedition.Rations;
            set => _expedition.DebugSetRations(value);
        }
        #endregion

        #region DebugDie - 마법사를 죽임 (실제 죽음 경로: 금화 떨굼 → 용병 도망 → 여관 부활). 방호막·무적으로 안 죽으면 그렇다고 알림
        [DebugControl("숲", "죽기")]
        string DebugDie()
        {
            if (DebugBusy) return "지금은 안 됨";
            _view.PlayerUnit.TakeDamage(float.MaxValue, null);
            return _view.PlayerUnit.IsAlive ? "안 죽음 (방호막·무적이면 끝나거나 끈 뒤 다시)" : "죽음 → 금화 떨굼 → 용병 도망 → 여관 침대에서 깸";
        }
        #endregion

        #region DebugReenter - 숲을 나갔다 바로 다시 들어옴 (나갈 때 경로 MarkLeaving 그대로, 전초기지는 건너뜀 → 로딩창)
        [DebugControl("숲", "나갔다 다시 들어오기")]
        string DebugReenter()
        {
            if (DebugBusy) return "지금은 안 됨";
            _worldSubState.MarkLeaving();
            Game.ChangeState(new FieldState());
            return "나갔다 다시 들어옴 (로딩창 넘기기). 클리어했으면 새 던전, 무리는 지금 사는 수만큼 나타남";
        }
        #endregion

        #region DebugMoveNearPortal - 마법사·용병을 가장 가까운 안 찾은 차원문의 앞쪽 50m로 (덮개 페이드, 차원문을 봄. 걸어가면 발견)
        [DebugControl("숲", "안 찾은 차원문 근처로")]
        string DebugMoveNearPortal()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 가장 가까운 안 찾은 차원문
            Transform hidden = _portals.DebugNearestHidden(_view.Player.transform.position);
            return hidden == null ? "다 발견함" : DebugMoveNear(hidden.position, hidden.forward, "안 찾은 차원문 50m 앞으로 (걸어가면 발견)");
        }
        #endregion

        #region DebugMoveNextPack - 마법사·용병을 누가 사는 다음 자리 50m 앞으로 (누를 때마다 다음 자리. 섬을 한 바퀴 둘러봄)
        [DebugControl("무리", "다음 무리 근처로")]
        string DebugMoveNextPack()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 다음 무리 자리
            SpawnPointView point = _herds.DebugNext();
            return point == null ? "무리 자리 없음" : DebugMoveNear(point.transform.position, point.transform.forward, point.Id + " 무리 50m 앞으로");
        }
        #endregion

        #region DebugMoveNextSquad - 마법사·용병을 가장 가까운 무리의 다음 조 50m 앞으로 (누를 때마다 다음 조. 멀리 나간 정찰조를 보러 감)
        [DebugControl("무리", "가까운 무리의 다음 조 근처로")]
        string DebugMoveNextSquad()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 다음 조가 있는 곳과 번호
            (Vector3 at, int number)? squad = _herds.DebugNextSquad();
            return squad == null ? "무리 없음" : DebugMoveNear(squad.Value.at, Vector3.forward, string.Format(CultureInfo.InvariantCulture, "{0}조 50m 앞으로", squad.Value.number));
        }
        #endregion

        #region DebugMoveNextDen - 마법사·용병을 다음 거미굴 어귀 50m 앞으로 (누를 때마다 다음 굴)
        [DebugControl("거미굴", "다음 거미굴 근처로")]
        string DebugMoveNextDen()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 다음 거미굴
            DenView den = _dens.DebugNext();
            return den == null ? "거미굴 없음" : DebugMoveNear(den.transform.position, den.Mouth.position - den.transform.position, den.Point.Id + " 거미굴 어귀 50m 앞으로");
        }
        #endregion

        #region DebugMoveGrove - 마법사·용병을 드라이어드 숲 50m 앞으로
        [DebugControl("드라이어드 숲", "숲 근처로")]
        string DebugMoveGrove()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 드라이어드 숲
            GroveController grove = _groves.DebugMain;
            return grove == null ? "숲 없음" : DebugMoveNear(grove.transform.position, grove.transform.forward, "드라이어드 숲 50m 앞으로 (지나가기만 하면 안 덤빔)");
        }
        #endregion

        #region DebugMoveNextNightLight - 마법사·용병을 다음 밤 불빛(모닥불·빛버섯) 50m 앞으로 (누를 때마다 다음 불빛)
        [DebugControl("숲", "다음 밤 불빛 근처로")]
        string DebugMoveNextNightLight()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 다음 밤 불빛
            NightLightView light = _view.NightLights.DebugNext();
            return light == null ? "밤 불빛 없음" : DebugMoveNear(light.transform.position, light.transform.forward, light.name + " 불빛 50m 앞으로 (밤에만 켜짐)");
        }
        #endregion

        #region DebugMoveNextResource - 마법사·용병을 고른 종류의 가까운 자원 군락 앞으로 (누를 때마다 아직 안 간 가까운 군락). 벼랑 끝이 아니고 군락이 보이는 데를 골라 섬
        [DebugControl("자원", "고른 종류의 가까운 군락 앞으로")]
        string DebugMoveNextResource()
        {
            if (DebugBusy) return "지금은 안 됨";
            Vector3 from = _view.Player.transform.position;
            ResourceView site = _view.Resources.DebugNext(from);
            if (site == null) return "이 판에 없는 종류";
            // 볼 것과 거기서 설 데 쪽: 가까운 것부터, 온 쪽부터 여덟 쪽씩 (빛버섯은 자리만 있어서 그 자리)
            (Vector3 at, Vector3 way)[] looks = site.transform.Cast<Transform>().Select(piece => piece.position).DefaultIfEmpty(site.transform.position).OrderBy(at => (at - from).sqrMagnitude)
                .SelectMany(at => Enumerable.Range(0, DebugLookTurns).Select(i => (at, Quaternion.Euler(0f, 360f / DebugLookTurns * i, 0f) * Vector3.ProjectOnPlane(from - at, Vector3.up).normalized))).ToArray();
            (Vector3 near, Vector3 side) = looks.Where(look => IsClear(look.at, look.way)).DefaultIfEmpty(looks[0]).First();
            return DebugMoveNear(near, side, site.Kind + " 군락 앞으로", DebugResourceGap, DebugResourceSample);

            // 거기 서면 벼랑 끝이 아니고, 높이가 비슷하고, 눈에서 그것까지 안 가리는지
            bool IsClear(Vector3 at, Vector3 way) => NavMesh.SamplePosition(at + way * DebugResourceGap, out NavMeshHit spot, DebugResourceSample, NavMesh.AllAreas)
                && NavMesh.FindClosestEdge(spot.position, out NavMeshHit edge, NavMesh.AllAreas) && edge.distance > DebugResourceEdge
                && Mathf.Abs(spot.position.y - at.y) < DebugResourceRise
                && (!Physics.Linecast(spot.position + Vector3.up * _view.Player.Head.localPosition.y, at + Vector3.up * 0.5f, out RaycastHit wall, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || wall.transform.IsChildOf(site.transform));
        }
        #endregion

        #region DebugMoveQuestPack - 마법사·용병을 받은 의뢰의 첫 무리 자리 50m 앞으로
        [DebugControl("의뢰", "의뢰 무리 근처로")]
        string DebugMoveQuestPack()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 의뢰에 적힌 첫 무리 자리
            SpawnPointView point = _quest.HasQuest && _quest.Current.Packs.Length > 0 ? _herds.DebugPoint(_quest.Current.Packs[0]) : null;
            return point == null ? "받은 의뢰에 적힌 무리 없음" : DebugMoveNear(point.transform.position, point.transform.forward, point.Id + " 무리 50m 앞으로");
        }
        #endregion

        #region DebugKillLeavingOneTarget - 진행 중인 의뢰의 소탕 대상을 1마리만 남기고 쓰러뜨림
        [DebugControl("의뢰", "의뢰 무리 1마리만 남기기")]
        string DebugKillLeavingOneTarget()
        {
            if (DebugBusy) return "지금은 안 됨";
            if (!_quest.HasQuest || _quest.IsCleared) return "진행 중인 의뢰 없음 (의뢰를 못 끝낸 채로)";
            // 쓰러뜨리기 전의 수
            int before = _quest.DebugRemaining;
            foreach (string pack in _quest.Current.Packs)
                while (_quest.DebugRemaining > DebugKeepTargets && _ecosystem.CountAt(pack) > 0) _herds.DebugKill(pack);
            return string.Format(CultureInfo.InvariantCulture, "{0}마리를 쓰러뜨리고 {1}마리 남김", before - _quest.DebugRemaining, _quest.DebugRemaining);
        }
        #endregion

        #region DebugDeadlineStatus - 받은 의뢰의 마감날과 남은 날 (의뢰가 없으면 -, 지났으면 마감 지남)
        [DebugControl("의뢰", "의뢰 마감")]
        string DebugDeadlineStatus
        {
            get
            {
                if (!_quest.HasQuest) return "-";
                // 남은 날 (오늘도 셈)
                int left = _quest.LastDay - Game.Run.Clock.Day + 1;
                return left > 0
                    ? string.Format(CultureInfo.InvariantCulture, "{0}일째까지 ({1}일 남음)", _quest.LastDay, left)
                    : string.Format(CultureInfo.InvariantCulture, "{0}일째에 지남 (보고하면 실패)", _quest.LastDay);
            }
        }
        #endregion

        #region DebugQuestCleared - 받은 의뢰의 소탕을 끝냈는지 (의뢰가 없으면 안 바뀜). 목표 갱신 (끝냈으면 '숲 입구로 돌아가기')
        [DebugControl("의뢰", "소탕 끝냄")]
        bool DebugQuestCleared
        {
            get => _quest.IsCleared;
            set
            {
                _quest.DebugSetCleared(value);
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugQuestLate - 받은 의뢰의 마감날을 어제로 (숲에선 아무 일 없음, 보고하면 실패)
        [DebugControl("의뢰", "마감 지나게")]
        string DebugQuestLate()
        {
            if (DebugBusy) return "지금은 안 됨";
            return _quest.DebugSetLastDay(Game.Run.Clock.Day - 1) ? "마감날 = 어제 (임무 일지 '기간 지남', 보고하면 실패)" : "받은 의뢰 없음";
        }
        #endregion

        #region DebugMoveDungeonFront - 마법사·용병을 던전 입구 밖으로 (덮개 페이드, 던전 드나들기와 같은 경로)
        [DebugControl("던전", "던전 입구 앞으로")]
        string DebugMoveDungeonFront() => DebugMove(_view != null ? _view.Dungeon.Outside : null, "던전 입구 밖으로");
        #endregion

        #region DebugMoveDungeonStart - 마법사·용병을 던전 안 시작 자리로
        [DebugControl("던전", "던전 안으로")]
        string DebugMoveDungeonStart() => DebugMove(_view != null ? _view.Dungeon.StartPoint : null, "던전 시작 자리로");
        #endregion

        #region DebugMoveBossFront - 마법사·용병을 보스 12m 앞으로 (시작 자리에서 보스 쪽, 보스방 입구 바로 안)
        [DebugControl("던전", "보스방 앞으로")]
        string DebugMoveBossFront()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 던전 씬 참조
            DungeonView dungeon = _view.Dungeon;
            // 시작 자리 → 보스 평면 방향
            Vector3 toBoss = Vector3.ProjectOnPlane(dungeon.BossPoint.position - dungeon.StartPoint.position, Vector3.up).normalized;
            return DebugMove(DebugPointAt(dungeon.BossPoint.position - toBoss * DebugBossFrontGap, toBoss), "보스 12m 앞으로");
        }
        #endregion

        #region DebugMoveTestGround - 마법사·용병을 시험용 평지 가운데로 (처음이면 평지를 꺼냄)
        [DebugControl("몬스터", "시험용 평지로")]
        string DebugMoveTestGround() => DebugBusy ? "지금은 안 됨" : DebugMove(DebugGround.Open(), "시험용 평지로");
        #endregion

        #region DebugMoveEntry - 마법사·용병을 숲 입구로 (시험용 평지에서 돌아올 때)
        [DebugControl("몬스터", "숲 입구로")]
        string DebugMoveEntry() => DebugMove(_view != null ? _view.Entry : null, "숲 입구로");
        #endregion

        #region DebugMove - 덮개를 덮고 마법사·용병을 그 자리로 (상호작용 하위 상태 MoveParty 경로). 한 일
        /// <param name="point">옮길 자리</param>
        /// <param name="where">어디로 (한 일 글)</param>
        string DebugMove(Transform point, string where)
        {
            if (DebugBusy || point == null) return "지금은 안 됨";
            _interactSubState.MoveParty(point);
            return string.Format(CultureInfo.InvariantCulture, "덮개 → 마법사·용병을 {0}", where);
        }
        #endregion

        #region DebugPointAt - 임시 옮길 자리를 그곳(NavMesh 위)·방향으로 (처음이면 숲 씬에 만듦)
        /// <param name="position">자리</param>
        /// <param name="forward">바라볼 평면 방향</param>
        Transform DebugPointAt(Vector3 position, Vector3 forward)
        {
            if (_debugPoint == null)
            {
                // 임시 자리 오브젝트
                var go = new GameObject("DebugPoint");
                SceneManager.MoveGameObjectToScene(go, _view.gameObject.scene);
                _debugPoint = go.transform;
            }
            _debugPoint.SetPositionAndRotation(FieldService.Sample(position), Quaternion.LookRotation(forward.sqrMagnitude > 0f ? forward : Vector3.forward, Vector3.up));
            return _debugPoint;
        }
        #endregion

        #region DebugMoveNear - 마법사·용병을 그 자리에서 떨어진 걸을 수 있는 곳으로 (앞쪽부터 여덟 쪽을 보고, 그 자리를 보게 섬)
        /// <param name="at">볼 자리</param>
        /// <param name="forward">먼저 볼 쪽</param>
        /// <param name="where">옮긴 곳 글</param>
        /// <param name="gap">떨어질 거리 (m)</param>
        /// <param name="sample">그 둘레에서 걸을 수 있는 곳을 찾는 거리 (m)</param>
        string DebugMoveNear(Vector3 at, Vector3 forward, string where, float gap = DebugLookGap, float sample = DebugLookSample)
        {
            for (int i = 0; i < DebugLookTurns; i++)
            {
                // 자리 → 설 데 쪽
                Vector3 toward = Quaternion.Euler(0f, 360f / DebugLookTurns * i, 0f) * Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
                if (!NavMesh.SamplePosition(at + toward * gap, out NavMeshHit hit, sample, NavMesh.AllAreas)) continue;
                return DebugMove(DebugPointAt(hit.position, Vector3.ProjectOnPlane(at - hit.position, Vector3.up)), where);
            }
            return "둘레에 설 데가 없음";
        }
        #endregion
    }
}
#endif
