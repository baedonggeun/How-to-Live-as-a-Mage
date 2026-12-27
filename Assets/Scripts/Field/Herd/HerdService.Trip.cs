using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Mage
{
    // 사냥하러 가는 곳: 사냥하는 때가 되면 자기 둘레를 도는 대신, 시체를 먹는 종은 시체가 있는 데로, 다투는 종이 가까이 살면 가끔 그 조가 나와 있는 데로, 나머지는 사냥감이 사는 데로 감 (여러 곳이면 파티에게 가까운 데부터. 그래야 눈에 보임)
    public sealed partial class HerdService
    {
        /// <summary>사냥감이 있는 데에서 이만큼 떨어진 곳까지 가서 노림 (m. 사냥감이 알아채는 거리보다 멂)</summary>
        const float TripNear = 45f;
        const float TripFar = 65f;

        /// <summary>다투는 종의 조가 있는 데에서 이만큼 떨어진 곳까지 감 (m)</summary>
        const float FeudNear = 15f;
        const float FeudFar = 25f;

        /// <summary>사냥감이 사는 데를 이만큼까지 찾아봄 (걸어서 못 가면 다음 데)</summary>
        const int TripTries = 3;

        /// <summary>그날 다투는 종에게 갈 확률 (하루 셈에서 둘이 붙을 확률과 같음)</summary>
        const float FeudChance = 0.2f;

        /// <summary>이미 찾아본 무리 (다시 씀)</summary>
        readonly List<Herd> _tried = new();

        /// <summary>첫 자리의 무리가 둘째 자리의 무리를 잡아먹을 수 있는지 묻는 함수 (상태가 생태계에 이음)</summary>
        public System.Func<string, string, bool> CanHunt { get; set; } = (_, _) => false;

        #region FindTrip - 조가 사냥하러 갈 곳. 사냥하는 때가 아니거나, 오늘 벌써 먹었거나, 받은 의뢰가 잡으라는 무리거나, 갈 데가 없으면 null
        /// <param name="herd">무리</param>
        /// <param name="squad">조 (지금 때에 하는 일은 정한 뒤)</param>
        Vector3? FindTrip(Herd herd, Squad squad)
        {
            if (!squad.Haunt.Has(HauntHabit.Hunts) || squad.FedDay == _today() || IsWanted(herd.Point.Id)) return null;
            // 조가 지금 있는 곳
            Vector3 from = Footing(PlaceOf(squad));
            return FindCarrion(herd, from) ?? (squad.IsFeuding ? FindFeud(herd, from) : null) ?? FindGame(herd, from);
        }
        #endregion

        #region FindCarrion - 시체를 먹거나 둥지로 가져가는 종이 갈 시체: 아직 안 먹은 것 가운데 갈 수 있는 가장 가까운 것 (제 종의 시체는 안 건드림). 없으면 null
        /// <param name="herd">무리</param>
        /// <param name="from">조가 지금 있는 곳</param>
        Vector3? FindCarrion(Herd herd, Vector3 from)
        {
            if (!herd.Data.Scavenges && !herd.Data.Hoards) return null;
            // 가장 가까운 시체와 거리
            CorpseEntry best = null;
            float bestDistance = herd.Data.HuntReach;
            foreach (CorpseEntry corpse in _data.Corpses)
            {
                float distance = HerdCalculator.FlatDistance(corpse.At, from);
                if (distance > bestDistance || !IsFood(herd, corpse) || IsGone(corpse)) continue;
                best = corpse;
                bestDistance = distance;
            }
            if (best == null) return null;
            // 시체 옆의 걸을 수 있는 땅
            Vector3 at = Footing(best.At);
            return herd.Data.Flies || CanWalk(from, at) ? at : null;
        }
        #endregion

        #region IsFood - 그 무리가 먹거나 가져갈 시체인지 (다른 종이고, 아직 안 먹었음. 가져가는 종이면 제 몸보다 안 큼)
        /// <param name="herd">무리</param>
        /// <param name="corpse">시체</param>
        static bool IsFood(Herd herd, CorpseEntry corpse)
        {
            if (corpse.IsEaten || (herd.Data.Hoards && corpse.Role.Monster.Size > herd.Data.Roles[0].Monster.Size)) return false;
            foreach (HerdRoleEntry role in herd.Data.Roles)
                if (role == corpse.Role) return false;
            return true;
        }
        #endregion

        #region FindFeud - 다투는 종의 조가 밖에 나와 있는 데. 없으면 null
        /// <param name="herd">무리</param>
        /// <param name="from">조가 지금 있는 곳</param>
        Vector3? FindFeud(Herd herd, Vector3 from)
        {
            foreach (Herd other in _herds)
            {
                if (!IsRival(herd, other)) continue;
                foreach (Squad foe in other.Squads)
                    if (foe.Goal != foe.Camp && HerdCalculator.FlatDistance(foe.Goal, herd.Point.transform.position) <= herd.Data.HuntReach && FindSpot(from, foe.Goal, FeudNear, FeudFar) is { } spot) return spot;
            }
            return null;
        }
        #endregion

        #region IsRival - 두 무리가 만나면 싸우는지: 다투는 종이고, 저쪽이 겁내지 않을 만큼 모여 있고, 둘 다 받은 의뢰가 잡으라는 무리가 아님
        /// <param name="herd">무리</param>
        /// <param name="other">다른 무리</param>
        bool IsRival(Herd herd, Herd other) => herd.Data.IsRival(other.Data.Kind) && IsBrave(other) && !IsWanted(herd.Point.Id) && !IsWanted(other.Point.Id);
        #endregion

        #region FindGame - 사냥감이 사는 데 옆의 숨어서 노릴 자리: 갈 수 있는 거리 안에서 파티에게 가까운 무리부터 봄. 없으면 null
        /// <param name="herd">무리</param>
        /// <param name="from">조가 지금 있는 곳</param>
        Vector3? FindGame(Herd herd, Vector3 from)
        {
            _tried.Clear();
            while (_tried.Count < TripTries)
            {
                // 아직 안 본 사냥감 무리 가운데 파티에게 가장 가까운 것과 거리
                Herd best = null;
                float bestDistance = float.MaxValue;
                foreach (Herd other in _herds)
                {
                    float distance = HerdCalculator.FlatDistance(other.Point.transform.position, _party);
                    if (distance >= bestDistance || _tried.Contains(other) || HerdCalculator.FlatDistance(other.Point.transform.position, herd.Point.transform.position) > herd.Data.HuntReach || !CanHunt(herd.Point.Id, other.Point.Id)) continue;
                    best = other;
                    bestDistance = distance;
                }
                if (best == null) return null;
                _tried.Add(best);
                if (FindSpot(from, best.Squads.Count > 0 ? PlaceOf(best.Squads[0]) : best.Point.transform.position, TripNear, TripFar) is { } spot) return spot;
            }
            return null;
        }
        #endregion

        #region FindSpot - 노리는 데에서 그만큼 떨어진, 걸어갈 수 있는 자리 (오던 쪽부터 봄). 노리는 데까지 걸어서 못 가면 null
        /// <param name="from">조가 지금 있는 곳</param>
        /// <param name="target">노리는 데</param>
        /// <param name="near">떨어질 가장 가까운 거리 (m)</param>
        /// <param name="far">떨어질 가장 먼 거리 (m)</param>
        Vector3? FindSpot(Vector3 from, Vector3 target, float near, float far)
        {
            target = Footing(target);
            if (!CanWalk(from, target)) return null;
            // 노리는 데에서 조가 오는 쪽 (도)
            float angle = GimmickCalculator.AngleOf(from - target);
            return FindRound(target, ref angle, 1, near, far, false, out Vector3 spot) ? spot : null;
        }
        #endregion

        #region Footing - 그 자리의 걸을 수 있는 땅 (지도 위의 점으로 걷는 조는 높이를 모름). 못 찾으면 그 자리
        /// <param name="at">자리</param>
        static Vector3 Footing(Vector3 at) => Footing(at, at);
        #endregion

        #region Footing - 그 자리의 걸을 수 있는 땅. 못 찾으면 대신할 곳
        /// <param name="at">자리</param>
        /// <param name="fallback">못 찾았을 때 쓸 곳</param>
        static Vector3 Footing(Vector3 at, Vector3 fallback) => NavMesh.SamplePosition(FieldService.GroundAt(at), out NavMeshHit hit, AppearReach, NavMesh.AllAreas) ? hit.position : fallback;
        #endregion

        #region PlaceOf - 조가 지금 있는 곳 (놓였으면 첫 몬스터 자리)
        /// <param name="squad">조</param>
        static Vector3 PlaceOf(Squad squad)
        {
            foreach (EnemyController body in squad.Alive.Keys)
                if (body != null) return body.transform.position;
            return squad.At;
        }
        #endregion
    }
}
