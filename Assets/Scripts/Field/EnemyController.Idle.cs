using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    // 쉼·알아채기: 집 둘레를 돌거나(안 돌아다니는 종은 엎드려 숨어) 있다가 파티를 알아채면 무리를 깨움
    public sealed partial class EnemyController
    {
        /// <summary>돌아다닐 곳을 NavMesh에 붙일 때 찾는 거리 (m)</summary>
        const float SampleDistance = 2f;

        /// <summary>파티를 스스로 알아챈 적인지 (무리가 알려 줘서 깨어났으면 false). 알리는 동작은 스스로 알아챈 적만 함</summary>
        public bool Spotted { get; private set; }

        /// <summary>엎드려 숨어 있는지 (안 돌아다니는 종이 쉬는 중)</summary>
        bool IsLurking => _haunt == null && _wanderRadius <= 0f && _state == EnemyState.Idle && _gimmick == null;

        #region UpdateIdle - 알아채면 무리를 깨움. 겁내는 몬스터가 있으면 멀어짐. 들고 있는 금화가 있으면 가져가기, 줍는 몬스터면 알아채는 거리 안 떨어진 금화로. 때마다 있을 곳이 있으면 거기로 가서 쉬거나, 아니면 가끔 집 둘레를 천천히 걸음 (안 돌아다니는 종은 그대로 있음)
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateIdle(float dt)
        {
            if (TryNotice()) return;
            if (IsAfraid)
            {
                RunAway();
                return;
            }
            if (Monster.PicksUpItems && CarriedGold > 0 && Stash != null)
            {
                _state = EnemyState.Carry;
                _repath = 0f;
                return;
            }
            if (Monster.PicksUpItems && Loot != null && DistanceTo(Loot.position) <= Monster.AggroRange)
            {
                _state = EnemyState.Fetch;
                _repath = 0f;
                return;
            }
            if (_haunt != null && Arrive(dt)) return;
            // 돌아다니는 반지름
            float radius = _haunt != null ? _haunt.Radius : _wanderRadius;
            if (radius <= 0f) return;
            _wanderWait -= dt;
            if (_wanderWait > 0f) return;
            _wanderWait = Random.Range(WanderWaitMin, WanderWaitMax);
            // 집 둘레에서 고른 곳
            Vector2 offset = Random.insideUnitCircle * radius;
            if (NavMesh.SamplePosition(_home + new Vector3(offset.x, 0f, offset.y), out NavMeshHit hit, SampleDistance, NavMesh.AllAreas))
                MoveTo(hit.position, Speed * WanderSpeedScale);
        }
        #endregion

        #region TryNotice - 살필 차례(0.2초마다)에 알아채는 거리 안에 파티가 있으면 무리를 깨움. 나무 위에 숨어 있으면 무리는 안 깨우고 혼자만 앎. 꾀를 쓰는 무리가 멀리서 먼저 봤으면 무리와 꾀를 고름 (알아챘으면 true)
        bool TryNotice()
        {
            if (!Sensing) return false;
            // 알아채는 거리 (안개면 짧아지고, 정찰하는 때면 길어짐. 꾀를 그만둔 지 얼마 안 됐으면 맞닥뜨릴 때만)
            float range = Monster.AggroRange * _service.NoticeScale * Sense;
            if (_bored > 0f) range = Mathf.Min(range, MeetDistance);
            // 알아챈 파티 몸 (알아채는 거리 안 가장 가까운 것. 변이한 지역에 사는 몬스터는 그 안에서만)
            FieldUnitController seen = _service.Nearest(FieldTeam.Party, transform.position, range, OnlyInMutatedArea, Leashed);
            if (seen == null) return false;
            if (IsPerched) Wake(seen);
            else if (CanScheme(seen)) _service.Plot(this, seen);
            else Spot(seen);
            return true;
        }
        #endregion

        #region Spot - 이 적이 스스로 알아챔 (봤거나, 맞았거나, 주문에 놀람): 무리를 다 깨워 그 사람을 알아채게 함. 둘레에서 꾀를 부리던 동료도 같이 싸움
        /// <param name="target">알아챈 사람</param>
        public void Spot(FieldUnitController target)
        {
            Spotted = true;
            _service.WakePack(Pack, target);
            if (Schemes) _service.Reveal(this);
        }
        #endregion
    }
}
