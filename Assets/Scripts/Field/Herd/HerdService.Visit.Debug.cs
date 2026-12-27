#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Mage
{
    // 디버그: 오늘 찾아온 무리와 오는 중인 조를 보여 주고, 바로 찾아오게 하거나 짝을 잃은 것으로 만듦
    public sealed partial class HerdService
    {
        #region DebugVisits - 오늘 찾아온 수 / 찾아올 수, 다음 무리까지, 싸움이 끝나고 흐른 시간, 오는 중인 조마다 자리 id와 파티까지 거리와 남은 시간, 짝을 잃은 자리
        [DebugControl("무리", "찾아오는 무리")]
        string DebugVisits => string.Format(CultureInfo.InvariantCulture, "오늘 {0}/{1} · 다음까지 {2:F0}초 · 싸움 뒤 {3:F0}초{4}{5}",
            _data.Visits, VisitQuota(), _visitWait, _calm,
            string.Concat(_herds.SelectMany(herd => herd.Squads.Where(squad => squad.Visit != null).Select(squad => string.Format(CultureInfo.InvariantCulture, " | {0} {1}조 {2:F0}m {3}",
                herd.Point.Id, squad.Number, HerdCalculator.FlatDistance(PlaceOf(squad), _party), squad.Visit.IsMet ? "만남" : string.Format(CultureInfo.InvariantCulture, "{0:F0}초", squad.Visit.Left))))),
            _data.Grudges.Count > 0 ? " | 짝 잃음: " + string.Join(", ", _data.Grudges) : string.Empty);
        #endregion

        #region DebugVisitors - 지금 파티를 찾아가는 조마다 자리 id (시험이 씀)
        public IEnumerable<string> DebugVisitors => _herds.SelectMany(herd => herd.Squads.Where(squad => squad.Visit != null).Select(_ => herd.Point.Id));
        #endregion

        #region DebugVisit - 파티를 찾아갈 줄 아는 가장 가까운 조를 바로 보냄 (거리와 때와 오늘 수는 안 봄)
        [DebugControl("무리", "가까운 무리가 지금 찾아오게")]
        string DebugVisit()
        {
            // 찾아갈 수 있는 조 (가까운 차례)
            (Herd herd, Squad squad)[] visitors = _herds.Where(herd => !IsWanted(herd.Point.Id)).SelectMany(herd => herd.Squads.Select(squad => (herd, squad)))
                .Where(pair => CanVisit(pair.squad) && Enum.GetValues(typeof(DayPart)).Cast<DayPart>().Any(part => pair.squad.Duty.At(part, false).Visit > 0f))
                .OrderBy(pair => HerdCalculator.FlatDistance(PlaceOf(pair.squad), _party)).ToArray();
            if (visitors.Length == 0) return "찾아올 무리가 없음";
            // 보낼 조
            (Herd home, Squad visitor) = visitors[0];
            BeginVisit(home, visitor, true);
            return string.Format(CultureInfo.InvariantCulture, "{0}에 사는 {1} {2}마리가 {3:F0}m 밖에서 옴", home.Point.Id, home.Data.Kind, visitor.Alive.Count + visitor.Waiting.Count, HerdCalculator.FlatDistance(PlaceOf(visitor), _party));
        }
        #endregion

        #region DebugGrudge - 짝을 갚는 종 가운데 가장 가까운 무리를 짝을 잃은 것으로 침 (밤에 찾아옴)
        [DebugControl("무리", "가까운 아울베어가 짝을 잃은 것으로")]
        string DebugGrudge()
        {
            Herd herd = _herds.Where(next => next.Data.Avenges && _look(next.Point.Id).Count > 0).OrderBy(next => HerdCalculator.FlatDistance(next.Point.transform.position, _party)).FirstOrDefault();
            if (herd == null) return "사는 아울베어가 없음";
            _data.Grudges.Add(herd.Point.Id);
            foreach (Squad squad in herd.Squads) squad.VisitDay = 0;
            return string.Format(CultureInfo.InvariantCulture, "{0}이 밤에 찾아옴 ({1:F0}m)", herd.Point.Id, HerdCalculator.FlatDistance(herd.Point.transform.position, _party));
        }
        #endregion
    }
}
#endif
