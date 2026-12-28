using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>숲 한 판의 현장 규칙 (MonoBehaviour 아님. FieldState가 만들어 Controller들에 넘김): 몸 목록, 가까운 상대·조준 보정 대상·범위 안 몸 찾기(숨은 몸은 건너뜀), 빈자리 확인, 층과 거리 재기, 무리 깨우기·무리의 지금 모습, 전투 상황, 마법사가 마지막으로 때린 적, 주문이 떨어진 자리 알림, 놓을 자리를 NavMesh에 붙이기. 날씨에 따른 배율과 번지는 전기는 FieldService.Weather.cs, 발소리는 FieldService.Footstep.cs, 차원문 둘레의 변이한 지역은 FieldService.MutatedArea.cs</summary>
    public sealed partial class FieldService
    {
        /// <summary>이보다 낮으면 땅속 던전 (m). 바깥에서 가장 낮은 바다 바닥(-16m)과 던전(-60m) 사이</summary>
        const float DungeonTop = -30f;

        /// <summary>이보다 높으면 시험용 평지 (m). 바깥에서 가장 높은 봉우리(471m)와 시험용 평지(1000m) 사이</summary>
        const float SkyBottom = 700f;

        /// <summary>거리에 안 넣는 높이 차이 (m, 사람 키쯤). 이 안의 턱과 비탈에서는 평평한 땅과 똑같이 때림</summary>
        const float FreeHeight = 2f;

        /// <summary>갈 곳이 길찾기 땅에서 멀 때 (벼랑 중턱, 높은 바위 위) 가까운 길찾기 땅을 찾는 거리 (m)</summary>
        const float GoalSearchDistance = 20f;

        /// <summary>놓을 자리를 NavMesh에 붙일 때 찾는 거리 (m)</summary>
        const float SampleDistance = 4f;

        /// <summary>새 무리 번호가 시작하는 값 (던전 1000부터·시험용 평지 5001부터와 안 겹치게)</summary>
        const int FirstPack = 100001;

        /// <summary>등록된 몸 (마법사·용병·적, 등록 순서. 죽어도 남음)</summary>
        readonly List<FieldUnitController> _units = new();

        /// <summary>등록된 적 (무리 깨우기·노림 확인용)</summary>
        readonly List<EnemyController> _enemies = new();

        /// <summary>쫓는 중인 적 수 (0보다 크면 전투 상황)</summary>
        int _engaged;

        /// <summary>다음 새 무리의 번호</summary>
        int _nextPack = FirstPack;

        /// <summary>마법사 몸</summary>
        public FieldUnitController Player { get; }

        /// <summary>전투 상황인지 (적이 알아채고 공격하러 오는 중)</summary>
        public bool InCombat => _engaged > 0;

        /// <summary>마법사가 마지막으로 때린 적 몸 (없으면 null)</summary>
        public FieldUnitController LastHit { get; private set; }

        /// <summary>마법사가 마지막으로 때린 시각 (게임 시간, 초)</summary>
        public float LastHitTime { get; private set; }

        /// <summary>떨어진 금화 지점 (없으면 null)</summary>
        public Transform Loot { get; private set; }

        /// <summary>떨어진 금화</summary>
        public int LootGold { get; private set; }

        /// <summary>줍는 몬스터가 주운 물건을 가져가는 곳 (던전 입구 밖. 없으면 null)</summary>
        public Transform StashPoint { get; set; }

        /// <summary>전투 상황이 바뀜 (true = 시작)</summary>
        public event Action<bool> CombatChanged;

        /// <summary>적을 맞히는 주문이 떨어짐 (자리, 주문 원소): 탄이 몸·땅에 터진 곳, 목표·범위·뿜기로 바로 생긴 곳, 필드를 놓은 곳. 안 맞고 사라진 탄·입히는 주문·자기에게 쓰는 주문은 안 알림. 원소가 여럿이면 다 켜짐, 원소 룬이 없는 주문은 None</summary>
        public event Action<Vector3, SpellElement> SpellLanded;

        /// <summary>떨어진 금화를 누가 주움 (지점을 지울 때)</summary>
        public event Action LootTaken;

        /// <summary>금화를 떨굼 (자리, 금화. 들고 가던 몬스터가 쓰러짐)</summary>
        public event Action<Vector3, int> LootDropped;

        /// <summary>몬스터가 금화를 던전에 보관함 (금화)</summary>
        public event Action<int> LootStored;

        /// <summary>적을 등록함 (놓은 적, 부하, 다시 일어난 적)</summary>
        public event Action<EnemyController> EnemyRegistered;

        #region FieldService - 마법사 몸을 받아 첫 몸으로 등록
        /// <param name="player">마법사 몸</param>
        public FieldService(FieldUnitController player)
        {
            Player = player != null ? player : throw new ArgumentNullException(nameof(player));
            Register(player);
        }
        #endregion

        #region Register - 몸 등록 (비었거나 이미 있으면 무시). 파티의 몸이면 발소리를 듣기 시작
        /// <param name="unit">등록할 몸</param>
        public void Register(FieldUnitController unit)
        {
            if (unit == null || _units.Contains(unit)) return;
            _units.Add(unit);
            if (unit.Team == FieldTeam.Party) unit.Stepped += OnStepped;
        }
        #endregion

        #region RegisterEnemy - 적 등록 (몸도 같이)
        /// <param name="enemy">등록할 적</param>
        public void RegisterEnemy(EnemyController enemy)
        {
            if (enemy == null || _enemies.Contains(enemy)) return;
            _enemies.Add(enemy);
            Register(enemy.Unit);
            EnemyRegistered?.Invoke(enemy);
        }
        #endregion

        #region Nearest - 그 편의 살아 있고 드러나 있는 몸 중 기준점과 같은 층에서 가장 가까운 것 (최대 거리 안). 없으면 null
        /// <param name="team">찾을 편</param>
        /// <param name="from">기준점</param>
        /// <param name="maxDistance">최대 거리 (m)</param>
        /// <param name="inMutatedArea">차원문 둘레의 변이한 지역 안에 있는 몸만 찾을지</param>
        /// <param name="only">여기에 맞는 몸만 찾음 (없으면 다)</param>
        public FieldUnitController Nearest(FieldTeam team, Vector3 from, float maxDistance, bool inMutatedArea = false, Predicate<FieldUnitController> only = null)
        {
            // 찾은 몸과 거리
            FieldUnitController best = null;
            float bestDistance = maxDistance;
            foreach (FieldUnitController unit in _units)
            {
                if (unit == null || !unit.IsAlive || unit.Cover != FieldCover.Open || unit.Team != team || !SameLevel(unit.transform.position, from)) continue;
                // 거리
                float distance = Distance(from, unit.transform.position);
                if (distance > bestDistance || (inMutatedArea && !InMutatedArea(unit.transform.position)) || (only != null && !only(unit))) continue;
                bestDistance = distance;
                best = unit;
            }
            return best;
        }
        #endregion

        #region AimTarget - 시선 앞 maxDistance 안에서 시선과 가로 거리가 maxOffset 안인 겨눌 수 있는 몸(기본 적) 중 가로 거리가 가장 작은 것 (v1 조준 보정. 굴이나 물속에 든 몸은 뺌). 없으면 null
        /// <param name="ray">시선 (눈 위치·방향)</param>
        /// <param name="maxDistance">앞쪽 최대 거리 (m)</param>
        /// <param name="maxOffset">시선에서 최대 가로 거리 (m)</param>
        /// <param name="kind">겨눌 수 있는 몸 (적·무기 든 몸·아군)</param>
        public FieldUnitController AimTarget(Ray ray, float maxDistance, float maxOffset, SpellTargetKind kind = SpellTargetKind.Enemy)
        {
            // 찾은 몸과 가로 거리
            FieldUnitController best = null;
            float bestOffset = maxOffset;
            foreach (FieldUnitController unit in _units)
            {
                if (unit == null || !unit.IsAlive || unit.Cover == FieldCover.Inside || !CanAim(unit, kind)) continue;
                // 눈에서 몸 겨눌 점까지
                Vector3 to = unit.AimPoint - ray.origin;
                // 시선 방향 거리
                float along = Vector3.Dot(to, ray.direction);
                if (along <= 0f || along > maxDistance) continue;
                // 시선에서 가로 거리
                float offset = (to - ray.direction * along).magnitude;
                if (offset >= bestOffset) continue;
                bestOffset = offset;
                best = unit;
            }
            return best;
        }
        #endregion

        #region CanAim - 그 몸을 겨눌 수 있는지: 적은 적 편, 무기 든 몸은 무기를 든 마법사 아닌 몸, 아군은 파티 편의 마법사 아닌 몸
        /// <param name="unit">몸</param>
        /// <param name="kind">겨눌 수 있는 몸</param>
        bool CanAim(FieldUnitController unit, SpellTargetKind kind) => kind switch
        {
            SpellTargetKind.Armed => unit.Armed && unit != Player,
            SpellTargetKind.Ally => unit.Team == FieldTeam.Party && unit != Player,
            _ => unit.Team == FieldTeam.Enemy,
        };
        #endregion

        #region FindInRadius - 그 편의 살아 있는 몸 중 중심과 같은 층에서 반지름(+몸 반지름) 안인 것을 result에 채움 (굴이나 물속에 든 몸은 뺌)
        /// <param name="team">찾을 편</param>
        /// <param name="center">중심</param>
        /// <param name="radius">반지름 (m)</param>
        /// <param name="result">채울 목록 (먼저 비움)</param>
        public void FindInRadius(FieldTeam team, Vector3 center, float radius, List<FieldUnitController> result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            foreach (FieldUnitController unit in _units)
            {
                if (unit == null || !unit.IsAlive || unit.Cover == FieldCover.Inside || unit.Team != team || !SameLevel(unit.transform.position, center)) continue;
                if (Distance(center, unit.transform.position) <= radius + unit.Radius) result.Add(unit);
            }
        }
        #endregion

        #region IsOccupied - 그 자리에 다른 산 몸이 서 있는지 (같은 층, 두 몸 반지름 합보다 가까움. 굴이나 물속에 든 몸은 뺌. 순간이동 자리)
        /// <param name="point">볼 자리</param>
        /// <param name="self">서려는 몸 (자기는 안 셈)</param>
        public bool IsOccupied(Vector3 point, FieldUnitController self)
        {
            if (self == null) throw new ArgumentNullException(nameof(self));
            foreach (FieldUnitController unit in _units)
            {
                if (unit == null || unit == self || !unit.IsAlive || unit.Cover == FieldCover.Inside || !SameLevel(unit.transform.position, point)) continue;
                if (Distance(point, unit.transform.position) < self.Radius + unit.Radius) return true;
            }
            return false;
        }
        #endregion

        #region NewPack - 새 무리 번호 (바깥에 나타나는 무리, 족장이 부른 부하. 부하를 원래 무리에 넣으면 먼저 쓰러진 것까지 세어서 나오자마자 달아남)
        public int NewPack() => _nextPack++;
        #endregion

        #region WakePack - 같은 무리의 쉬는 적을 다 깨워 target을 쫓게 함
        /// <param name="pack">무리 번호</param>
        /// <param name="target">쫓을 몸</param>
        public void WakePack(int pack, FieldUnitController target)
        {
            foreach (EnemyController enemy in _enemies)
                if (enemy != null && enemy.Pack == pack) enemy.Wake(target);
        }
        #endregion

        #region PackOf - 그 적과 같은 무리의 지금 모습 (수, 어른, 가운데, 그 적이 산 무리에서 몇 번째인지). 치워진 적은 안 셈
        /// <param name="member">무리의 적</param>
        public PackSpec PackOf(EnemyController member)
        {
            if (member == null) throw new ArgumentNullException(nameof(member));
            // 무리 수·산 수, 어른 수·산 어른 수, 그 적의 차례
            int total = 0;
            int alive = 0;
            int leaders = 0;
            int aliveLeaders = 0;
            int rank = 0;
            // 산 무리 자리의 합
            Vector3 sum = Vector3.zero;
            foreach (EnemyController enemy in _enemies)
            {
                // 무리 번호는 치워진 적도 읽혀서 먼저 봄 (치워졌는지 보는 것보다 쌈)
                if (enemy.Pack != member.Pack || enemy == null) continue;
                total++;
                if (enemy.IsLeader) leaders++;
                if (!enemy.Unit.IsAlive) continue;
                if (enemy == member) rank = alive;
                alive++;
                if (enemy.IsLeader) aliveLeaders++;
                sum += enemy.transform.position;
            }
            return new PackSpec(total, alive, leaders, aliveLeaders, rank, alive > 0 ? sum / alive : member.transform.position);
        }
        #endregion

        #region FindPack - 그 적과 같은 무리의 산 적 중 같은 층에서 반지름 안에 선 것을 result에 채움 (그 적도 넣음)
        /// <param name="member">무리의 적</param>
        /// <param name="radius">반지름 (m)</param>
        /// <param name="result">채울 목록 (먼저 비움)</param>
        public void FindPack(EnemyController member, float radius, List<EnemyController> result)
        {
            if (member == null) throw new ArgumentNullException(nameof(member));
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            // 가운데 (그 적 자리)
            Vector3 center = member.transform.position;
            foreach (EnemyController enemy in _enemies)
            {
                if (enemy.Pack != member.Pack || enemy == null || !enemy.Unit.IsAlive || !SameLevel(enemy.transform.position, center)) continue;
                if (enemy.DistanceTo(center) <= radius) result.Add(enemy);
            }
        }
        #endregion

        #region SetEngaged - 적 하나가 쫓기 시작하거나 그만둠. 전투 상황이 바뀌면 알림
        /// <param name="engaged">쫓기 시작했는지</param>
        public void SetEngaged(bool engaged)
        {
            // 바뀌기 전 전투 상황
            bool was = InCombat;
            _engaged = Mathf.Max(0, _engaged + (engaged ? 1 : -1));
            if (was != InCombat) CombatChanged?.Invoke(InCombat);
        }
        #endregion

        #region IsTargeted - 쫓는 적 중 이 몸을 노리는 것이 있는지 (죽은 뒤 도망 시뮬)
        /// <param name="unit">확인할 몸</param>
        public bool IsTargeted(FieldUnitController unit)
        {
            if (unit == null) return false;
            foreach (EnemyController enemy in _enemies)
                if (enemy != null && enemy.Target == unit) return true;
            return false;
        }
        #endregion

        #region ReportHit - 마법사가 적을 때림 (위 가운데 대상 체력 막대)
        /// <param name="enemy">맞은 적 몸</param>
        public void ReportHit(FieldUnitController enemy)
        {
            LastHit = enemy;
            LastHitTime = Time.time;
        }
        #endregion

        #region ReportSpellLanded - 적을 맞히는 주문이 떨어짐 (탄·효과가 부름)
        /// <param name="position">떨어진 자리</param>
        /// <param name="element">주문 원소 (원소 룬이 없으면 None)</param>
        public void ReportSpellLanded(Vector3 position, SpellElement element) => SpellLanded?.Invoke(position, element);
        #endregion

        #region SetLoot - 떨어진 금화 지점과 금화를 정함 (없으면 null·0)
        /// <param name="pile">떨어진 금화 지점</param>
        /// <param name="gold">금화</param>
        public void SetLoot(Transform pile, int gold)
        {
            Loot = gold > 0 ? pile : null;
            LootGold = Loot != null ? gold : 0;
        }
        #endregion

        #region TakeLoot - 떨어진 금화를 다 주움 (지점이 없어짐 알림). 주운 금화
        public int TakeLoot()
        {
            if (Loot == null) return 0;
            // 주운 금화
            int gold = LootGold;
            Loot = null;
            LootGold = 0;
            LootTaken?.Invoke();
            return gold;
        }
        #endregion

        #region DropLoot - 금화를 그 자리에 떨굼 알림 (FieldState가 지점을 만들고 SetLoot)
        /// <param name="position">떨군 곳</param>
        /// <param name="gold">금화</param>
        public void DropLoot(Vector3 position, int gold)
        {
            if (gold > 0) LootDropped?.Invoke(position, gold);
        }
        #endregion

        #region LayCarried - 몬스터가 들고 가던 금화를 그 자리에 떨굼 (파티가 현장을 나갈 때. 안 그러면 몬스터와 같이 없어짐)
        public void LayCarried()
        {
            foreach (EnemyController enemy in _enemies)
                if (enemy != null) enemy.LayLoot();
        }
        #endregion

        #region StoreLoot - 금화를 던전에 보관함 알림
        /// <param name="gold">금화</param>
        public void StoreLoot(int gold)
        {
            if (gold > 0) LootStored?.Invoke(gold);
        }
        #endregion

        #region SameLevel - 두 곳이 같은 층인지 (땅속 던전끼리, 바깥끼리, 시험용 평지끼리). 바깥에서는 벼랑 위와 아래도 같은 층이고, 닿는지는 Distance가 높이까지 잼
        /// <param name="a">한 곳</param>
        /// <param name="b">다른 곳</param>
        public static bool SameLevel(Vector3 a, Vector3 b) => LevelOf(a) == LevelOf(b);
        #endregion

        #region IsOutside - 바깥(땅 위)인지. 던전 안이나 시험용 평지면 아님
        /// <param name="point">볼 곳</param>
        public static bool IsOutside(Vector3 point) => LevelOf(point) == 0;
        #endregion

        #region LevelOf - 층 (땅속 던전 -1, 바깥 0, 시험용 평지 1)
        /// <param name="point">볼 곳</param>
        static int LevelOf(Vector3 point) => point.y < DungeonTop ? -1 : point.y > SkyBottom ? 1 : 0;
        #endregion

        #region SetGoal - 그 곳까지 길을 구함. 길찾기 땅에서 멀어 못 구하면 (벼랑 중턱, 높은 바위 위) 가장 가까운 길찾기 땅까지
        /// <param name="agent">움직일 몸 (NavMesh 위)</param>
        /// <param name="point">갈 곳</param>
        public static void SetGoal(NavMeshAgent agent, Vector3 point)
        {
            if (!agent.SetDestination(point) && NavMesh.SamplePosition(point, out NavMeshHit hit, GoalSearchDistance, NavMesh.AllAreas)) agent.SetDestination(hit.position);
        }
        #endregion

        #region Distance - 두 곳 사이 거리: 평면 거리에, 사람 키(2m)를 넘는 높이 차이를 넣음 (벼랑 위와 아래에서는 안 닿게)
        /// <param name="a">한 곳</param>
        /// <param name="b">다른 곳</param>
        public static float Distance(Vector3 a, Vector3 b)
        {
            // a에서 b까지 (높이는 사람 키를 넘는 만큼만)
            Vector3 way = b - a;
            way.y = Mathf.Max(0f, Mathf.Abs(way.y) - FreeHeight);
            return way.magnitude;
        }
        #endregion

        #region Sample - 가까운 NavMesh 위 자리 (없으면 그대로). 숲·던전에 적·용병·금화를 놓을 때
        /// <param name="position">놓으려는 곳</param>
        public static Vector3 Sample(Vector3 position) =>
            NavMesh.SamplePosition(position, out NavMeshHit hit, SampleDistance, NavMesh.AllAreas) ? hit.position : position;
        #endregion

        #region Flat - 높이를 뺀 벡터
        /// <param name="v">벡터</param>
        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
        #endregion
    }
}
