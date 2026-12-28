#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>전초기지 밖 무리 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 나와 있는 무리와 가장 가까운 무리와 그 조들 값 줄, 가까운 무리나 우두머리 쓰러뜨리기, 지금 사는 수로 다시 놓기, 차례로 가 볼 자리와 조 (숲 상태가 씀)</summary>
    public sealed partial class HerdService
    {
        /// <summary>마지막으로 가 본 자리 번호, 조 번호</summary>
        int _debugNext = -1;
        int _debugSquad = -1;

        #region DebugStatus - 나와 있는 무리와 산 몬스터 수, 싸우다가 태어난 수, 놓인 시체와 적어 둔 시체 수
        [DebugControl("무리", "나와 있는 무리")]
        string DebugStatus => string.Format(CultureInfo.InvariantCulture, "무리 {0} · 산 것 {1} (+ 태어난 것 {2}) · 시체 {3}/{4}",
            _herds.Count(herd => herd.Placed > 0), _herds.Sum(herd => herd.Placed), _herds.Sum(herd => herd.Born.Count), _bodies.Count, _data.Corpses.Count);
        #endregion

        #region DebugNearest - 누가 사는 가장 가까운 자리: 자리 id, 종, 나와 있는 수 / 사는 수, 거리, 나와 있는 몬스터마다 몇 마리와 몇 조
        [DebugControl("무리", "가장 가까운 무리")]
        string DebugNearest
        {
            get
            {
                Herd herd = DebugNearestHerd();
                return herd == null ? "-" : string.Format(CultureInfo.InvariantCulture, "{0} {1} · 나온 것 {2} / 사는 것 {3} ({4:F0}m) · {5} · {6}조",
                    herd.Point.Id, herd.Data.Kind, herd.Placed, _look(herd.Point.Id).Count, HerdCalculator.FlatDistance(herd.Point.transform.position, _party),
                    string.Join(" ", DebugBodies(herd).GroupBy(pair => pair.Value.Role.Monster.name).Select(group => string.Format(CultureInfo.InvariantCulture, "{0} {1}", group.Key, group.Count()))),
                    herd.Squads.Count);
            }
        }
        #endregion

        #region DebugSquads - 가장 가까운 무리의 조마다: 나온 수 / 남은 수, 사는 자리에서 지금 있는 곳과 갈 곳까지 거리, 거기서 하는 일
        [DebugControl("무리", "가까운 무리의 조")]
        string DebugSquads
        {
            get
            {
                Herd herd = DebugNearestHerd();
                return herd == null ? "-" : string.Join(" | ", herd.Squads.Select(squad => string.Format(CultureInfo.InvariantCulture, "{0}조 {1}/{2} {3:F0}m → {4:F0}m {5}",
                    squad.Number, squad.Alive.Count, squad.Alive.Count + squad.Waiting.Count,
                    HerdCalculator.FlatDistance(herd.Point.transform.position, PlaceOf(squad)), HerdCalculator.FlatDistance(herd.Point.transform.position, squad.Goal), DebugDoing(squad))));
            }
        }
        #endregion

        #region DebugKillOne - 가장 가까운 무리에서 하나 쓰러뜨림 (실제 피해 경로)
        [DebugControl("무리", "가까운 무리에서 하나 쓰러뜨리기")]
        string DebugKillOne()
        {
            Herd herd = DebugNearestHerd();
            if (herd == null) return "사는 무리 없음";
            DebugKill(herd.Point.Id);
            return string.Format(CultureInfo.InvariantCulture, "{0}에 {1}마리 남음", herd.Point.Id, _look(herd.Point.Id).Count);
        }
        #endregion

        #region DebugKillLeader - 가장 가까운 무리의 우두머리를 쓰러뜨림 (실제 피해 경로)
        [DebugControl("무리", "가까운 무리의 우두머리 쓰러뜨리기")]
        string DebugKillLeader()
        {
            Herd herd = DebugNearestHerd();
            // 나와 있는 우두머리 (없으면 null)
            EnemyController leader = herd == null ? null : DebugBodies(herd).FirstOrDefault(pair => pair.Value.Role.IsLeader).Key;
            if (leader == null) return "가까운 무리에 우두머리 없음";
            leader.Unit.TakeDamage(float.MaxValue, null);
            return string.Format(CultureInfo.InvariantCulture, "{0}에 {1}마리 남음, 흩어진 것 {2}", herd.Point.Id, _look(herd.Point.Id).Count, herd.Born.Count);
        }
        #endregion

        #region DebugKillAll - 가장 가까운 무리를 다 쓰러뜨림
        [DebugControl("무리", "가까운 무리 다 쓰러뜨리기")]
        string DebugKillAll()
        {
            Herd herd = DebugNearestHerd();
            if (herd == null) return "사는 무리 없음";
            while (_look(herd.Point.Id).Count > 0) DebugKill(herd.Point.Id);
            return herd.Point.Id + "이 비었음";
        }
        #endregion

        #region DebugPlaceAgain - 나와 있는 무리를 다 치우고 지금 사는 수로 다시 놓음 (날짜를 건너뛴 다음에)
        [DebugControl("무리", "지금 사는 수로 다시 놓기")]
        string DebugPlaceAgain()
        {
            DebugHide();
            Open(_party);
            return DebugStatus;
        }
        #endregion

        #region DebugHide - 나와 있는 무리를 다 치움
        public void DebugHide() => _herds.ForEach(Forget);
        #endregion

        #region DebugKill - 그 자리에서 하나 쓰러뜨림 (우두머리는 맨 나중. 안 나와 있으면 사는 수만 줄게 알림)
        /// <param name="id">자리 id</param>
        public void DebugKill(string id)
        {
            // 나와 있는 하나 (없으면 null)
            EnemyController body = _byId.TryGetValue(id, out Herd herd) ? DebugBodies(herd).OrderBy(pair => pair.Value.Role.IsLeader).FirstOrDefault().Key : null;
            if (body != null) body.Unit.TakeDamage(float.MaxValue, null);
            else Killed?.Invoke(id);
        }
        #endregion

        #region DebugLayCorpse - 그 자리에 며칠 지난 사슴 시체를 놓음 (까마귀가 모이는 것을 볼 때. 숲 상태가 씀)
        /// <param name="at">놓을 자리</param>
        /// <param name="days">쓰러진 지 지난 날</param>
        public void DebugLayCorpse(Vector3 at, int days) =>
            _data.Corpses.Add(new CorpseEntry(FindRest(_herds.Find(herd => herd.Data.Kind == HerdKind.Deer).Data), _today() - days, FieldService.Sample(at)));
        #endregion

        #region DebugNext - 누를 때마다 누가 사는 다음 자리 (없으면 null)
        public SpawnPointView DebugNext()
        {
            for (int i = 0; i < _herds.Count; i++)
            {
                _debugNext = (_debugNext + 1) % _herds.Count;
                if (_look(_herds[_debugNext].Point.Id).Count > 0) return _herds[_debugNext].Point;
            }
            return null;
        }
        #endregion

        #region DebugNextSquad - 누를 때마다 가장 가까운 무리의 다음 조가 지금 있는 곳과 조 번호 (무리가 없으면 null)
        public (Vector3 at, int number)? DebugNextSquad()
        {
            Herd herd = DebugNearestHerd();
            if (herd == null || herd.Squads.Count == 0) return null;
            _debugSquad = (_debugSquad + 1) % herd.Squads.Count;
            return (PlaceOf(herd.Squads[_debugSquad]), _debugSquad);
        }
        #endregion

        #region DebugPlace - 그 무리의 첫 조가 지금 있는 곳 (안 놓였으면 지도 위의 점. 조로 안 나눴으면 null)
        /// <param name="id">자리 id</param>
        public Vector3? DebugPlace(string id) => _byId.TryGetValue(id, out Herd herd) && herd.Squads.Count > 0 ? PlaceOf(herd.Squads[0]) : null;
        #endregion

        #region DebugPoint - 그 id의 자리 (없으면 null)
        /// <param name="id">자리 id</param>
        public SpawnPointView DebugPoint(string id) => _byId.TryGetValue(id, out Herd herd) ? herd.Point : null;
        #endregion

        #region DebugDoing - 조가 지금 하는 일 이름: 고른 꾀, 파티를 찾아가는 중, 아니면 때에 맡은 일
        /// <param name="squad">조</param>
        static string DebugDoing(Squad squad) => squad.Alive.Keys.FirstOrDefault(body => body != null && body.Scheme != WildScheme.None) is { } schemer
            ? schemer.Scheme switch { WildScheme.Tail => "뒤밟기", WildScheme.Ambush => "숨기", _ => "습격" }
            : squad.Visit != null ? "찾아가기" : DebugHabits(squad.Haunt);
        #endregion

        #region DebugHabits - 조가 때에 맡은 일 이름
        /// <param name="haunt">지금 있을 곳과 하는 일 (없으면 null)</param>
        static string DebugHabits(HauntEntry haunt) => haunt == null ? "그대로" : haunt.Has(HauntHabit.Gathers) ? "모닥불" : haunt.Has(HauntHabit.Rests) ? "쉬기" : haunt.Has(HauntHabit.Follows) ? "따라가기" : haunt.Has(HauntHabit.Surfaces) ? "땅 위" : haunt.Has(HauntHabit.Hunts) ? "사냥" : "돌아다니기";
        #endregion

        #region DebugBodies - 그 무리에서 놓인 산 몬스터
        /// <param name="herd">무리</param>
        static IEnumerable<KeyValuePair<EnemyController, Member>> DebugBodies(Herd herd) => herd.Squads.SelectMany(squad => squad.Alive).Where(pair => pair.Key != null);
        #endregion

        #region DebugNearestHerd - 누가 사는 자리 가운데 파티에서 가장 가까운 무리 (없으면 null)
        Herd DebugNearestHerd() => _herds.Where(herd => _look(herd.Point.Id).Count > 0).OrderBy(herd => HerdCalculator.FlatDistance(herd.Point.transform.position, _party)).FirstOrDefault();
        #endregion
    }
}
#endif
