#if UNITY_EDITOR
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>전초기지 밖 무리 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 나와 있는 무리와 가장 가까운 무리 값 줄, 가까운 무리나 우두머리 쓰러뜨리기, 지금 사는 수로 다시 놓기, 차례로 가 볼 자리 (숲 상태가 씀)</summary>
    public sealed partial class HerdService
    {
        /// <summary>마지막으로 가 본 자리 번호</summary>
        int _debugNext = -1;

        #region DebugStatus - 나와 있는 무리와 산 몬스터 수, 싸우다가 태어난 수, 놓인 시체와 적어 둔 시체 수
        [DebugControl("무리", "나와 있는 무리")]
        string DebugStatus => string.Format(CultureInfo.InvariantCulture, "무리 {0} · 산 것 {1} (+ 태어난 것 {2}) · 시체 {3}/{4}",
            _herds.Count(herd => herd.Left > 0), _herds.Sum(herd => herd.Alive.Count), _herds.Sum(herd => herd.Born.Count), _bodies.Count, _data.Corpses.Count);
        #endregion

        #region DebugNearest - 누가 사는 가장 가까운 자리: 자리 id, 종, 나와 있는 수 / 사는 수, 거리, 나와 있는 몬스터마다 몇 마리와 몇 조
        [DebugControl("무리", "가장 가까운 무리")]
        string DebugNearest
        {
            get
            {
                Herd herd = DebugNearestHerd();
                return herd == null ? "-" : string.Format(CultureInfo.InvariantCulture, "{0} {1} · 나온 것 {2} / 사는 것 {3} ({4:F0}m) · {5} · {6}조",
                    herd.Point.Id, herd.Data.Kind, herd.Alive.Count, _look(herd.Point.Id).Count, HerdCalculator.FlatDistance(herd.Point.transform.position, _party),
                    string.Join(" ", herd.Alive.Values.GroupBy(role => role.Monster.name).Select(group => string.Format(CultureInfo.InvariantCulture, "{0} {1}", group.Key, group.Count()))),
                    herd.Alive.Keys.Where(body => body != null).Select(body => body.Pack).Distinct().Count());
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
            EnemyController leader = herd?.Alive.FirstOrDefault(pair => pair.Key != null && pair.Value.IsLeader).Key;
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
        public void DebugHide() => _herds.ForEach(Hide);
        #endregion

        #region DebugKill - 그 자리에서 하나 쓰러뜨림 (우두머리는 맨 나중. 안 나와 있으면 사는 수만 줄게 알림)
        /// <param name="id">자리 id</param>
        public void DebugKill(string id)
        {
            // 나와 있는 하나 (없으면 null)
            EnemyController body = _byId.TryGetValue(id, out Herd herd) ? herd.Alive.Where(pair => pair.Key != null).OrderBy(pair => pair.Value.IsLeader).FirstOrDefault().Key : null;
            if (body != null) body.Unit.TakeDamage(float.MaxValue, null);
            else Killed?.Invoke(id);
        }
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

        #region DebugPoint - 그 id의 자리 (없으면 null)
        /// <param name="id">자리 id</param>
        public SpawnPointView DebugPoint(string id) => _byId.TryGetValue(id, out Herd herd) ? herd.Point : null;
        #endregion

        #region DebugNearestHerd - 누가 사는 자리 가운데 파티에서 가장 가까운 무리 (없으면 null)
        Herd DebugNearestHerd() => _herds.Where(herd => _look(herd.Point.Id).Count > 0).OrderBy(herd => HerdCalculator.FlatDistance(herd.Point.transform.position, _party)).FirstOrDefault();
        #endregion
    }
}
#endif
