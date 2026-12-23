using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    // 쉼·알아채기: 집 둘레를 돌다가 파티를 알아채면 무리를 깨움
    public sealed partial class EnemyController
    {
        /// <summary>쉴 때 집 둘레에서 돌아다니는 반지름 (m, v1)</summary>
        const float WanderRadius = 8f;

        /// <summary>돌아다닐 곳을 NavMesh에 붙일 때 찾는 거리 (m)</summary>
        const float SampleDistance = 2f;

        #region UpdateIdle - 알아채면 무리를 깨움. 들고 있는 금화가 있으면 가져가기, 줍는 몬스터면 알아채는 거리 안 떨어진 금화로. 아니면 가끔 집 둘레를 천천히 걸음
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateIdle(float dt)
        {
            if (TryNotice()) return;
            if (CarriedGold > 0 && _service.StashPoint != null)
            {
                _state = EnemyState.Carry;
                _repath = 0f;
                return;
            }
            if (Monster.PicksUpItems && _service.Loot != null && FlatDistance(_service.Loot.position) <= Monster.AggroRange)
            {
                _state = EnemyState.Fetch;
                _repath = 0f;
                return;
            }
            _wanderWait -= dt;
            if (_wanderWait > 0f) return;
            _wanderWait = Random.Range(WanderWaitMin, WanderWaitMax);
            // 집 둘레에서 고른 곳
            Vector2 offset = Random.insideUnitCircle * WanderRadius;
            if (NavMesh.SamplePosition(_home + new Vector3(offset.x, 0f, offset.y), out NavMeshHit hit, SampleDistance, NavMesh.AllAreas))
                MoveTo(hit.position, Monster.Speed * WanderSpeedScale);
        }
        #endregion

        #region TryNotice - 살필 차례(0.2초마다)에 알아채는 거리 안에 파티가 있으면 무리를 깨움 (깨웠으면 true)
        bool TryNotice()
        {
            if (!Sensing) return false;
            // 알아챈 파티 몸 (알아채는 거리 안 가장 가까운 것. 안개면 그 거리가 짧아짐)
            FieldUnitController seen = _service.Nearest(FieldTeam.Party, transform.position, Monster.AggroRange * _service.NoticeScale);
            if (seen == null) return false;
            _service.WakePack(Pack, seen);
            return true;
        }
        #endregion
    }
}
