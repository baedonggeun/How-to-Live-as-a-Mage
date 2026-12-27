#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Mage
{
    // 디버그: 눈앞의 사냥과 다툼을 보여 주고, 멀리 사는 종을 옆으로 데려와 바로 시킴
    public sealed partial class HerdService
    {
        /// <summary>데려온 조가 서는 거리 (m)</summary>
        const float DebugBringNear = 25f;
        const float DebugBringFar = 40f;

        #region DebugHunts - 지금 사냥하거나 다투는 조: 자리 id와 조 번호, 단계, 남은 시간, 상대의 자리 id
        [DebugControl("무리", "사냥과 다툼")]
        string DebugHunts
        {
            get
            {
                string[] hunts = _herds.SelectMany(herd => herd.Squads.Where(squad => squad.Hunt != null).Select(squad => string.Format(CultureInfo.InvariantCulture, "{0} {1}조 {2} {3:F0}초{4}",
                    herd.Point.Id, squad.Number, DebugStage(squad.Hunt.Stage), squad.Hunt.Left, squad.Hunt.Quarry != null ? " → " + squad.Hunt.Quarry.SpawnKey : string.Empty))).ToArray();
                return hunts.Length > 0 ? string.Join(" | ", hunts) : "-";
            }
        }
        #endregion

        #region DebugStage - 사냥이나 다툼의 단계 이름
        /// <param name="stage">단계</param>
        static string DebugStage(HuntStage stage) => stage switch
        {
            HuntStage.Chase => "쫓기",
            HuntStage.Eat => "먹기",
            HuntStage.Yield => "물러나 기다리기",
            HuntStage.Haul => "둥지로 가져가기",
            _ => "다투기",
        };
        #endregion

        #region DebugHunt - 나와 있는 가장 가까운 사냥감 옆으로, 그것을 잡아먹는 가장 가까운 무리를 데려옴 (때와 오늘 먹었는지는 안 봄)
        [DebugControl("무리", "가까운 사냥감 옆으로 사냥꾼 데려오기")]
        string DebugHunt()
        {
            foreach (Herd prey in DebugPlaced())
                if (DebugNearby(prey).FirstOrDefault(herd => CanHunt(herd.Point.Id, prey.Point.Id)) is { } hunter) return DebugBring(hunter, DebugSpot(prey));
            return "나와 있는 사냥감이 없음";
        }
        #endregion

        #region DebugFeud - 많이 모인 고블린 가운데 나와 있는 가장 가까운 무리 옆으로, 다투는 가장 가까운 늑대를 데려옴
        [DebugControl("무리", "가까운 고블린 옆으로 다투는 늑대 데려오기")]
        string DebugFeud()
        {
            foreach (Herd other in DebugPlaced())
                if (DebugNearby(other).FirstOrDefault(herd => IsRival(herd, other)) is { } rival) return DebugBring(rival, DebugSpot(other), true);
            return "나와 있는 무리 가운데 늑대와 다툴 만큼 모인 고블린이 없음";
        }
        #endregion

        #region DebugScavenge - 놓인 시체 가운데 가장 가까운 것 옆으로 아울베어를 데려옴
        [DebugControl("무리", "가까운 시체 옆으로 아울베어 데려오기")]
        string DebugScavenge()
        {
            foreach (CorpseEntry corpse in _bodies.Keys.OrderBy(next => HerdCalculator.FlatDistance(next.At, _party)))
                if (_herds.Where(herd => herd.Data.Scavenges && _look(herd.Point.Id).Count > 0 && IsFood(herd, corpse)).OrderBy(herd => HerdCalculator.FlatDistance(herd.Point.transform.position, corpse.At)).FirstOrDefault() is { } eater) return DebugBring(eater, corpse.At, true);
            return "놓인 시체가 없음";
        }
        #endregion

        #region DebugHaul - 놓인 시체 가운데 가장 가까운 것 옆으로, 그것을 둥지로 가져갈 만큼 큰 하피를 데려옴
        [DebugControl("무리", "가까운 시체 옆으로 하피 데려오기")]
        string DebugHaul()
        {
            foreach (CorpseEntry corpse in _bodies.Keys.OrderBy(next => HerdCalculator.FlatDistance(next.At, _party)))
                if (_herds.Where(herd => herd.Data.Hoards && _look(herd.Point.Id).Count > 0 && IsFood(herd, corpse)).OrderBy(herd => HerdCalculator.FlatDistance(herd.Point.transform.position, corpse.At)).FirstOrDefault() is { } hoarder) return DebugBring(hoarder, corpse.At, true);
            return "놓인 시체 가운데 하피가 들 만한 것이 없음";
        }
        #endregion

        #region DebugBring - 그 무리에서 사냥하러 나가는 조를 그 곳 옆에 바로 놓고, 오늘 먹거나 다툰 것을 잊게 함
        /// <param name="herd">데려올 무리</param>
        /// <param name="to">그 곳</param>
        /// <param name="walks">놓은 데에서 그 곳까지 걸어가게 할지 (아니면 놓은 데가 있을 곳)</param>
        string DebugBring(Herd herd, Vector3 to, bool walks = false)
        {
            if (!herd.IsMet) Meet(herd, _look(herd.Point.Id));
            foreach (Squad squad in herd.Squads)
            {
                // 사냥하러 나가는 때에 하는 일
                HauntEntry haunt = squad.Duty == null ? null : Enum.GetValues(typeof(DayPart)).Cast<DayPart>().Select(part => squad.Duty.At(part, false)).FirstOrDefault(next => next.Has(HauntHabit.Hunts));
                if (haunt == null) continue;
                // 파티 쪽에서 본 방향
                float angle = GimmickCalculator.AngleOf(_party - to);
                if (!FindRound(Footing(to), ref angle, 1, DebugBringNear, DebugBringFar, false, out Vector3 spot)) return "그 옆에 설 땅이 없음";
                Hide(herd, squad);
                squad.Haunt = haunt;
                squad.Mate = null;
                squad.Pace = haunt.Pace;
                squad.At = spot;
                squad.Goal = walks ? Footing(to) : spot;
                FindRoute(herd, squad);
                squad.Stay = squad.HuntRest = 0f;
                squad.FedDay = squad.FeudDay = 0;
                squad.IsDue = false;
                squad.IsReady = true;
                while (PlaceNext()) { }
                return string.Format(CultureInfo.InvariantCulture, "{0}에 사는 {1} {2}마리를 {3:F0}m 앞에 데려옴", herd.Point.Id, herd.Data.Kind, squad.Alive.Count, HerdCalculator.FlatDistance(spot, _party));
            }
            return herd.Point.Id + "에 사냥하러 나가는 조가 없음";
        }
        #endregion

        #region DebugPlaced - 놓인 몬스터가 있는 무리 (파티에서 가까운 차례)
        IEnumerable<Herd> DebugPlaced() => _herds.Where(herd => herd.Placed > 0).OrderBy(herd => HerdCalculator.FlatDistance(DebugSpot(herd), _party)).ToArray();
        #endregion

        #region DebugNearby - 누가 사는 다른 무리 (그 무리에서 가까운 차례)
        /// <param name="herd">무리</param>
        IEnumerable<Herd> DebugNearby(Herd herd) => _herds.Where(other => other != herd && _look(other.Point.Id).Count > 0).OrderBy(other => HerdCalculator.FlatDistance(other.Point.transform.position, herd.Point.transform.position));
        #endregion

        #region DebugSpot - 그 무리에서 놓인 조 가운데 파티에 가장 가까운 조가 있는 곳
        /// <param name="herd">놓인 몬스터가 있는 무리</param>
        Vector3 DebugSpot(Herd herd) => herd.Squads.Where(squad => squad.Alive.Count > 0).Select(PlaceOf).OrderBy(at => HerdCalculator.FlatDistance(at, _party)).First();
        #endregion
    }
}
#endif
