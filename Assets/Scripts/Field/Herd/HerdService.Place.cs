using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Mage
{
    // 놓기: 가까운 자리의 무리를 몬스터로 나눠 하나씩 놓음. 싸우다가 태어난 몬스터는 가까운 무리에 넣음
    public sealed partial class HerdService
    {
        /// <summary>설 자리를 찾아보는 수 (땅이 안 맞으면 다음 자리)</summary>
        const int SpotTries = 12;

        /// <summary>서려던 자리에서 걸을 수 있는 땅을 찾는 거리 (m)</summary>
        const float SpotReach = 3f;

        /// <summary>가운데에서 멀수록 더 멀리 찾는 만큼 (거리에 곱함. 비탈이라 높이가 다름)</summary>
        const float SpotReachSlope = 0.5f;

        /// <summary>무리를 몬스터로 나눌 때 쓰는 목록 (다시 씀)</summary>
        readonly List<HerdRoleEntry> _members = new();

        #region Meet - 파티가 가까이 옴: 지금 사는 수만큼 몬스터로 나누고 조로 묶어 놓을 차례에 넣음 (아무도 안 살아도 만난 것으로 침)
        /// <param name="herd">무리</param>
        /// <param name="habitat">그 자리의 지금 모습</param>
        void Meet(Herd herd, HabitatSpec habitat)
        {
            herd.IsMet = true;
            herd.Sight = herd.Data.SightOf(habitat);
            herd.Pack = -1;
            herd.NextSpot = 0;
            herd.Turn = Random.Range(0f, 360f);
            HerdCalculator.Compose(herd.Data.Roles, habitat, _members);
            HerdCalculator.Arrange(_members, herd.Data.PackSize, herd.Waiting);
        }
        #endregion

        #region PlaceNext - 놓을 차례인 것을 하나 놓음 (몬스터 먼저, 그다음 시체). 더 없으면 false
        bool PlaceNext()
        {
            foreach (Herd herd in _herds)
            {
                if (herd.Waiting.Count == 0) continue;
                Place(herd);
                return true;
            }
            return PlaceCorpse();
        }
        #endregion

        #region Place - 무리의 다음 몬스터를 놓음 (조마다 앞에 적은 것이 가운데)
        /// <param name="herd">무리</param>
        void Place(Herd herd)
        {
            // 놓을 몬스터
            HerdSlotSpec slot = herd.Waiting[0];
            herd.Waiting.RemoveAt(0);
            if (slot.Pack != herd.Pack)
            {
                herd.Pack = slot.Pack;
                herd.PackId = _field.NewPack();
                if (herd.Data.PackSpots.Count > 0) herd.NextSpot = 0;
            }
            // 놓은 몬스터
            EnemyController body = Object.Instantiate(slot.Role.Prefab != null ? slot.Role.Prefab : _prefab, NextSpot(herd), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            body.Init(slot.Role.Monster, _field, herd.Point.Id, herd.PackId);
            body.Died += OnDied;
            herd.Alive.Add(body, slot.Role);
        }
        #endregion

        #region NextSpot - 무리의 다음 자리 (조마다 모이는 자리나 사는 자리의 가운데부터 고르게 퍼짐). 물속이나 벼랑 아래면 건너뛰고, 못 찾으면 가운데
        /// <param name="herd">무리</param>
        static Vector3 NextSpot(Herd herd)
        {
            // 무리의 가운데, 거기서 지금 조가 모이는 자리까지
            Vector3 center = herd.Point.transform.position;
            Vector3 pack = herd.Data.PackSpots.Count > 0 ? herd.Point.transform.TransformDirection(herd.Data.PackSpots[herd.Pack % herd.Data.PackSpots.Count]) : Vector3.zero;
            for (int i = 0; i < SpotTries; i++)
            {
                // 가운데에서 서려는 자리까지
                Vector3 offset = pack + HerdCalculator.Spot(herd.NextSpot++, herd.Data.Spacing, herd.Turn);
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
                foreach (EnemyController body in herd.Alive.Keys)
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
