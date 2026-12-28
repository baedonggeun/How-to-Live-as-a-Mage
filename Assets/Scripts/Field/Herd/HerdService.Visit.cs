using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Mage
{
    // 찾아오는 무리 (0.25초마다): 육식 동물과 몬스터의 조 하나가 파티를 찾아가 덤빔. 하루에 지역 번호만큼이고, 고블린이나 오크가 차지한 땅에서는 하나 더. 싸움이 끝나고 1분은 안 보냄.
    // 하루 수에 안 세고 따로 찾아가는 것: 굴이나 야영지에 알려져 불려 온 조, 하나만 잡혀서 남은 짝 (밤에)
    public sealed partial class HerdService
    {
        /// <summary>싸움이 끝나고 다음 무리를 보내기까지 (초)</summary>
        const float CalmSeconds = 60f;

        /// <summary>보낼 조가 없었거나 오늘 수를 채웠으면 다시 볼 때까지 (초)</summary>
        const float VisitRetry = 15f;

        /// <summary>하루를 고르게 나눈 간격에 곱하는 수 (언제 올지 모르게)</summary>
        const float VisitGapMin = 0.7f;
        const float VisitGapMax = 1.3f;

        /// <summary>이보다 가까이 있던 조는 안 보냄 (m. 찾아오는 것이 아니라 맞닥뜨리는 것)</summary>
        const float VisitNear = 60f;

        /// <summary>찾아가다가 그만두는 시간 (초). 이 안에 못 만날 조는 안 보냄</summary>
        const float VisitSeconds = 200f;

        /// <summary>찾아갈 때의 빠르기 (제 속도 대비. 걷는 파티를 따라잡을 만큼)</summary>
        const float VisitPace = 1.25f;

        /// <summary>파티를 따라 쪽을 고치는 간격 (초. 안 놓인 조는 길을 통째로 다시 구하니 드물게)</summary>
        const float AimSeconds = 3f;
        const float AimSecondsUnseen = 8f;

        /// <summary>파티가 가는 쪽을 이만큼까지 앞서 봄 (초. 더 멀리 보면 파티가 돌아섰을 때 빗나감)</summary>
        const float VisitLead = 30f;

        /// <summary>파티가 가는 빠르기를 고르게 하는 시간 (초)</summary>
        const float DriftSeconds = 3f;

        /// <summary>찾아오는 조가 파티에게서 이만큼 안으로 오면 알림 (m, 임시. 그쪽에서 새 떼가 날아오름)</summary>
        const float NearDistance = 70f;

        /// <summary>길이 파티에게서 이보다 먼 데서 끊기면 못 가는 것으로 침 (m. 바위 위에 선 파티에게는 바로 곁까지 감)</summary>
        const float MeetReach = 20f;

        /// <summary>조 하나가 파티를 찾아가는 일</summary>
        sealed class Visit
        {
            /// <summary>그만두기까지 (초)</summary>
            public float Left;

            /// <summary>쪽을 다시 고치기까지 (초)</summary>
            public float Aim;

            /// <summary>오늘 찾아온 무리로 세는지 (불려 왔거나 짝을 갚으러 온 것은 안 셈)</summary>
            public bool Counts;

            /// <summary>파티를 알아챘는지 (싸움이 끝나면 돌아감)</summary>
            public bool IsMet;

            /// <summary>가까이 왔다고 알렸는지 (같이 다니는 조는 앞 조가 알림)</summary>
            public bool IsNear;
        }

        /// <summary>길이 없어 못 보낸 조 (다시 씀)</summary>
        readonly List<Squad> _refused = new();

        /// <summary>파티가 가는 빠르기와 방향 (m/s), 바로 앞에 본 파티 자리</summary>
        Vector3 _drift;
        Vector3 _lastParty;

        /// <summary>싸움이 끝나고 흐른 시간, 다음 무리를 보낼 때까지 (초)</summary>
        float _calm;
        float _visitWait;

        /// <summary>파티를 찾아가는 중인 조가 있는지</summary>
        bool _isComing;

        /// <summary>파티가 있는 지역 번호를 묻는 함수 (상태가 이음. 0이면 아무도 안 찾아옴)</summary>
        public Func<int> Region { get; set; } = () => 0;

        /// <summary>그 자리에서 그만큼 떨어진 파티가, 그 자리의 무리가 차지한 땅에 있는지 묻는 함수 (자리 id, 거리 m. 상태가 생태계에 이음)</summary>
        public Func<string, float, bool> IsClaimed { get; set; } = (_, _) => false;

        /// <summary>찾아오는 조가 파티에게 가까이 옴 (지금 있는 곳. 한 번 찾아올 때 한 번)</summary>
        public event Action<Vector3> Neared;

        #region ResetVisits - 파티가 들어왔거나 옮겨짐: 찾아가던 조는 다 그만두고, 다음 무리를 보낼 때까지를 새로 잼
        void ResetVisits()
        {
            foreach (Herd herd in _herds)
                foreach (Squad squad in herd.Squads)
                    if (squad.Visit != null) EndVisit(squad);
            _lastParty = _party;
            _drift = Vector3.zero;
            _calm = 0f;
            _visitWait = VisitGap();
        }
        #endregion

        #region CheckVisits - 찾아가던 조를 이어 가게 함. 아무도 안 오는 중이고 싸움이 끝난 지 1분이 넘었으면, 짝을 갚을 조나 오늘 찾아올 조를 하나 보냄
        void CheckVisits()
        {
            _drift += ((_party - _lastParty) / CheckSeconds - _drift) * (CheckSeconds / DriftSeconds);
            _lastParty = _party;
            _calm = _field.InCombat ? 0f : _calm + CheckSeconds;
            _visitWait -= CheckSeconds;
            if (_data.VisitDay != _today())
            {
                _data.VisitDay = _today();
                _data.Visits = 0;
            }
            _isComing = false;
            foreach (Herd herd in _herds)
                foreach (Squad squad in herd.Squads)
                    if (squad.Visit != null) _isComing |= Approach(herd, squad);
            if (_isComing || _calm < CalmSeconds || Avenge() || _visitWait > 0f) return;
            _visitWait = VisitRetry;
            if (_data.Visits < VisitQuota()) SendVisitor();
        }
        #endregion

        #region VisitQuota - 지금 파티가 있는 곳에 하루에 찾아올 무리의 수: 지역 번호만큼, 고블린이나 오크가 차지한 땅이면 하나 더
        int VisitQuota()
        {
            // 지역 번호
            int region = Region();
            foreach (Herd herd in _herds)
                if (IsClaimed(herd.Point.Id, HerdCalculator.FlatDistance(herd.Point.transform.position, _party))) return region + 1;
            return region;
        }
        #endregion

        #region VisitGap - 다음 무리를 보낼 때까지 (초): 하루를 찾아올 수로 고르게 나눠 조금 당기거나 늦춤
        float VisitGap() => ClockEntry.DaySeconds / (VisitQuota() + 1) * Random.Range(VisitGapMin, VisitGapMax);
        #endregion

        #region SendVisitor - 파티를 찾아갈 만한 거리에 있는 조 가운데 가장 빨리 만날 조를 보냄 (걸어서 못 가면 다음 조). 받은 의뢰가 잡으라는 무리와 오늘 벌써 찾아간 조는 뺌
        void SendVisitor()
        {
            _refused.Clear();
            while (_refused.Count < TripTries)
            {
                // 가장 빨리 만날 조와 그 무리, 만나기까지 (초)
                Herd home = null;
                Squad visitor = null;
                float best = VisitSeconds;
                foreach (Herd herd in _herds)
                {
                    if (IsWanted(herd.Point.Id)) continue;
                    foreach (Squad squad in herd.Squads)
                    {
                        if (!CanVisit(squad) || squad.VisitDay == _today() || _refused.Contains(squad)) continue;
                        // 파티까지 (m), 만나기까지 (초)
                        float gap = HerdCalculator.FlatDistance(PlaceOf(squad), _party);
                        float seconds = SecondsTo(squad);
                        if (gap < VisitNear || gap > squad.Haunt.Visit || seconds >= best) continue;
                        home = herd;
                        visitor = squad;
                        best = seconds;
                    }
                }
                if (visitor == null) return;
                if (home.Data.Flies || CanWalk(Footing(PlaceOf(visitor)), Footing(_party)))
                {
                    BeginVisit(home, visitor, true);
                    return;
                }
                _refused.Add(visitor);
            }
        }
        #endregion

        #region Avenge - 밤이면, 하나만 잡혀서 남은 짝을 파티에게 보냄 (하룻밤에 한 번. 파티가 그 자리에서 아주 멀어졌으면 안 옴). 보냈으면 true
        bool Avenge()
        {
            if (_hour != DayPart.Night || _data.Grudges.Count == 0) return false;
            foreach (Herd herd in _herds)
            {
                if (!_data.Grudges.Contains(herd.Point.Id)) continue;
                foreach (Squad squad in herd.Squads)
                {
                    if (!CanVisit(squad) || squad.VisitDay == _today()) continue;
                    BeginVisit(herd, squad, false);
                    return true;
                }
            }
            return false;
        }
        #endregion

        #region CanVisit - 파티를 찾아가라고 할 수 있는 조인지: 맡은 일이 정해졌고, 다 한가하게 놓여 있거나 다 안 놓였음
        /// <param name="squad">조</param>
        static bool CanVisit(Squad squad) => squad.Haunt != null && squad.Visit == null && (squad.Alive.Count == 0 ? squad.Waiting.Count > 0 : squad.Waiting.Count == 0 && IsIdle(squad));
        #endregion

        #region SecondsTo - 조가 찾아가면 몇 초 뒤에 파티를 만나는지 (파티가 그대로 걸어간다고 봄. 못 만나면 무한대)
        /// <param name="squad">조</param>
        float SecondsTo(Squad squad) => GimmickCalculator.MeetSeconds(_party - PlaceOf(squad), _drift, squad.Speed * VisitPace, 0f);
        #endregion

        #region BeginVisit - 조가 파티를 찾아감 (하던 사냥은 그만둠). 오늘 수에 세는 것이면 다음 무리를 보낼 때까지를 새로 잼. 같이 다니는 조도 따라감
        /// <param name="herd">무리</param>
        /// <param name="squad">조 (맡은 일이 정해진 뒤)</param>
        /// <param name="counts">오늘 찾아온 무리로 셀지</param>
        void BeginVisit(Herd herd, Squad squad, bool counts)
        {
            Stop(squad);
            if (counts) _visitWait = VisitGap();
            squad.Visit = new Visit { Left = VisitSeconds, Counts = counts };
            squad.VisitDay = _today();
            squad.Haunt = squad.Haunt.ForVisit();
            squad.Pace = VisitPace;
            squad.Stay = 0f;
            Aim(herd, squad);
            foreach (KeyValuePair<EnemyController, Member> pair in squad.Alive)
                if (pair.Key != null) Settle(herd, squad, pair.Key, pair.Value);
            foreach (Squad other in herd.Squads)
            {
                if (other.Mate != squad || !CanVisit(other)) continue;
                BeginVisit(herd, other, false);
                other.Visit.IsNear = true;
            }
        }
        #endregion

        #region Approach - 찾아가는 일을 이어 감: 가까이 왔으면 한 번 알림. 파티를 알아채면 찾아온 것이고, 싸움이 끝나면 돌아감. 아직이면 파티를 따라 쪽을 고침. 오래 걸리거나 파티 곁으로 갈 길이 없어지면 그만둠. 아직 가는 중이면 true
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        bool Approach(Herd herd, Squad squad)
        {
            Visit visit = squad.Visit;
            if (!visit.IsNear && HerdCalculator.FlatDistance(PlaceOf(squad), _party) <= NearDistance)
            {
                visit.IsNear = true;
                Neared?.Invoke(PlaceOf(squad));
            }
            if (HasNoticed(squad))
            {
                if (!visit.IsMet) Arrive(herd, visit);
                return false;
            }
            visit.Left -= CheckSeconds;
            visit.Aim -= CheckSeconds;
            if (visit.IsMet || visit.Left <= 0f || squad.Alive.Count + squad.Waiting.Count == 0 || (visit.Aim <= 0f && !CanReach(herd, squad)))
            {
                EndVisit(squad);
                return false;
            }
            if (visit.Aim <= 0f) Aim(herd, squad);
            return true;
        }
        #endregion

        #region CanReach - 놓인 조가 파티 곁까지 걸어갈 수 있는지 (벼랑 아래로 떨어진 파티에게는 못 감. 안 놓인 조는 안 보이니 안 물어봄)
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        bool CanReach(Herd herd, Squad squad)
        {
            if (herd.Data.Flies || squad.Alive.Count == 0) return true;
            // 파티가 선 땅
            Vector3 ground = Footing(_party);
            return FindPath(Footing(PlaceOf(squad)), ground, out _) || (_corners.Count > 0 && Vector3.Distance(_corners[_corners.Count - 1], ground) <= MeetReach);
        }
        #endregion

        #region IsVisiting - 무리에 파티를 찾아가는 중인 조가 있는지 (오는 동안 날이 바뀌어도 안 없어지고 수도 안 바뀌게)
        /// <param name="herd">무리</param>
        static bool IsVisiting(Herd herd)
        {
            foreach (Squad squad in herd.Squads)
                if (squad.Visit != null) return true;
            return false;
        }
        #endregion

        #region Arrive - 찾아온 조가 파티를 알아챔: 오늘 수를 셈. 짝은 갚은 것으로 침
        /// <param name="herd">무리</param>
        /// <param name="visit">찾아간 일</param>
        void Arrive(Herd herd, Visit visit)
        {
            visit.IsMet = true;
            if (visit.Counts) _data.Visits++;
            _data.Grudges.Remove(herd.Point.Id);
        }
        #endregion

        #region EndVisit - 찾아가기를 끝내고, 지금 때에 맡은 일을 다시 정할 차례가 됨
        /// <param name="squad">조</param>
        static void EndVisit(Squad squad)
        {
            squad.Visit = null;
            squad.IsDue = true;
        }
        #endregion

        #region Aim - 파티를 만날 곳으로 쪽을 고침 (거기 설 땅이 없으면 지금 파티 자리). 놓인 몸은 걸음을 안 멈추고 돌고, 안 놓인 조는 길을 다시 구함
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        void Aim(Herd herd, Squad squad)
        {
            squad.Goal = Footing(_party + _drift * Mathf.Min(SecondsTo(squad), VisitLead), Footing(_party));
            squad.NextHome = 0;
            squad.Visit.Aim = squad.Alive.Count > 0 ? AimSeconds : AimSecondsUnseen;
            if (squad.Alive.Count == 0) FindRoute(herd, squad);
            foreach (KeyValuePair<EnemyController, Member> pair in squad.Alive)
            {
                if (pair.Key == null) continue;
                pair.Value.Home = FindHome(herd, squad, pair.Value);
                pair.Key.Shift(pair.Value.Home);
            }
        }
        #endregion

        #region HasNoticed - 조에서 파티를 알아챈 것이 있는지 (금화를 나르는 것은 안 침)
        /// <param name="squad">조</param>
        static bool HasNoticed(Squad squad)
        {
            foreach (EnemyController body in squad.Alive.Keys)
                if (body != null && body.Noticed != null) return true;
            return false;
        }
        #endregion

        #region OnAlarmed - 굴이나 야영지에 파티가 알려짐 (현장 규칙 알림): 거기 사는 다른 조가 파티를 찾아감 (다 부르면 모두, 아니면 알린 데서 가장 가까운 한 조. 오늘 찾아온 수에는 안 셈)
        /// <param name="caller">알린 몸</param>
        /// <param name="all">다 부르는지</param>
        void OnAlarmed(EnemyController caller, bool all)
        {
            if (!_byId.TryGetValue(caller.SpawnKey, out Herd herd)) return;
            // 가장 가까운 조와 거리
            Squad nearest = null;
            float best = float.MaxValue;
            foreach (Squad squad in herd.Squads)
            {
                if (squad.Haunt == null || squad.Visit != null || squad.Alive.ContainsKey(caller) || squad.Alive.Count + squad.Waiting.Count == 0 || HasNoticed(squad)) continue;
                if (all)
                {
                    BeginVisit(herd, squad, false);
                    continue;
                }
                float distance = HerdCalculator.FlatDistance(PlaceOf(squad), caller.transform.position);
                if (distance >= best) continue;
                nearest = squad;
                best = distance;
            }
            if (nearest != null) BeginVisit(herd, nearest, false);
        }
        #endregion

        #region OnTrailFound - 사냥꾼이 파티의 발자국을 살핌 (현장 규칙 알림): 오늘 찾아올 수가 남았고 싸운 지 1분이 넘었으면 그 조가 발자국을 따라 파티를 찾아감
        /// <param name="tracker">찾은 몸</param>
        void OnTrailFound(EnemyController tracker)
        {
            if (_isComing || _calm < CalmSeconds || !_byId.TryGetValue(tracker.SpawnKey, out Herd herd) || IsWanted(herd.Point.Id) || _data.Visits >= VisitQuota()) return;
            foreach (Squad squad in herd.Squads)
            {
                if (!squad.Alive.ContainsKey(tracker) || !CanVisit(squad)) continue;
                BeginVisit(herd, squad, true);
                return;
            }
        }
        #endregion
    }
}
