using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Mage
{
    // 놓기: 가까운 자리의 무리를 몬스터와 조로 나누고, 나타날 때가 된 조를 하나씩 놓음. 싸우다가 태어난 몬스터는 가까운 무리에 넣음
    public sealed partial class HerdService
    {
        /// <summary>설 자리를 찾아보는 수 (땅이 안 맞으면 다음 자리)</summary>
        const int SpotTries = 12;

        /// <summary>서려던 자리에서 걸을 수 있는 땅을 찾는 거리 (m)</summary>
        const float SpotReach = 3f;

        /// <summary>가운데에서 멀수록 더 멀리 찾는 만큼 (거리에 곱함. 비탈이라 높이가 다름)</summary>
        const float SpotReachSlope = 0.5f;

        /// <summary>무리를 몬스터로, 조로 나누고 조마다 일을 맡길 때 쓰는 목록 (다시 씀)</summary>
        readonly List<HerdRoleEntry> _members = new();
        readonly List<HerdSlotSpec> _slots = new();
        readonly List<DutyEntry> _shares = new();

        #region Meet - 파티가 가까이 옴: 지금 사는 수만큼 몬스터로 나누고, 조로 묶고, 조마다 일을 맡김 (아무도 안 살아도 만난 것으로 침)
        /// <param name="herd">무리</param>
        /// <param name="habitat">그 자리의 지금 모습</param>
        void Meet(Herd herd, HabitatSpec habitat)
        {
            herd.IsMet = true;
            herd.Day = _today();
            herd.Sight = herd.Data.SightOf(habitat);
            herd.NextLair = 0;
            herd.Turn = Random.Range(0f, 360f);
            HerdCalculator.Compose(herd.Data.Roles, habitat, _members);
            HerdCalculator.Arrange(_members, herd.Data.PackSize, herd.Data.LeastPacks, _slots);
            HerdCalculator.Assign(_slots, herd.Data.Duties, _shares);
            herd.Size = _slots.Count;
            for (int i = 0; i < _slots.Count; i++)
            {
                // 이 몬스터가 무엇이고 몇째 조인지
                HerdSlotSpec slot = _slots[i];
                if (slot.Pack == herd.Squads.Count) herd.Squads.Add(NewSquad(herd, slot.Pack));
                Squad squad = herd.Squads[slot.Pack];
                squad.Sight = Mathf.Max(squad.Sight, slot.Role.Sight);
                squad.Speed = Mathf.Min(squad.Speed, SpeedOf(slot.Role));
                squad.Waiting.Add(new Member { Role = slot.Role, Seat = i });
            }
        }
        #endregion

        #region SpeedOf - 제 속도 (m/s): 하늘을 맴도는 종은 나는 속도, 나머지는 걷는 속도
        /// <param name="role">몬스터 한 가지</param>
        static float SpeedOf(HerdRoleEntry role) => role.Prefab != null && role.Prefab.TryGetComponent(out SoarGimmick soar) ? soar.Speed : role.Monster.Speed;
        #endregion

        #region NewSquad - 새 조: 사는 자리에서 모이는 곳에 있고, 맡은 일이 있으면 바로 갈 곳을 정할 차례
        /// <param name="herd">무리</param>
        /// <param name="number">몇째 조인지</param>
        Squad NewSquad(Herd herd, int number)
        {
            // 조가 모이는 곳
            Vector3 camp = herd.Point.transform.position;
            if (herd.Data.PackSpots.Count > 0) camp += herd.Point.transform.TransformDirection(herd.Data.PackSpots[number % herd.Data.PackSpots.Count]);
            return new Squad { Number = number, Duty = _shares[number], Camp = camp, At = camp, Goal = camp, Speed = float.MaxValue, IsDue = _shares[number] != null, IsFeuding = Random.value < FeudChance };
        }
        #endregion

        #region PlaceNext - 나타날 때가 된 조의 몬스터를 하나 놓음 (몬스터 먼저, 그다음 시체). 더 없으면 false
        bool PlaceNext()
        {
            foreach (Herd herd in _herds)
                foreach (Squad squad in herd.Squads)
                {
                    if (squad.Waiting.Count == 0 || !squad.IsReady) continue;
                    Place(herd, squad);
                    return true;
                }
            return PlaceCorpse();
        }
        #endregion

        #region Place - 조의 다음 몬스터를 놓음 (앞에 적은 것이 가운데). 있을 곳에 다 온 조면 제자리에, 가는 중이면 가던 데에 놓고 마저 가게 함
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        void Place(Herd herd, Squad squad)
        {
            if (squad.Alive.Count == 0) squad.Id = _field.NewPack();
            // 놓을 것
            Member member = squad.Waiting[0];
            squad.Waiting.RemoveAt(0);
            member.Lair ??= NextLair(herd, squad);
            member.Home = FindHome(herd, squad, member);
            // 놓을 자리
            Vector3 at = squad.At == squad.Goal ? member.Home : SampleNear(squad.At, HerdCalculator.Spot(squad.Alive.Count, herd.Data.Spacing, herd.Turn), squad.At);
            // 놓은 몬스터
            EnemyController body = Object.Instantiate(member.Role.Prefab != null ? member.Role.Prefab : _prefab, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            body.Init(member.Role.Monster, _field, herd.Point.Id, squad.Id);
            Settle(herd, squad, body, member);
            body.Died += OnDied;
            squad.Alive.Add(body, member);
        }
        #endregion

        #region NextLair - 무리의 다음 쉴 곳: 정해 둔 쉴 곳이 남았으면 그것부터, 아니면 조마다 모이는 자리나 사는 자리의 가운데부터 고르게 퍼짐. 물속이나 벼랑 아래면 건너뛰고, 못 찾으면 가운데
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        static Vector3 NextLair(Herd herd, Squad squad)
        {
            if (herd.NextLair < herd.Point.Lairs.Length) return FieldService.Sample(herd.Point.Lairs[herd.NextLair++].position);
            // 무리의 가운데, 거기서 조가 모이는 곳까지
            Vector3 center = herd.Point.transform.position;
            Vector3 camp = squad.Camp - center;
            for (int i = 0; i < SpotTries; i++)
            {
                // 몇 번째 자리인지 (모이는 자리가 조마다 있으면 조마다 셈), 가운데에서 서려는 자리까지
                int index = herd.Data.PackSpots.Count > 0 ? squad.NextLair++ : herd.NextLair++;
                Vector3 offset = camp + HerdCalculator.Spot(index, herd.Data.Spacing, herd.Turn);
                if (NavMesh.SamplePosition(center + offset, out NavMeshHit hit, SpotReach + SpotReachSlope * offset.magnitude, NavMesh.AllAreas) && HerdCalculator.Fits(center, center + offset, hit.position)) return hit.position;
            }
            return FieldService.Sample(center);
        }
        #endregion

        #region OnEnemyRegistered - 바깥에서 싸우다가 태어난 몬스터(자리 id가 없음)는 가장 가까운 무리에 넣어, 그 무리를 치울 때 같이 치움
        /// <param name="enemy">등록된 적</param>
        void OnEnemyRegistered(EnemyController enemy)
        {
            if (enemy.SpawnKey.Length > 0 || !FieldService.IsOutside(enemy.transform.position)) return;
            // 가장 가까운 몬스터가 든 무리와 거리
            Herd best = null;
            float bestDistance = float.MaxValue;
            foreach (Herd herd in _herds)
                foreach (Squad squad in herd.Squads)
                    foreach (EnemyController body in squad.Alive.Keys)
                    {
                        if (body == null) continue;
                        float distance = HerdCalculator.FlatDistance(body.transform.position, enemy.transform.position);
                        if (distance >= bestDistance) continue;
                        best = herd;
                        bestDistance = distance;
                    }
            best?.Born.Add(enemy);
        }
        #endregion
    }
}
