using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    /// <summary>전초기지 밖 무리 캡슐 (MonoBehaviour 아님. FieldState가 만들고 이음): 사는 자리와 무리 데이터, 그 자리에 지금 몇 마리가 사는지 묻는 함수를 받아, 파티가 가까이 가면 그 수를 조로 나누고, 조마다 때에 맞는 곳에 보내고, 파티 눈에 들어올 거리에 있는 조만 몸을 놓음 (안 놓은 조는 지도 위의 점으로 걸어 다님). 멀어지면 치움. 한 번 만난 자리에는 파티가 멀어질 때까지 새로 안 나옴. 사는 수는 스스로 안 고치고, 하나나 우두머리가 쓰러졌다고 알리기만 함. 놓기는 HerdService.Place.cs, 때마다 있는 곳은 HerdService.Roam.cs, 사냥하러 가는 곳은 HerdService.Trip.cs, 눈앞의 사냥과 다툼은 HerdService.Hunt.cs, 겁은 HerdService.Fear.cs, 시체는 HerdService.Corpse.cs, 파티를 찾아오는 무리는 HerdService.Visit.cs</summary>
    public sealed partial class HerdService
    {
        /// <summary>나타나는 거리의 몇 배 멀어지면 치우는지 (그 거리에 서 있을 때 나타났다 사라졌다 하지 않게)</summary>
        const float HideRatio = 1.15f;

        /// <summary>파티와의 거리를 다시 재는 간격 (초)</summary>
        const float CheckSeconds = 0.25f;

        /// <summary>파티가 한 번에 이보다 멀리 가면 옮겨진 것 (m). 화면이 덮여 있으니 둘레의 무리를 바로 다 놓음</summary>
        public const float JumpDistance = 30f;

        /// <summary>사는 자리 하나와 거기서 나온 무리 (이번에 들어와 있는 동안만)</summary>
        sealed class Herd
        {
            /// <summary>사는 자리</summary>
            public SpawnPointView Point;

            /// <summary>무리 데이터</summary>
            public HerdSO Data;

            /// <summary>어느 조든 사는 자리에서 가장 멀리 나가는 거리 (m)</summary>
            public float Reach;

            /// <summary>파티가 가까이 와서 조로 나눈 뒤인지 (멀어지면 꺼짐)</summary>
            public bool IsMet;

            /// <summary>조로 나눈 날 (N일째), 그때의 수</summary>
            public int Day;
            public int Size;

            /// <summary>가장 큰 몬스터가 나타나는 거리 (m)</summary>
            public float Sight;

            /// <summary>조 (조 차례)</summary>
            public readonly List<Squad> Squads = new();

            /// <summary>싸우다가 태어난 몬스터 (나뉜 조각, 불려 나온 부하)와 우두머리를 잃고 흩어지는 몬스터. 사는 수에 안 셈</summary>
            public readonly List<EnemyController> Born = new();

            /// <summary>다음 쉴 곳 번호 (조마다 모이는 자리가 없는 무리만)</summary>
            public int NextLair;

            /// <summary>무리를 통째로 돌린 각도 (도)</summary>
            public float Turn;

            /// <summary>산 채로 놓인 수</summary>
            public int Placed
            {
                get
                {
                    int placed = 0;
                    foreach (Squad squad in Squads) placed += squad.Alive.Count;
                    return placed;
                }
            }

            /// <summary>이 자리에 남은 수 (아직 안 놓은 것까지)</summary>
            public int Left
            {
                get
                {
                    int left = 0;
                    foreach (Squad squad in Squads) left += squad.Alive.Count + squad.Waiting.Count;
                    return left;
                }
            }
        }

        /// <summary>같이 움직이는 조 하나 (하나가 알아채면 같이 덤빔)</summary>
        sealed class Squad
        {
            /// <summary>몇째 조인지</summary>
            public int Number;

            /// <summary>무리 번호 (첫 몸을 놓을 때마다 새로 받음)</summary>
            public int Id;

            /// <summary>나타나는 거리 (m, 조에서 가장 큰 몬스터에 맞춤). 이보다 조금 더 멀어지면 치움</summary>
            public float Sight;

            /// <summary>맡은 일 (없으면 null. 하루 내내 사는 자리에 있음)</summary>
            public DutyEntry Duty;

            /// <summary>지금 있을 곳과 하는 일 (맡은 일이 없거나 아직 안 정했으면 null)</summary>
            public HauntEntry Haunt;

            /// <summary>사는 자리에서 이 조가 모이는 곳</summary>
            public Vector3 Camp;

            /// <summary>안 놓은 동안 지금 있는 곳 (놓은 동안은 안 씀)</summary>
            public Vector3 At;

            /// <summary>있을 곳</summary>
            public Vector3 Goal;

            /// <summary>안 놓은 동안 걸어갈 길 (꺾이는 곳 차례. 비었으면 있을 곳으로 곧게 감)</summary>
            public readonly Queue<Vector3> Route = new();

            /// <summary>제 속도로 걷거나 날 때 가장 느린 몬스터의 속도 (m/s)</summary>
            public float Speed;

            /// <summary>있을 곳까지 가는 빠르기 (제 속도 대비)</summary>
            public float Pace;

            /// <summary>다음 곳을 정하기까지 (초)</summary>
            public float Stay;

            /// <summary>다음 곳을 정할 차례인지</summary>
            public bool IsDue;

            /// <summary>사는 자리에서 나간 쪽 (도)</summary>
            public float Angle;

            /// <summary>영역을 도는 쪽 (1이나 -1. 아직 안 나갔으면 0)</summary>
            public int Spin;

            /// <summary>같이 다니는 앞 조 (없으면 null)</summary>
            public Squad Mate;

            /// <summary>안 놓은 조가 이제 나타날 때인지</summary>
            public bool IsReady;

            /// <summary>다음 쉴 곳 번호 (조마다 모이는 자리가 있는 무리만), 있을 곳에서 다음에 설 자리 번호</summary>
            public int NextLair;
            public int NextHome;

            /// <summary>눈앞에서 하는 사냥이나 다툼 (없으면 null)</summary>
            public Hunt Hunt;

            /// <summary>마지막으로 잡아먹은 날, 마지막으로 다툰 날 (N일째). 하루에 한 번씩만</summary>
            public int FedDay;
            public int FeudDay;

            /// <summary>사냥감을 놓친 다음 쉴 남은 시간 (초)</summary>
            public float HuntRest;

            /// <summary>오늘 사냥하러 나가면 다투는 종에게 가는지</summary>
            public bool IsFeuding;

            /// <summary>파티를 찾아가는 일 (아니면 null), 마지막으로 찾아간 날 (N일째)</summary>
            public Visit Visit;
            public int VisitDay;

            /// <summary>놓은 산 몬스터 → 조의 하나</summary>
            public readonly Dictionary<EnemyController, Member> Alive = new();

            /// <summary>아직 안 놓은 것 (앞의 것이 가운데)</summary>
            public readonly List<Member> Waiting = new();
        }

        /// <summary>조의 하나</summary>
        sealed class Member
        {
            /// <summary>무엇으로 나오는지</summary>
            public HerdRoleEntry Role;

            /// <summary>무리에서 몇 번째인지 (둘러앉는 자리)</summary>
            public int Seat;

            /// <summary>사는 자리에서 쉬는 곳 (처음 놓을 때 정함. 아직이면 null)</summary>
            public Vector3? Lair;

            /// <summary>지금 있을 곳</summary>
            public Vector3 Home;
        }

        /// <summary>무리 판 데이터</summary>
        readonly HerdEntry _data;

        /// <summary>공용 적 프리팹 (무리 데이터에 프리팹이 없을 때)</summary>
        readonly EnemyController _prefab;

        /// <summary>현장 규칙</summary>
        readonly FieldService _field;

        /// <summary>자리 id로 지금 모습을 묻는 함수</summary>
        readonly Func<string, HabitatSpec> _look;

        /// <summary>오늘이 며칠째인지</summary>
        readonly Func<int> _today;

        /// <summary>지금 때</summary>
        readonly Func<DayPart> _part;

        /// <summary>사는 자리마다 무리 (자리 차례)</summary>
        readonly List<Herd> _herds = new();

        /// <summary>자리 id → 무리</summary>
        readonly Dictionary<string, Herd> _byId = new(StringComparer.Ordinal);

        /// <summary>마지막으로 본 파티 자리</summary>
        Vector3 _party;

        /// <summary>다음에 거리를 잴 때까지 (초)</summary>
        float _wait;

        /// <summary>받은 의뢰가 잡으라는 자리인지 묻는 함수 (상태가 이음. 그 무리는 멀리 안 나감)</summary>
        public Func<string, bool> IsWanted { get; set; } = _ => false;

        /// <summary>사는 자리에서 하나가 쓰러짐 (자리 id)</summary>
        public event Action<string> Killed;

        /// <summary>사는 자리의 우두머리가 쓰러짐 (자리 id. 이때 Killed는 안 알림)</summary>
        public event Action<string> LeaderKilled;

        /// <summary>시체를 놓음</summary>
        public event Action<EnemyController> CorpseSpawned;

        #region HerdService - 판 데이터, 사는 자리, 종마다 무리 데이터, 공용 적 프리팹, 현장 규칙, 자리의 지금 모습과 오늘과 지금 때를 묻는 함수를 받음 (무리 데이터가 없는 자리는 비워 둠)
        /// <param name="data">무리 판 데이터</param>
        /// <param name="points">사는 자리</param>
        /// <param name="kinds">종마다 무리 데이터</param>
        /// <param name="prefab">공용 적 프리팹</param>
        /// <param name="field">현장 규칙</param>
        /// <param name="look">자리 id로 지금 모습을 묻는 함수</param>
        /// <param name="today">오늘이 며칠째인지 묻는 함수</param>
        /// <param name="part">지금 때를 묻는 함수</param>
        public HerdService(HerdEntry data, IReadOnlyList<SpawnPointView> points, IReadOnlyList<HerdSO> kinds, EnemyController prefab, FieldService field, Func<string, HabitatSpec> look, Func<int> today, Func<DayPart> part)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (kinds == null) throw new ArgumentNullException(nameof(kinds));
            _prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _look = look ?? throw new ArgumentNullException(nameof(look));
            _today = today ?? throw new ArgumentNullException(nameof(today));
            _part = part ?? throw new ArgumentNullException(nameof(part));
            foreach (SpawnPointView point in points)
            {
                // 이 자리에 사는 종의 무리 데이터
                HabitatSpec habitat = point != null ? look(point.Id) : default;
                HerdSO kind = null;
                foreach (HerdSO next in kinds)
                    if (habitat.IsKnown && next.Kind == habitat.Kind) kind = next;
                if (kind == null)
                {
                    Debug.LogWarning("[Field] 비었거나 생태계에 없는 사는 자리", point);
                    continue;
                }
                var herd = new Herd { Point = point, Data = kind, Reach = kind.FindReach() };
                _herds.Add(herd);
                _byId[point.Id] = herd;
            }
            _field.EnemyRegistered += OnEnemyRegistered;
            _field.Alarmed += OnAlarmed;
            _field.TrailFound += OnTrailFound;
        }
        #endregion

        #region Open - 파티 둘레의 무리와 시체를 바로 다 놓음. 무리는 지금 때에 있을 곳에 섬 (들어올 때, 파티가 옮겨졌을 때. 화면이 덮여 있는 동안)
        /// <param name="party">파티 자리</param>
        public void Open(Vector3 party)
        {
            _party = party;
            _wait = CheckSeconds;
            ResetVisits();
            Check();
            while (SendNext(true)) { }
            foreach (Herd herd in _herds)
                foreach (Squad squad in herd.Squads) Watch(herd, squad);
            while (PlaceNext()) { }
        }
        #endregion

        #region Step - 매 프레임: 0.25초마다 거리를 재서 가까운 자리는 조로 나누고 먼 조는 치움. 갈 곳을 정하는 것과 놓는 것은 한 프레임에 하나씩 (한꺼번에 하면 끊김). 던전 안이나 시험용 평지에 있으면 안 함
        /// <param name="party">파티 자리</param>
        /// <param name="dt">프레임 시간 (초)</param>
        public void Step(Vector3 party, float dt)
        {
            if (!FieldService.IsOutside(party)) return;
            if (HerdCalculator.FlatDistance(party, _party) > JumpDistance)
            {
                Open(party);
                return;
            }
            _party = party;
            // 긴 프레임이면 밀린 만큼 이어 셈 (시간이 안 밀리게)
            for (_wait -= dt; _wait <= 0f; _wait += CheckSeconds) Check();
            SendNext(false);
            PlaceNext();
        }
        #endregion

        #region IsOut - 그 자리의 무리가 하나라도 놓여 있거나, 파티를 찾아가는 중이거나, 파티가 그 자리 가까이 있는지 (날이 바뀌어도 눈앞에서 수가 안 변하게 생태계가 물음)
        /// <param name="id">자리 id</param>
        public bool IsOut(string id) => _byId.TryGetValue(id, out Herd herd) && herd.Left > 0 && (herd.Placed > 0 || IsVisiting(herd) || HerdCalculator.FlatDistance(herd.Point.transform.position, _party) <= herd.Sight);
        #endregion

        #region PositionOf - 사는 자리가 있는 곳 (차원문 둘레 자리는 차원문을 따라감. 모르는 자리면 null)
        /// <param name="id">자리 id</param>
        public Vector3? PositionOf(string id) => _byId.TryGetValue(id, out Herd herd) ? herd.Point.transform.position : null;
        #endregion

        #region Clear - 그 자리의 무리를 바로 치움 (던전을 깨서 정문 동굴이 빔)
        /// <param name="id">자리 id</param>
        public void Clear(string id)
        {
            if (_byId.TryGetValue(id, out Herd herd)) Forget(herd);
        }
        #endregion

        #region Check - 때가 바뀌었는지 보고, 자리마다 파티와의 거리를 재서 가까우면 조로 나누고 멀면 잊음. 안 놓은 조는 그동안 걸어가고, 놓은 조와 태어난 몬스터와 시체는 멀면 치움
        void Check()
        {
            WatchHour();
            foreach (Herd herd in _herds)
            {
                // 파티까지 거리
                float distance = HerdCalculator.FlatDistance(herd.Point.transform.position, _party);
                if (herd.IsMet)
                {
                    DropMissing(herd);
                    HideFar(herd);
                    foreach (Squad squad in herd.Squads) Pass(squad);
                    if (IsStale(herd, distance)) Forget(herd);
                }
                if (!herd.IsMet)
                {
                    // 그 자리의 지금 모습
                    HabitatSpec habitat = _look(herd.Point.Id);
                    if (distance <= herd.Data.SightOf(habitat) + herd.Reach) Meet(herd, habitat);
                }
                foreach (Squad squad in herd.Squads) Watch(herd, squad);
            }
            CheckFears();
            CheckHunts();
            CheckVisits();
            CheckCorpses();
        }
        #endregion

        #region DropMissing - 쓰러지지 않고 없어진 몬스터를 뺌 (퀸에게 합쳐진 슬라임)
        /// <param name="herd">무리</param>
        static void DropMissing(Herd herd)
        {
            foreach (Squad squad in herd.Squads)
            {
                // 없어진 것 (한 번에 하나씩 찾음)
                EnemyController missing;
                do
                {
                    missing = null;
                    foreach (EnemyController body in squad.Alive.Keys)
                        if (body == null) missing = body;
                } while (!ReferenceEquals(missing, null) && squad.Alive.Remove(missing));
            }
            herd.Born.RemoveAll(body => body == null);
        }
        #endregion

        #region HideFar - 다 멀어진 조와 멀어진 태어난 몬스터를 치움. 치운 조는 있던 곳에서 지도 위의 점으로 마저 걸어감
        /// <param name="herd">무리</param>
        void HideFar(Herd herd)
        {
            foreach (Squad squad in herd.Squads)
                if (squad.Alive.Count > 0 && IsFar(squad)) Hide(herd, squad);
            for (int i = herd.Born.Count - 1; i >= 0; i--)
            {
                if (!IsFar(herd.Born[i], herd.Sight)) continue;
                Remove(herd.Born[i]);
                herd.Born.RemoveAt(i);
            }
        }
        #endregion

        #region IsFar - 조가 다 파티에게서 멀고, 하던 일이 있는 것이 없는지
        /// <param name="squad">조</param>
        bool IsFar(Squad squad)
        {
            foreach (EnemyController body in squad.Alive.Keys)
                if (!IsFar(body, squad.Sight)) return false;
            return true;
        }
        #endregion

        #region IsFar - 나타나는 거리보다 조금 더 멀고, 싸우거나 사람을 잡고 있거나 금화를 나르고 있지 않은지
        /// <param name="body">몬스터</param>
        /// <param name="sight">나타나는 거리 (m)</param>
        bool IsFar(EnemyController body, float sight) => !body.IsBusy && HerdCalculator.FlatDistance(body.transform.position, _party) > sight * HideRatio;
        #endregion

        #region IsStale - 놓은 것도 파티를 찾아가는 조도 없고, 자리가 멀거나 (나가는 거리까지) 그사이 날이 바뀌었는데 자리에서 떨어져 있는지. 다시 가까이 가면 그때 사는 수로 새로 나눔
        /// <param name="herd">무리</param>
        /// <param name="distance">파티에서 자리까지 (m)</param>
        bool IsStale(Herd herd, float distance) =>
            herd.Placed == 0 && herd.Born.Count == 0 && !IsVisiting(herd) && (distance > (herd.Sight + herd.Reach) * HideRatio || (herd.Day != _today() && distance > herd.Sight));
        #endregion

        #region Hide - 조의 몸을 치움 (쓰러진 것이 아니라 죽음 알림은 없음). 하던 사냥은 그만두고, 남은 것은 다시 놓을 차례를 기다리며 마저 걸어감
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        void Hide(Herd herd, Squad squad)
        {
            Stop(squad);
            foreach (KeyValuePair<EnemyController, Member> pair in squad.Alive)
            {
                squad.At = pair.Key.transform.position;
                squad.Waiting.Add(pair.Value);
                Remove(pair.Key);
            }
            squad.Alive.Clear();
            squad.IsReady = false;
            FindRoute(herd, squad);
        }
        #endregion

        #region Forget - 무리를 다 치우고 조도 없앰. 다음에 가까이 가면 그때 사는 수만큼 다시 나눔
        /// <param name="herd">무리</param>
        void Forget(Herd herd)
        {
            foreach (Squad squad in herd.Squads)
            {
                Stop(squad);
                foreach (EnemyController body in squad.Alive.Keys) Remove(body);
            }
            foreach (EnemyController body in herd.Born) Remove(body);
            herd.Squads.Clear();
            herd.Born.Clear();
            herd.IsMet = false;
        }
        #endregion

        #region Remove - 몬스터 하나를 현장에서 뺌: 쫓기를 그만두게 하고 등록을 지움
        /// <param name="body">뺄 몬스터 (벌써 없어졌으면 무시)</param>
        void Remove(EnemyController body)
        {
            if (body == null) return;
            body.Died -= OnDied;
            if (body.Unit.IsAlive) body.GiveUp();
            _field.RemoveEnemy(body);
            Object.Destroy(body.gameObject);
        }
        #endregion

        #region OnDied - 하나가 쓰러짐: 시체를 적고, 우두머리였으면 알린 다음 무리가 흩어짐. 아니면 나와 있는 것이 사는 수보다 적어졌을 때 그 자리에서 하나 잡은 것으로 알림 (다른 종이 잡았으면 누가 잡았는지도). 나온 것을 다 잡았으면 그 자리는 빔 (합쳐져 없어진 슬라임까지). 짝을 갚는 종이 남았으면 적어 둠
        /// <param name="enemy">쓰러진 몬스터</param>
        void OnDied(EnemyController enemy)
        {
            enemy.Died -= OnDied;
            // 쓰러진 몬스터의 무리, 조에서 무엇이었는지
            Herd herd = _byId[enemy.SpawnKey];
            Member member = null;
            foreach (Squad squad in herd.Squads)
                if (squad.Alive.Remove(enemy, out member)) break;
            if (member == null) return;
            KeepCorpse(enemy, member.Role);
            DropMissing(herd);
            if (member.Role.IsLeader)
            {
                LeaderKilled?.Invoke(enemy.SpawnKey);
                Scatter(herd, enemy.transform.position);
                return;
            }
            // 그 자리에 사는 수, 잡은 수
            int count = _look(enemy.SpawnKey).Count;
            if (enemy.Attacker != null && enemy.Attacker.TryGetComponent(out EnemyController hunter))
            {
                if (count > herd.Left) Slain?.Invoke(enemy.SpawnKey, hunter.SpawnKey);
                return;
            }
            if (herd.Left == 0) _data.Grudges.Remove(enemy.SpawnKey);
            else if (herd.Data.Avenges) _data.Grudges.Add(enemy.SpawnKey);
            int kills = herd.Left == 0 ? count : Mathf.Min(1, count - herd.Left);
            for (int i = 0; i < kills; i++) Killed?.Invoke(enemy.SpawnKey);
        }
        #endregion

        #region Scatter - 우두머리를 잃은 무리에서 이제 여기 안 사는 만큼 흩어짐 (우두머리에게서 먼 것부터. 이제 사는 수에 안 셈). 달아날 줄 아는 종만 달아나고 나머지는 그대로 있음
        /// <param name="herd">우두머리를 잃은 무리</param>
        /// <param name="leader">우두머리가 쓰러진 곳</param>
        void Scatter(Herd herd, Vector3 leader)
        {
            // 남을 수보다 많은 만큼
            int extras = herd.Left - _look(herd.Point.Id).Count;
            for (int i = herd.Squads.Count - 1; i >= 0; i--)
                for (; extras > 0 && herd.Squads[i].Waiting.Count > 0; extras--) herd.Squads[i].Waiting.RemoveAt(herd.Squads[i].Waiting.Count - 1);
            for (; extras > 0; extras--)
            {
                // 우두머리에게서 가장 먼 것과 그 조, 그 거리
                EnemyController farthest = null;
                Squad home = null;
                float farthestDistance = -1f;
                foreach (Squad squad in herd.Squads)
                    foreach (EnemyController body in squad.Alive.Keys)
                    {
                        float distance = HerdCalculator.FlatDistance(body.transform.position, leader);
                        if (distance <= farthestDistance) continue;
                        farthest = body;
                        home = squad;
                        farthestDistance = distance;
                    }
                home.Alive.Remove(farthest);
                herd.Born.Add(farthest);
                if (farthest.TryGetComponent(out FleeGimmick flee)) flee.Scatter();
            }
        }
        #endregion
    }
}
