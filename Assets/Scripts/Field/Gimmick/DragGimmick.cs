using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '끌고 가기' (거대 거미): 굴 둘레의 나무 위에서 기다리다가, 맨 앞 사람이 그 밑을 지나면 떨어져 거미줄로 감고 굴로 끌고 가 묶어 둠. 끌려가는 사람이 풀려고 하거나 주문으로 때리면 멈춰 서서 물고 다시 끔. 크게 다치거나 거미줄이 타면 놓고 멈칫함. 무리에서 한 번에 하나만 함</summary>
    public sealed partial class DragGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum DragStep
        {
            /// <summary>웅크리기 (준비)</summary>
            Ready,

            /// <summary>나무 위에서 떨어지기 (준비)</summary>
            Fall,

            /// <summary>거미줄로 감기 (때리기)</summary>
            Wrap,

            /// <summary>굴로 끌고 가기</summary>
            Haul,

            /// <summary>멈춰 서서 물려고 하기 (준비)</summary>
            Rear,

            /// <summary>물고 난 빈틈 (후딜)</summary>
            Bite,

            /// <summary>묶어 두기</summary>
            Tie,

            /// <summary>멈칫하기 (후딜. 헛쳤거나 놓쳤을 때)</summary>
            Stun,
        }

        /// <summary>맨 앞 사람을 고를 때 굴 어귀에서 보는 거리 (m)</summary>
        const float FrontDistance = 30f;

        /// <summary>떨어지다가 이보다 가까워지면 방향을 못 바꿈 (m)</summary>
        const float CommitDistance = 2.5f;

        /// <summary>걷는 사람은 떨어지는 동안 갈 거리에서 이만큼 앞을 겨눔 (반이면 그대로 걸어가도, 멈춰 서도 감김)</summary>
        const float LeadPart = 0.5f;

        /// <summary>묶는 자리에 다 온 것으로 칠 거리 (m)</summary>
        const float ArriveDistance = 1.2f;

        /// <summary>묶는 자리에 벌써 사람이 있는 것으로 칠 거리 (m)</summary>
        const float TakenDistance = 1.5f;

        /// <summary>끌려오는 사람이 붙는 자리 (몸 뒤 땅바닥)</summary>
        [SerializeField] Transform _seat;

        /// <summary>감는 거미줄 프리팹</summary>
        [SerializeField] CocoonController _cocoon;

        /// <summary>이 거리 안을 지나는 사람 위로 떨어짐 (m, 평면)</summary>
        [SerializeField, Min(0f)] float _reach = 3f;

        /// <summary>웅크리는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _readySeconds = 0.3f;

        /// <summary>떨어지는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _fallSpeed = 9f;

        /// <summary>이보다 빨리 움직이는 사람은 떨어지면서 못 따라감 (m/s. 걸으면 감기고 뛰면 피함)</summary>
        [SerializeField, Min(0f)] float _leadSpeed = 7f;

        /// <summary>떨어진 자리에서 이 안에 있으면 감김 (m)</summary>
        [SerializeField, Min(0f)] float _grabRadius = 1.3f;

        /// <summary>감는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _wrapSeconds = 0.7f;

        /// <summary>끌고 가는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _haulSpeed = 3.4f;

        /// <summary>끌다가 물 때 몸을 드는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _rearSeconds = 0.45f;

        /// <summary>물고 난 빈틈 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _biteSeconds = 0.6f;

        /// <summary>굴에 묶는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _tieSeconds = 1f;

        /// <summary>헛쳤거나 놓쳤을 때 멈칫하는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _stunSeconds = 1.2f;

        /// <summary>어귀 둘레 사람과 무리를 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _people = new();
        readonly List<EnemyController> _pack = new();

        /// <summary>덮칠 사람의 걸음을 잼</summary>
        readonly WalkDetector _walk = new();

        /// <summary>지금 단계</summary>
        DragStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>사는 굴</summary>
        DenView _den;

        /// <summary>덮칠 사람</summary>
        FieldUnitController _prey;

        /// <summary>떨어질 자리, 그다음에는 묶을 자리</summary>
        Vector3 _goal;

        /// <summary>떨어질 자리까지 다 왔는지 (남은 것은 땅에 서는 것뿐)</summary>
        bool _reached;

        /// <summary>이 기믹을 하는 중인지 (무리에서 하나만 함)</summary>
        bool _busy;

        /// <summary>사람을 끌고 가는 중인지</summary>
        public bool IsHauling => Body != null && Body.Held != null;

        /// <summary>떨어지고 감는 동안은 다른 기믹으로 못 넘어감</summary>
        public override bool Locked => _step is DragStep.Ready or DragStep.Fall or DragStep.Wrap;

        #region Bind - 사는 굴을 찾음 (태어난 자리에서 가장 가까운 굴)
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _den = field.NearestDen(body.transform.position);
        }
        #endregion

        #region CanStart - 나무 위에 있고, 무리에 끌고 가는 것이 없고, 맨 앞 사람이 바로 밑을 지나는지
        public override bool CanStart() => Body.IsAloft && _den != null && !PackBusy() && PickPrey() != null;
        #endregion

        #region PackBusy - 무리에 이 기믹을 하는 것이 있는지
        bool PackBusy()
        {
            Field.FindPack(Body, EnemyController.GiveUpDistance, _pack);
            foreach (EnemyController mate in _pack)
                if (mate != Body && mate.TryGetComponent(out DragGimmick drag) && drag._busy) return true;
            return false;
        }
        #endregion

        #region PickPrey - 굴 어귀에 가장 가까운(맨 앞) 사람이 이 나무 밑이면 그 사람 (아니면 null)
        FieldUnitController PickPrey()
        {
            // 굴 어귀
            Vector3 mouth = _den.Mouth.position;
            Field.FindInRadius(FieldTeam.Party, mouth, FrontDistance, _people);
            // 맨 앞 사람과 어귀까지 거리 제곱
            FieldUnitController front = null;
            float bestSq = float.MaxValue;
            foreach (FieldUnitController person in _people)
            {
                float sq = (person.transform.position - mouth).sqrMagnitude;
                if (person.IsHeld || sq >= bestSq) continue;
                front = person;
                bestSq = sq;
            }
            return front != null && Body.FlatDistance(front.transform.position) <= _reach ? front : null;
        }
        #endregion

        #region Enter - 덮칠 사람을 정하고 웅크리기부터
        public override void Enter()
        {
            _busy = true;
            _reached = false;
            _prey = PickPrey();
            _goal = _prey.transform.position;
            _walk.Begin(_prey);
            Begin(DragStep.Ready, EnemyPose.Low, _readySeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">시작할 단계</param>
        /// <param name="pose">그 단계의 자세</param>
        /// <param name="seconds">그 단계의 시간 (초)</param>
        void Begin(DragStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 묶어 뒀거나, 멈칫하기가 끝났거나, 잡은 사람이 없어졌으면 끝
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            _left -= dt * Body.Unit.AttackRate;
            if (_prey != null && _step is DragStep.Ready or DragStep.Fall) _walk.Look(_prey, Body.Sensing, dt);
            switch (_step)
            {
                case DragStep.Ready:
                    if (_left > 0f) return true;
                    if (_prey != null) _goal = _prey.transform.position;
                    Begin(DragStep.Fall, EnemyPose.Leap, 0f);
                    return true;
                case DragStep.Fall:
                    Fall(dt);
                    return true;
                case DragStep.Stun:
                    Body.Halt();
                    return _left > 0f;
                default:
                    return Haul();
            }
        }
        #endregion

        #region Fall - 그 사람에게 떨어짐 (가까워지면 방향을 못 바꿈). 선 자리에 그 사람이 있으면 거미줄로 감고, 아니면 헛침
        /// <param name="dt">이번 프레임 시간 (초)</param>
        void Fall(float dt)
        {
            if (_prey != null && (_goal - Body.transform.position).sqrMagnitude > CommitDistance * CommitDistance) Aim();
            _reached = _reached || Body.Pounce(_goal, _fallSpeed, dt);
            if (!_reached || !Body.Drop(dt)) return;
            if (_prey == null || _prey.IsHeld || Body.FlatDistance(_prey.transform.position) > _grabRadius)
            {
                Begin(DragStep.Stun, EnemyPose.Spent, _stunSeconds);
                return;
            }
            _prey.Wrap(_cocoon, Field);
            Body.Grab(_prey, _seat, false);
            Begin(DragStep.Wrap, EnemyPose.Strike, _wrapSeconds);
        }
        #endregion

        #region Aim - 떨어질 자리를 그 사람 발밑 땅으로 맞춤. 걷고 있으면 떨어지는 동안 갈 거리의 반만큼 앞 (그대로 걸어가도, 멈춰 서도 감김). 뛰고 있으면 못 따라가서 마지막에 겨눈 자리 그대로
        void Aim()
        {
            // 그 사람 자리와 걸음
            Vector3 at = _prey.transform.position;
            Vector3 walk = _walk.Velocity;
            if (walk.sqrMagnitude > _leadSpeed * _leadSpeed) return;
            _goal = FieldService.Below(at + walk * (LeadPart * Vector3.Distance(at, Body.transform.position) / _fallSpeed));
        }
        #endregion

        #region Haul - 감고, 굴까지 끌고 가고, 묶음. 끌려가는 사람이 가만히 안 있으면 멈춰 서서 묾. 크게 다쳤거나 거미줄이 풀렸으면 놓고 멈칫함. 다 묶었으면 false
        bool Haul()
        {
            if (!Body.StillHolds()) return false;
            // 끌고 가는 사람
            FieldUnitController person = Body.Held;
            if (!person.IsWebbed || Body.IsWounded)
            {
                Body.LetGo();
                Begin(DragStep.Stun, EnemyPose.Spent, _stunSeconds);
                return true;
            }
            if (_step == DragStep.Haul)
            {
                if (person.Cocoon.IsRestless) Begin(DragStep.Rear, EnemyPose.Raise, _rearSeconds);
                else if (Body.FlatDistance(_goal) > ArriveDistance) Body.Walk(_goal, _haulSpeed);
                else Begin(DragStep.Tie, EnemyPose.Ready, _tieSeconds);
                return true;
            }
            Body.Halt();
            if (_left > 0f) return true;
            switch (_step)
            {
                case DragStep.Rear:
                    Begin(DragStep.Bite, EnemyPose.Strike, _biteSeconds);
                    person.TakeDamage(Body.Monster.Damage, Body.Unit);
                    return true;
                case DragStep.Tie:
                    Body.LetGo();
                    person.Cocoon.Tie();
                    return false;
                default:
                    _goal = PickTie();
                    Begin(DragStep.Haul, EnemyPose.Stand, 0f);
                    return true;
            }
        }
        #endregion

        #region PickTie - 묶을 자리: 아직 사람이 안 묶인 첫 자리 (다 찼으면 마지막 자리)
        Vector3 PickTie()
        {
            // 고른 자리
            Vector3 at = _den.transform.position;
            foreach (Transform tie in _den.Ties)
            {
                at = tie.position;
                if (Field.NearestWebbed(at, TakenDistance) == null) break;
            }
            return at;
        }
        #endregion

        #region Exit - 다른 거미가 이어서 할 수 있게 함 (잡고 있던 사람은 몸이 놓음)
        public override void Exit() => _busy = false;
        #endregion
    }
}
