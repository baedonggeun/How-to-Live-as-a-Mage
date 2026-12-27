using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    // 기믹: 프리팹에 붙은 기믹을 위에서부터 보고 지금 할 수 있는 첫 기믹 하나를 돌림. 기믹이 몸에게 묻고 시키는 것도 여기 (Noticed·Recheck·Walk·Escape·Dash·Turn·BeginStep…)
    public sealed partial class EnemyController
    {
        /// <summary>바라볼 쪽과 이 각도 안이면 다 돌아선 것 (도)</summary>
        const float TurnedAngle = 10f;

        /// <summary>곧게 갈 수 있는지 볼 때 봐주는 거리 (m). 나무·바위 둘레는 길찾기 바닥이 몸 반지름만큼 비어 있어서, 그 옆에 선 사람은 조금 못 미쳐 막힌 것으로 나옴</summary>
        const float ClearMargin = 1f;

        /// <summary>달아날 곳을 찾을 때 한 번에 내다보는 거리 (m)</summary>
        const float EscapeAhead = 12f;

        /// <summary>달아날 곳을 길찾기 바닥에 붙일 때 찾는 거리 (m)</summary>
        const float EscapeSample = 3f;

        /// <summary>이만큼 멀어지는 쪽이 있으면 더 안 찾고 그쪽으로 달아남 (내다보는 거리 대비)</summary>
        const float EscapeEnough = 0.5f;

        /// <summary>달아날 쪽을 찾는 차례 (도. 가려던 쪽부터, 막혔으면 옆)</summary>
        static readonly float[] EscapeAngles = { 0f, 45f, -45f, 90f, -90f, 135f, -135f };

        /// <summary>붙은 기믹 (프리팹에 붙인 차례 = 고르는 차례. 없으면 기본 행동만 함)</summary>
        EnemyGimmick[] _gimmicks;

        /// <summary>지금 하는 기믹 (없으면 null, 기본 행동을 함)</summary>
        EnemyGimmick _gimmick;

        /// <summary>무리의 어른인지 (부모 늑대·어른 멧돼지)</summary>
        public bool IsLeader => _leader;

        /// <summary>알아챈 사람 (쫓거나, 피해 달아날 사람). 아직 못 알아챘거나 쫓기를 그만뒀으면 null</summary>
        public FieldUnitController Noticed => _state == EnemyState.Chase && _target != null && _target.IsAlive ? _target : null;

        /// <summary>길을 다시 구할 때인지 (0.25초마다. 단계를 막 시작했으면 바로)</summary>
        public bool WalkDue => _repath <= 0f;

        /// <summary>파티와 싸우는 중인지 (쫓는 중. 달아나기처럼 안 싸우는 기믹을 하는 중이거나 꾀를 부리는 중이면 아님)</summary>
        bool Fighting => _state == EnemyState.Chase && (_gimmick == null ? Scheme == WildScheme.None : _gimmick.Fights);

        #region BindGimmicks - 붙은 기믹에 몸과 현장 규칙을 넘김 (태어날 때, 다시 일어날 때)
        void BindGimmicks()
        {
            Spotted = false;
            foreach (EnemyGimmick gimmick in _gimmicks) gimmick.Bind(this, _service);
        }
        #endregion

        #region UpdateGimmick - 붙은 기믹마다 늘 흐르는 것을 돌리고, 살필 차례면 기믹을 고름. 하는 기믹이 있으면 대상을 다시 고르거나 알아채기를 한 뒤 기믹을 돌림 (숨어 다가가다 덮치면 그때부터 싸우는 중). 기믹을 했으면 true (기본 행동을 안 함)
        /// <param name="dt">프레임 시간 (초)</param>
        bool UpdateGimmick(float dt)
        {
            foreach (EnemyGimmick gimmick in _gimmicks) gimmick.Flow(dt);
            if (Sensing) Choose();
            if (_gimmick == null) return false;
            if (_state == EnemyState.Chase) KeepTarget(dt);
            else TryNotice();
            if (!_gimmick.Tick(dt)) EndGimmick();
            else SetEngaged(Fighting);
            return true;
        }
        #endregion

        #region Choose - 위에서부터 보고 지금 할 수 있는 첫 기믹으로 넘어감. 하는 기믹까지 내려오면 그대로 둠 (더 위의 것만 끼어듦). 못 넘어가는 중(달리기 시작한 돌진)이면 안 고름
        void Choose()
        {
            if (_gimmick != null && _gimmick.Locked) return;
            foreach (EnemyGimmick gimmick in _gimmicks)
            {
                if (gimmick == _gimmick) return;
                if (!gimmick.CanStart()) continue;
                StartGimmick(gimmick);
                return;
            }
        }
        #endregion

        #region Recheck - 살필 차례를 안 기다리고 다음 프레임에 기믹을 다시 고르게 함 (크게 맞아 바로 나동그라질 때)
        public void Recheck() => _senseLeft = 0f;
        #endregion

        #region StartGimmick - 하던 기믹·때리기 준비를 그만두고, 잡고 있던 사람을 놓고(잡은 채로 다른 기믹도 하는 종은 안 놓음), 이 기믹을 시작함
        /// <param name="gimmick">시작할 기믹</param>
        void StartGimmick(EnemyGimmick gimmick)
        {
            if (_gimmick != null) _gimmick.Exit();
            if (!_carries) LetGo();
            _gimmick = gimmick;
            _wind = 0f;
            gimmick.Enter();
            SetEngaged(Fighting);
        }
        #endregion

        #region EndGimmick - 하던 기믹을 끝내고, 잡고 있던 사람을 놓고(잡은 채로 다른 기믹도 하는 종은 안 놓음), 다음 프레임에 다시 고름 (하는 기믹이 없으면 아무 일 없음)
        void EndGimmick()
        {
            if (_gimmick == null) return;
            // 끝내는 기믹
            EnemyGimmick ended = _gimmick;
            _gimmick = null;
            ended.Exit();
            if (!_carries) LetGo();
            BeginStep(EnemyPose.Stand);
            _senseLeft = 0f;
            SetEngaged(Fighting);
        }
        #endregion

        #region BeginStep - 기믹이 단계 하나를 시작함: 그 단계의 자세를 짓고, 길과 나는 높이를 바로 다시 구하게 함
        /// <param name="pose">이 단계의 자세</param>
        public void BeginStep(EnemyPose pose)
        {
            _pose = pose;
            _repath = 0f;
            _floor = float.NegativeInfinity;
        }
        #endregion

        #region Walk - 그 곳으로 걸어감 (매 프레임 불러도 길은 WalkDue일 때만 다시 구함). 속도는 상태 이상 이동 빠르기를 곱함
        /// <param name="point">갈 곳</param>
        /// <param name="speed">속도 (m/s, 상태 이상 배율 전)</param>
        public void Walk(Vector3 point, float speed)
        {
            if (!WalkDue) return;
            _repath = RepathSeconds;
            MoveTo(point, speed);
        }
        #endregion

        #region Escape - 그 사람에게서 달아날 곳. 가려던 쪽부터 보고, 막혔으면 옆을 보고, 다 막혔으면 그중 가장 멀어지는 곳
        /// <param name="threat">피할 사람 자리</param>
        /// <param name="away">가려는 방향 (높이는 뺌)</param>
        public Vector3 Escape(Vector3 threat, Vector3 away)
        {
            away.y = 0f;
            away = away.sqrMagnitude > 0f ? away.normalized : -transform.forward;
            // 지금 자리, 지금 벌어진 거리에 더해 이만큼이면 넉넉함
            Vector3 from = transform.position;
            float enough = FlatDistance(threat) + EscapeAhead * EscapeEnough;
            // 고른 곳과 그때 벌어지는 거리
            Vector3 best = from;
            float bestGap = 0f;
            foreach (float angle in EscapeAngles)
            {
                if (!NavMesh.SamplePosition(from + Quaternion.AngleAxis(angle, Vector3.up) * away * EscapeAhead, out NavMeshHit hit, EscapeSample, NavMesh.AllAreas)) continue;
                // 그 곳으로 가면 벌어지는 거리
                float gap = Vector3.ProjectOnPlane(hit.position - threat, Vector3.up).magnitude;
                if (gap <= bestGap) continue;
                best = hit.position;
                bestGap = gap;
                if (gap >= enough) break;
            }
            return best;
        }
        #endregion

        #region Dash - 길을 안 찾고 이번 프레임에 곧게 offset만큼 감 (돌진, 덮치기). 나무·바위·벽에 막히면 그 앞까지만 가고 false
        /// <param name="offset">갈 거리·방향 (월드)</param>
        public bool Dash(Vector3 offset)
        {
            if (!_agent.isOnNavMesh) return false;
            // 지금 자리
            Vector3 from = transform.position;
            // 막혔는지
            bool blocked = NavMesh.Raycast(from, from + offset, out NavMeshHit hit, NavMesh.AllAreas);
            _agent.Move(blocked ? hit.position - from : offset);
            return !blocked;
        }
        #endregion

        #region Turn - 제자리에서 그쪽으로 돌아섬 (상태 이상 공격 빠르기를 곱함, 빙결이면 안 돎). 다 돌아섰으면 true
        /// <param name="direction">바라볼 방향 (높이는 뺌)</param>
        /// <param name="speed">도는 속도 (도/초)</param>
        /// <param name="dt">프레임 시간 (초)</param>
        public bool Turn(Vector3 direction, float speed, float dt)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return true;
            // 바라볼 쪽
            Quaternion goal = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, speed * _unit.AttackRate * dt);
            return Quaternion.Angle(transform.rotation, goal) <= TurnedAngle;
        }
        #endregion

        #region IsClear - 그 곳까지 나무·바위·벽에 안 막히고 곧게 갈 수 있는지
        /// <param name="point">볼 곳 (사람이 선 자리)</param>
        public bool IsClear(Vector3 point) =>
            !NavMesh.Raycast(transform.position, point, out NavMeshHit hit, NavMesh.AllAreas) || FlatDistance(point) - hit.distance <= ClearMargin;
        #endregion
    }
}
