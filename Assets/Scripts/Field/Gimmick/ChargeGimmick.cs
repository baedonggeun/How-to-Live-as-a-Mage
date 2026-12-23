using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '돌진' (어른 멧돼지·오크 멧돼지 기수): 파티를 알아채거나 맞으면 서서 땅을 긁고(준비), 그때 보던 쪽으로 곧게 달려 스친 사람을 들이받은(때리기) 다음, 지나쳐 멈추거나 나무·바위·벽에 박히고(후딜) 돌아서서 다시 땅을 긁음. 멧돼지는 그 사람이 있는 쪽을 보고, 기수는 그대로 걸어갈 곳을 앞질러 봄. 달리기 시작하면 방향을 못 바꾸고 다른 기믹으로도 못 넘어감. 닿지 못할 만큼 멀거나 사이가 막혀 있으면 안 함 (그동안은 기본 행동으로 쫓아감)</summary>
    public sealed partial class ChargeGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum ChargeStep
        {
            /// <summary>땅 긁기 (준비)</summary>
            Scrape,

            /// <summary>곧게 달리기 (때리기)</summary>
            Run,

            /// <summary>지나쳐 멈추기 (후딜)</summary>
            Pass,

            /// <summary>나무에 박히기 (긴 후딜)</summary>
            Stuck,

            /// <summary>돌아서기</summary>
            Turn,
        }

        /// <summary>땅을 긁으면서 사람 쪽으로 도는 속도 (도/초)</summary>
        const float AimSpeed = 360f;

        /// <summary>후딜 뒤에 돌아서는 속도 (도/초)</summary>
        const float TurnSpeed = 240f;

        /// <summary>땅을 긁는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _windSeconds = 1f;

        /// <summary>달리는 속도 (m/s, 상태 이상 배율 전)</summary>
        [SerializeField, Min(0.1f)] float _runSpeed = 12f;

        /// <summary>한 번에 달리는 거리 (m). 이보다 먼 사람에게는 안 달림</summary>
        [SerializeField, Min(1f)] float _runDistance = 20f;

        /// <summary>지나쳐 멈췄을 때 빈틈 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _passSeconds = 2f;

        /// <summary>나무·바위·벽에 박혔을 때 빈틈 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _stuckSeconds = 3f;

        /// <summary>두 몸 반지름에 더해 이만큼 가까이 스쳐도 받힘 (m)</summary>
        [SerializeField, Min(0f)] float _hitMargin = 0.2f;

        /// <summary>걷는 사람이 그대로 걸어갈 곳을 앞질러 겨누는지. 끄면 지금 있는 쪽으로 달림</summary>
        [SerializeField] bool _leads;

        /// <summary>스친 사람을 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _near = new();

        /// <summary>이번에 달리면서 이미 받은 사람 (한 번만 맞음)</summary>
        readonly List<FieldUnitController> _hit = new();

        /// <summary>받을 사람이 걷는 속도 재기</summary>
        readonly WalkDetector _walk = new();

        /// <summary>지금 단계</summary>
        ChargeStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>더 달릴 거리 (m)</summary>
        float _runLeft;

        /// <summary>달리는 방향 (평면, 길이 1)</summary>
        Vector3 _direction;

        /// <summary>달리는 중에는 더 위의 기믹으로 못 넘어감</summary>
        public override bool Locked => _step == ChargeStep.Run;

        #region CanStart - 파티를 알아챘고, 발이 안 묶였고, 한 번에 달려서 닿을 거리이고, 사이가 안 막혔는지
        public override bool CanStart()
        {
            // 알아챈 사람
            FieldUnitController noticed = Body.Noticed;
            return noticed != null && Body.Unit.MoveScale > 0f
                && Body.FlatDistance(noticed.transform.position) <= _runDistance && Body.IsClear(noticed.transform.position);
        }
        #endregion

        #region Enter - 땅 긁기부터 (걷는 속도는 다음에 살필 때부터 잼)
        public override void Enter()
        {
            _walk.Begin(Body.Noticed);
            Begin(ChargeStep.Scrape, EnemyPose.Ready, _windSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(ChargeStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 준비·후딜은 상태 이상 공격 빠르기로 흐름. 다 돌아섰거나, 땅을 긁다가 받을 사람이 없어지면 끝 (끝나면 몸이 다시 골라서 이어 돌진함)
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (_step == ChargeStep.Run)
            {
                Run(dt);
                return true;
            }
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            // 받을 사람 (후딜 중에는 없어져도 후딜을 다 채움)
            FieldUnitController noticed = Body.Noticed;
            switch (_step)
            {
                case ChargeStep.Scrape:
                    if (noticed == null) return false;
                    Aim(noticed, dt);
                    if (_left > 0f) return true;
                    if (Body.Unit.MoveScale <= 0f) return false;
                    BeginRun();
                    return true;
                case ChargeStep.Turn:
                    return noticed != null && !Body.Turn(noticed.transform.position - Body.transform.position, TurnSpeed, dt);
                default:
                    if (_left <= 0f) Begin(ChargeStep.Turn, EnemyPose.Stand, 0f);
                    return true;
            }
        }
        #endregion

        #region Aim - 받을 사람 쪽으로 돎. 앞질러 겨누는 종이면 그 사람이 그대로 걸어가다 받힐 곳으로 (한 번에 달려서 못 닿으면 지금 있는 쪽으로)
        /// <param name="person">받을 사람</param>
        /// <param name="dt">프레임 시간 (초)</param>
        void Aim(FieldUnitController person, float dt)
        {
            // 받을 사람까지
            Vector3 to = person.transform.position - Body.transform.position;
            if (_leads)
            {
                _walk.Look(person, Body.Sensing, dt);
                // 지금 달리는 빠르기 (m/s), 지금 달리면 받히는 때 (초)
                float speed = _runSpeed * Body.Unit.MoveScale;
                float seconds = GimmickCalculator.MeetSeconds(to, _walk.Velocity, speed, Body.Unit.Radius + person.Radius);
                if (seconds * speed <= _runDistance) to += _walk.Velocity * seconds;
            }
            Body.Turn(to, AimSpeed, dt);
        }
        #endregion

        #region BeginRun - 지금 보는 쪽으로 달리기 시작 (방향은 여기서 정해지고 안 바뀜)
        void BeginRun()
        {
            _hit.Clear();
            _runLeft = _runDistance;
            _direction = Vector3.ProjectOnPlane(Body.transform.forward, Vector3.up).normalized;
            Begin(ChargeStep.Run, EnemyPose.Strike, 0f);
        }
        #endregion

        #region Run - 곧게 달리며 스친 사람을 들이받음. 다 달렸거나 발이 묶이면 멈추고, 나무·바위·벽에 막히면 박힘
        /// <param name="dt">프레임 시간 (초)</param>
        void Run(float dt)
        {
            // 이번 프레임에 갈 거리 (다 달렸거나 발이 묶였으면 0)
            float distance = Mathf.Min(_runSpeed * Body.Unit.MoveScale * dt, _runLeft);
            if (distance <= 0f)
            {
                Begin(ChargeStep.Pass, EnemyPose.Recover, _passSeconds);
                return;
            }
            // 가기 전 자리
            Vector3 from = Body.transform.position;
            // 안 막히고 갔는지
            bool passed = Body.Dash(_direction * distance);
            _runLeft -= distance;
            Hit(from, Body.transform.position);
            if (!passed) Begin(ChargeStep.Stuck, EnemyPose.Stuck, _stuckSeconds);
        }
        #endregion

        #region Hit - 이번 프레임에 지난 자리에 몸이 닿은 사람을 들이받음 (한 번 달릴 때 같은 사람은 한 번만)
        /// <param name="from">가기 전 자리</param>
        /// <param name="to">간 자리</param>
        void Hit(Vector3 from, Vector3 to)
        {
            Field.FindInRadius(FieldTeam.Party, (from + to) * 0.5f, (to - from).magnitude * 0.5f + Body.Unit.Radius + _hitMargin, _near);
            foreach (FieldUnitController unit in _near)
            {
                if (_hit.Contains(unit)) continue;
                _hit.Add(unit);
                unit.TakeDamage(Body.Monster.Damage, Body.Unit);
            }
        }
        #endregion
    }
}
