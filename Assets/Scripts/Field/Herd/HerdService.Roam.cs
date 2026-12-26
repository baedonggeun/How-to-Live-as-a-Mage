using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    // 때마다 있는 곳: 낮·저녁·밤·새벽이 바뀌거나 비가 오고 그치면 조마다 있을 곳을 새로 정해 보냄. 놓은 조는 걸어가고, 안 놓은 조는 지도 위의 점으로 곧게 감
    public sealed partial class HerdService
    {
        /// <summary>있을 곳을 찾아보는 수 (못 가는 곳이면 옆으로 돌려 봄)</summary>
        const int GoalTries = 10;

        /// <summary>찾아볼 때마다 옆으로 돌리는 각도 (도)</summary>
        const float GoalTurn = 18f;

        /// <summary>있을 곳에서 걸을 수 있는 땅을 찾는 거리 (m)</summary>
        const float GoalReach = 5f;

        /// <summary>날아다니는 종이 있을 곳에서 내려설 땅을 찾는 거리 (m)</summary>
        const float PerchReach = 20f;

        /// <summary>걸어가는 길이 곧은 거리의 이 배에 여유를 더한 것보다 길면 너무 돌아가는 곳 (배, m)</summary>
        const float DetourRatio = 1.6f;
        const float DetourSpare = 10f;

        /// <summary>한 때 안에서 다음 곳으로 옮길 때 사는 자리 둘레로 도는 각도 (도)</summary>
        const float PatrolTurnMin = 20f;
        const float PatrolTurnMax = 60f;

        /// <summary>받은 의뢰가 잡으라는 무리가 나가는 가장 먼 거리 (m, 목표 표시에서 너무 안 멀어지게)</summary>
        const float WantedReach = 60f;

        /// <summary>모닥불에 둘러앉는 반지름과 옆 몬스터와의 거리 (m. 많으면 반지름이 커짐)</summary>
        const float RingRadius = 3.5f;
        const float RingGap = 1.6f;

        /// <summary>놓을 데에서 걸을 수 있는 땅을 찾는 거리 (m)</summary>
        const float AppearReach = 12f;

        /// <summary>걸어갈 수 있는지 볼 때 쓰는 길 (다시 씀)</summary>
        readonly NavMeshPath _path = new();

        /// <summary>마지막으로 본 때, 비가 왔는지</summary>
        DayPart _hour;
        bool _isRaining;

        #region WatchHour - 때가 바뀌었거나 비가 오고 그쳤으면, 맡은 일이 있는 조가 다 갈 곳을 새로 정하게 함
        void WatchHour()
        {
            // 지금 때, 비가 오는지
            DayPart hour = _part();
            bool isRaining = _field.WeatherNow() == Weather.Rain;
            if (hour == _hour && isRaining == _isRaining) return;
            _hour = hour;
            _isRaining = isRaining;
            foreach (Herd herd in _herds)
                foreach (Squad squad in herd.Squads) squad.IsDue = squad.Duty != null;
        }
        #endregion

        #region SendNext - 갈 곳을 정할 차례인 조 하나를 보냄. 더 없으면 false
        /// <param name="arrive">안 놓은 조가 바로 가 있게 할지 (화면이 덮여 있는 동안)</param>
        bool SendNext(bool arrive)
        {
            foreach (Herd herd in _herds)
                foreach (Squad squad in herd.Squads)
                {
                    if (!squad.IsDue) continue;
                    Send(herd, squad, arrive);
                    return true;
                }
            return false;
        }
        #endregion

        #region Send - 지금 때에 맡은 일대로 조가 있을 곳을 정하고 보냄. 만나서 처음 정하는 것이면 벌써 거기 가 있는 것으로 침 (파티 눈앞이면 사는 자리에서 걸어 나옴). 같이 다니는 조도 뒤따라 보냄
        /// <param name="herd">무리</param>
        /// <param name="squad">보낼 조</param>
        /// <param name="arrive">안 놓은 조가 바로 가 있게 할지</param>
        void Send(Herd herd, Squad squad, bool arrive)
        {
            // 만나서 처음 정하는 것인지
            bool first = squad.Haunt == null;
            squad.IsDue = false;
            squad.Haunt = squad.Duty.At(_hour, _isRaining);
            squad.Stay = squad.Haunt.Stay;
            squad.Mate = squad.Haunt.Has(HauntHabit.Follows) ? FindMate(herd) : null;
            if (squad.Mate != null && squad.Mate.IsDue) Send(herd, squad.Mate, arrive);
            squad.Goal = squad.Mate != null ? squad.Mate.Goal : FindGoal(herd, squad);
            squad.NextHome = squad.Mate != null ? squad.Mate.Alive.Count + squad.Mate.Waiting.Count : 0;
            if (squad.Alive.Count == 0 && (arrive || (first && HerdCalculator.FlatDistance(squad.Goal, _party) > squad.Sight))) squad.At = squad.Goal;
            foreach (KeyValuePair<EnemyController, Member> pair in squad.Alive)
            {
                if (pair.Key == null) continue;
                pair.Value.Home = FindHome(herd, squad, pair.Value);
                Settle(herd, squad, pair.Key, pair.Value);
            }
            foreach (Squad other in herd.Squads)
                if (other.Mate == squad) other.IsDue = true;
        }
        #endregion

        #region FindMate - 지금 때에 따라갈 조: 사는 자리에서 나가는 첫 조 (없으면 null)
        /// <param name="herd">무리</param>
        Squad FindMate(Herd herd)
        {
            foreach (Squad squad in herd.Squads)
            {
                // 그 조가 지금 때에 하는 일
                HauntEntry haunt = squad.Duty?.At(_hour, _isRaining);
                if (haunt != null && haunt.Far > 0f && !haunt.Has(HauntHabit.Follows)) return squad;
            }
            return null;
        }
        #endregion

        #region FindGoal - 조가 있을 곳: 사는 자리에서 정한 거리만큼 떨어진, 걸어갈 수 있는 땅. 한 번 나간 쪽에서 조금씩 옆으로 돌아서 영역을 돎. 나갈 일이 없거나 갈 데를 못 찾으면 사는 자리
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        Vector3 FindGoal(Herd herd, Squad squad)
        {
            // 사는 자리, 나갈 가장 먼 거리와 가까운 거리
            Vector3 center = herd.Point.transform.position;
            float far = IsWanted(herd.Point.Id) ? Mathf.Min(squad.Haunt.Far, WantedReach) : squad.Haunt.Far;
            float near = Mathf.Min(squad.Haunt.Near, far);
            if (far <= 0f || squad.Haunt.Has(HauntHabit.Follows)) return squad.Camp;
            if (squad.Spin == 0)
            {
                squad.Angle = Random.Range(0f, 360f);
                squad.Spin = Random.value < 0.5f ? 1 : -1;
            }
            else squad.Angle += squad.Spin * Random.Range(PatrolTurnMin, PatrolTurnMax);
            for (int i = 0; i < GoalTries; i++)
            {
                // 볼 쪽 (가던 쪽부터 왼쪽 오른쪽으로 번갈아 벌림), 그쪽으로 나간 자리
                float angle = squad.Angle + (i + 1) / 2 * GoalTurn * (i % 2 == 0 ? squad.Spin : -squad.Spin);
                Vector3 wanted = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * Random.Range(near, far);
                if (!FindGround(herd, wanted, out Vector3 ground)) continue;
                squad.Angle = angle;
                return ground;
            }
            return squad.Camp;
        }
        #endregion

        #region FindGround - 그 언저리의 땅을 찾음: 사는 자리에서 너무 높거나 낮지 않고, 많이 안 돌아서 걸어갈 수 있는 곳. 날아다니는 종은 내려설 땅만 있으면 됨
        /// <param name="herd">무리</param>
        /// <param name="wanted">가려는 자리</param>
        /// <param name="ground">찾은 땅</param>
        bool FindGround(Herd herd, Vector3 wanted, out Vector3 ground)
        {
            ground = wanted;
            if (!NavMesh.SamplePosition(FieldService.GroundAt(wanted), out NavMeshHit hit, herd.Data.Flies ? PerchReach : GoalReach, NavMesh.AllAreas)) return false;
            ground = hit.position;
            if (herd.Data.Flies) return true;
            // 사는 자리
            Vector3 center = herd.Point.transform.position;
            return HerdCalculator.Fits(center, wanted, ground) && CanWalk(FieldService.Sample(center), ground);
        }
        #endregion

        #region CanWalk - 두 곳 사이를 많이 안 돌아서 걸어갈 수 있는지
        /// <param name="from">걷기 시작할 곳 (길찾기 땅)</param>
        /// <param name="to">갈 곳 (길찾기 땅)</param>
        bool CanWalk(Vector3 from, Vector3 to)
        {
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete) return false;
            // 길의 꺾인 곳, 길의 길이
            Vector3[] corners = _path.corners;
            float length = 0f;
            for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return length <= Vector3.Distance(from, to) * DetourRatio + DetourSpare;
        }
        #endregion

        #region Pass - 조 하나의 시간이 한 번 흐름: 한 곳에 머물 만큼 머물렀으면 다음 곳을 정할 차례가 되고, 안 놓은 조는 갈 곳으로 곧게 걸어감
        /// <param name="squad">조</param>
        static void Pass(Squad squad)
        {
            if (squad.Stay > 0f)
            {
                squad.Stay -= CheckSeconds;
                if (squad.Stay <= 0f) squad.IsDue = true;
            }
            if (squad.Alive.Count == 0 && squad.Haunt != null) squad.At = Vector3.MoveTowards(squad.At, squad.Goal, squad.Speed * squad.Haunt.Pace * CheckSeconds);
        }
        #endregion

        #region Watch - 안 놓은 조가 이제 나타날 때인지 정함: 갈 곳이 정해졌고, 파티에서 나타나는 거리 안이고, 서 있을 땅이 있음 (걸어가는 중이면 거기서 갈 곳까지 걸어갈 수 있어야 함)
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        void Watch(Herd herd, Squad squad)
        {
            if (squad.Alive.Count > 0 || squad.Waiting.Count == 0) return;
            squad.IsReady = false;
            if ((squad.Duty != null && squad.Haunt == null) || HerdCalculator.FlatDistance(squad.At, _party) > squad.Sight) return;
            if (squad.At != squad.Goal)
            {
                if (!NavMesh.SamplePosition(FieldService.GroundAt(squad.At), out NavMeshHit hit, AppearReach, NavMesh.AllAreas) || (!herd.Data.Flies && !CanWalk(hit.position, FieldService.Sample(squad.Goal)))) return;
                squad.At = hit.position;
            }
            squad.IsReady = true;
        }
        #endregion

        #region Settle - 놓은 몬스터 하나에게 지금 있을 곳과 하는 일을 알림 (둘러앉는 때면 모닥불을 봄)
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        /// <param name="body">몬스터</param>
        /// <param name="member">조의 하나</param>
        static void Settle(Herd herd, Squad squad, EnemyController body, Member member) =>
            body.Settle(member.Lair.Value, member.Home, squad.Haunt != null && squad.Haunt.Has(HauntHabit.Gathers) ? herd.Point.transform.position : member.Home, squad.Haunt);
        #endregion

        #region FindHome - 조의 하나가 지금 있을 곳: 둘러앉는 때면 모닥불 둘레의 제자리, 사는 자리에 있는 때면 저마다 쉬는 곳, 나간 때면 간 곳에서 떨어져 선 자리
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        /// <param name="member">조의 하나</param>
        static Vector3 FindHome(Herd herd, Squad squad, Member member)
        {
            if (squad.Haunt != null && squad.Haunt.Has(HauntHabit.Gathers))
            {
                // 모닥불, 둘러앉는 반지름
                Vector3 hearth = herd.Point.transform.position;
                float radius = Mathf.Max(RingRadius, herd.Size * RingGap / (2f * Mathf.PI));
                return SampleNear(hearth, GimmickCalculator.OnRing(Vector3.zero, GimmickCalculator.RingSlot(herd.Turn, member.Seat, herd.Size), radius), member.Lair.Value);
            }
            return squad.Goal == squad.Camp ? member.Lair.Value : SampleNear(squad.Goal, HerdCalculator.Spot(squad.NextHome++, herd.Data.Spacing, herd.Turn), squad.Goal);
        }
        #endregion

        #region SampleNear - 가운데에서 떨어진 자리의 걸을 수 있는 땅. 못 찾으면 대신할 곳
        /// <param name="center">가운데</param>
        /// <param name="offset">떨어진 거리와 방향</param>
        /// <param name="fallback">못 찾았을 때 쓸 곳</param>
        static Vector3 SampleNear(Vector3 center, Vector3 offset, Vector3 fallback) =>
            NavMesh.SamplePosition(center + offset, out NavMeshHit hit, SpotReach + SpotReachSlope * offset.magnitude, NavMesh.AllAreas) && HerdCalculator.Fits(center, center + offset, hit.position) ? hit.position : fallback;
        #endregion
    }
}
