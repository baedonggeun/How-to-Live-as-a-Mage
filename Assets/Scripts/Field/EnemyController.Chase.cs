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

        #region Wake - 쫓는 중·죽은 게 아니면 깨어 target을 쫓음 (무리 깨우기·맞았을 때. 쉬는 중·금화 줍는 중·가져가는 중 다). 할 기믹이 있으면 바로 시작함
        /// <param name="target">쫓을 몸</param>
        public void Wake(FieldUnitController target)
        {
            if (_state == EnemyState.Chase || _state == EnemyState.Dead || target == null || !target.IsAlive) return;
            _state = EnemyState.Chase;
            _target = target;
            _retarget = RetargetSeconds;
            _repath = 0f;
            Choose();
            SetEngaged(Fighting);
        }
        #endregion

        #region KeepTarget - 사람을 잡고 있으면 그 사람 그대로 (잡은 채로 싸우는 종은 바깥 사람을 고르고, 바깥에 아무도 없을 때만 그 사람). 아니면 대상을 다시 고름 (0.5초마다, 또는 대상이 죽으면). 대상이 없거나 다른 층이거나 46m 넘게 멀면 쫓기를 그만두고 false
        /// <param name="dt">프레임 시간 (초)</param>
        bool KeepTarget(float dt)
        {
            if (Held == null || _carries)
            {
                _retarget -= dt;
                if (_retarget <= 0f || _target == null || !_target.IsAlive)
                {
                    _retarget = RetargetSeconds;
                    _target = PickTarget();
                }
                if (_target != null && FieldService.SameLevel(_target.transform.position, transform.position) && DistanceTo(_target.transform.position) <= GiveUpDistance && InLeash(_target)) return true;
            }
            if (Held != null)
            {
                _target = Held;
                return true;
            }
            GiveUp();
            return false;
        }
        #endregion

        #region UpdateChase - 쫓을 대상이 있으면: 닿으면 멈춰서 준비 → 때림 (준비는 상태 이상 공격 빠르기로 흐르고 빙결이면 안 돌아봄. 준비를 시작하기 바로 전에 할 기믹이 있으면 그것부터), 아니면 쫓아감. 때리는 순간 그 사람이 다른 몬스터에게 잡혀 숨겨졌으면 헛침. 남은 대상이 잡고 있는 사람뿐이면 제자리에 있음 (몸속에 있는 사람은 못 때림)
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateChase(float dt)
        {
            if (!KeepTarget(dt)) return;
            if (_target == Held)
            {
                _wind = 0f;
                Halt();
                return;
            }
            // 대상까지 평면 벡터
            Vector3 to = _target.transform.position - transform.position;
            to.y = 0f;
            // 대상까지 거리 (높이도 넣음. 벼랑 위아래로는 못 때리고 돌아서 감)
            float distance = DistanceTo(_target.transform.position);
            // 닿는 거리
            float reach = Reach(_target);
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
                    if (_target.Cover != FieldCover.Inside) _target.TakeDamage(Monster.Damage, _unit);
                }
                else if (_cooldown <= 0f)
                {
                    Choose();
                    if (_gimmick == null) _wind = WindUpSeconds;
                }
                return;
            }
            if (_wind > 0f && distance > reach + WindCancelMargin) _wind = 0f;
            if (_repath > 0f) return;
            _repath = RepathSeconds;
            MoveTo(_target.transform.position, Speed);
        }
        #endregion

        #region Reach - 그 몸을 때릴 수 있는 거리 (v1: 공격 거리 + 대상 반지름 + 자기 반지름 × 0.4)
        /// <param name="target">때릴 몸</param>
        public float Reach(FieldUnitController target) => Monster.AttackRange + target.Radius + _unit.Radius * SelfReachRatio;
        #endregion

        #region PickTarget - 마법사를 노리는 적이고 마법사가 26m 안에 있으면 마법사, 아니면 가장 가까운 파티 몸 (46m 안. 변이한 지역에 사는 몬스터는 그 안에서만). 없으면 null. 다른 몬스터에게 잡혀 숨겨진 사람은 마법사든 모험가든 안 고름
        FieldUnitController PickTarget()
        {
            // 마법사 몸
            FieldUnitController player = _service.Player;
            if (_focusMage && player.IsAlive && player.Cover != FieldCover.Inside && (player.transform.position - transform.position).sqrMagnitude <= MageFocusDistance * MageFocusDistance)
                return player;
            return _service.Nearest(FieldTeam.Party, transform.position, GiveUpDistance, OnlyInMutatedArea, Leashed);
        }
        #endregion

        #region GiveUp - 쫓기나 피하기를 그만두고 그 자리를 집으로 삼아 쉼 (변이한 지역에 사는 몬스터와 하늘에 뜬 몬스터는 원래 집으로, 때마다 있을 곳이 있는 몬스터는 그리로 돌아감)
        public void GiveUp()
        {
            _state = EnemyState.Idle;
            Spotted = false;
            _target = null;
            _wind = 0f;
            _provoked = false;
            Scheme = WildScheme.None;
            Calm();
            if (_haunt == null && !_livesInMutatedArea && !IsAloft) _home = transform.position;
            _settled = false;
            _cry = 0f;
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
