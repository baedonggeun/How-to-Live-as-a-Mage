using UnityEngine;

namespace Mage
{
    // 쫓기·때리기: 깨어 대상을 쫓고, 닿으면 준비 뒤 때림, 멀어지면 포기
    public sealed partial class EnemyController
    {
        /// <summary>공격 준비 시간 (초, v1)</summary>
        const float WindUpSeconds = 0.26f;

        /// <summary>마법사를 노리는 적이 마법사를 고르는 거리 (m, v1)</summary>
        const float MageFocusDistance = 26f;

        /// <summary>준비 중 대상이 닿는 거리보다 이만큼 더 멀어지면 준비 취소 (m, v1)</summary>
        const float WindCancelMargin = 0.8f;

        /// <summary>닿는 거리에 더하는 자기 반지름 비율 (v1)</summary>
        const float SelfReachRatio = 0.4f;

        /// <summary>쫓을 대상을 다시 고르는 간격 (초)</summary>
        const float RetargetSeconds = 0.5f;

        /// <summary>다음 대상 고르기까지 (초)</summary>
        float _retarget;

        /// <summary>현장 규칙에 쫓는 중이라고 알렸는지</summary>
        bool _engaged;

        #region Wake - 쫓는 중·죽은 게 아니면 깨어 target을 쫓음 (무리 깨우기·맞았을 때. 쉬는 중·금화 줍는 중·가져가는 중 다)
        /// <param name="target">쫓을 몸</param>
        public void Wake(FieldUnitController target)
        {
            if (_state == EnemyState.Chase || _state == EnemyState.Dead || target == null || !target.IsAlive) return;
            _state = EnemyState.Chase;
            _target = target;
            _retarget = RetargetSeconds;
            _repath = 0f;
            SetEngaged(true);
        }
        #endregion

        #region UpdateChase - 대상을 다시 고르고, 46m 넘으면 포기. 닿으면 멈춰서 준비 → 때림 (준비는 상태 이상 공격 빠르기로 흐르고 빙결이면 안 돌아봄), 아니면 쫓아감
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateChase(float dt)
        {
            _retarget -= dt;
            if (_retarget <= 0f || _target == null || !_target.IsAlive)
            {
                _retarget = RetargetSeconds;
                _target = PickTarget();
            }
            if (_target == null || !FieldService.SameLevel(_target.transform.position, transform.position))
            {
                GiveUp();
                return;
            }
            // 대상까지 평면 벡터
            Vector3 to = _target.transform.position - transform.position;
            to.y = 0f;
            // 대상까지 평면 거리
            float distance = to.magnitude;
            if (distance > GiveUpDistance)
            {
                GiveUp();
                return;
            }
            // 닿는 거리 (v1: 공격 거리 + 대상 반지름 + 자기 반지름 × 0.4)
            float reach = Monster.AttackRange + _target.Radius + _unit.Radius * SelfReachRatio;
            if (distance <= reach)
            {
                Halt();
                if (_unit.AttackRate > 0f) Face(to);
                if (_wind > 0f)
                {
                    _wind -= dt * _unit.AttackRate;
                    if (_wind > 0f) return;
                    _wind = 0f;
                    _cooldown = Monster.AttackInterval;
                    _target.TakeDamage(Monster.Damage, _unit);
                }
                else if (_cooldown <= 0f)
                {
                    _wind = WindUpSeconds;
                }
                return;
            }
            if (_wind > 0f && distance > reach + WindCancelMargin) _wind = 0f;
            if (_repath > 0f) return;
            _repath = RepathSeconds;
            MoveTo(_target.transform.position, Monster.Speed);
        }
        #endregion

        #region PickTarget - 마법사를 노리는 적이고 마법사가 26m 안이면 마법사, 아니면 가장 가까운 파티 몸 (46m 안). 없으면 null
        FieldUnitController PickTarget()
        {
            // 마법사 몸
            FieldUnitController player = _service.Player;
            if (_focusMage && player.IsAlive && (player.transform.position - transform.position).sqrMagnitude <= MageFocusDistance * MageFocusDistance)
                return player;
            return _service.Nearest(FieldTeam.Party, transform.position, GiveUpDistance);
        }
        #endregion

        #region GiveUp - 쫓기를 그만두고 그 자리를 집으로 삼아 쉼
        void GiveUp()
        {
            _state = EnemyState.Idle;
            _target = null;
            _wind = 0f;
            _home = transform.position;
            _wanderWait = Random.Range(WanderWaitMin, WanderWaitMax);
            if (_agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.ResetPath();
            }
            SetEngaged(false);
        }
        #endregion

        #region SetEngaged - 쫓는 중인지 바뀌었을 때만 현장 규칙에 알림
        /// <param name="engaged">쫓는 중인지</param>
        void SetEngaged(bool engaged)
        {
            if (_engaged == engaged || _service == null) return;
            _engaged = engaged;
            _service.SetEngaged(engaged);
        }
        #endregion

        #region Face - 평면 방향을 바라봄 (멈춰서 때릴 때)
        /// <param name="flat">바라볼 평면 방향</param>
        void Face(Vector3 flat)
        {
            if (flat.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(flat);
        }
        #endregion
    }
}
