using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '채 올리기' (와이번·하피): 하늘에서 내려와 한 사람을 발로 채서 높이 오름. 와이번은 그림자로 두 번 지나간 다음 싸움마다 한 번 하고 높은 데서 떨어뜨림. 하피는 둥지로 데려가 내려놓음. 크게 다치면 놓침. 내려오는 마지막에는 방향을 못 바꿔서 옆으로 비키면 헛침. 나무 밑에 있는 사람에게는 못 내려옴</summary>
    public sealed partial class SnatchGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum SnatchStep
        {
            /// <summary>그림자로 지나가기 (예고)</summary>
            Pass,

            /// <summary>머리 위에서 노려보기 (준비)</summary>
            Ready,

            /// <summary>내려와 채기 (때리기)</summary>
            Swoop,

            /// <summary>높이 오르기</summary>
            Lift,

            /// <summary>둥지로 날아가기</summary>
            Carry,

            /// <summary>둥지에 내려놓기</summary>
            SetDown,

            /// <summary>솟아오르기 (후딜)</summary>
            Rise,
        }

        /// <summary>채 갈 사람을 찾는 거리 (m)</summary>
        const float SeekDistance = 40f;

        /// <summary>지나갈 때 그 사람을 이만큼 넘어감 (m)</summary>
        const float PassBeyond = 16f;

        /// <summary>노려보는 동안 그 사람에게서 떨어진 거리와 높이 (m)</summary>
        const float ReadyGap = 7f;
        const float ReadyHeight = 8f;

        /// <summary>내려오다가 이보다 가까워지면 방향을 못 바꿈 (m)</summary>
        const float CommitDistance = 6f;

        /// <summary>둥지 위로 이만큼 높게 날아가서 내려놓음 (m)</summary>
        const float NestLift = 1.5f;

        /// <summary>둥지에 내려놓을 때 내려가는 속도 (m/s)</summary>
        const float SetDownSpeed = 3f;

        /// <summary>그 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>발에 채인 사람이 매달리는 자리 (몸 아래. 그 사람의 발이 오는 곳)</summary>
        [SerializeField] Transform _seat;

        /// <summary>내려오기 전에 그림자로 머리 위를 지나가는 수 (예고)</summary>
        [SerializeField, Min(0)] int _passes;

        /// <summary>지나가고 솟아오르는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _height = 12f;

        /// <summary>지나가는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _passSpeed = 15f;

        /// <summary>노려보는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _readySeconds = 0.7f;

        /// <summary>내려오는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _swoopSpeed = 15f;

        /// <summary>내려온 자리에서 이 안에 있으면 채임 (m)</summary>
        [SerializeField, Min(0f)] float _grabRadius = 1.4f;

        /// <summary>채서 오르는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _liftHeight = 10f;

        /// <summary>오르는 시간 (초)</summary>
        [SerializeField, Min(0.1f)] float _liftSeconds = 5f;

        /// <summary>둥지로 데려가는지. 끄면 다 오른 데서 떨어뜨림</summary>
        [SerializeField] bool _toNest;

        /// <summary>둥지에서 이 안에 있는 사람은 안 챔 (m)</summary>
        [SerializeField, Min(0f)] float _nestRadius = 6f;

        /// <summary>둥지로 나는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _carrySpeed = 8f;

        /// <summary>솟아오르는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _riseSeconds = 2f;

        /// <summary>싸움마다 한 번만 하는지</summary>
        [SerializeField] bool _once;

        /// <summary>한 번 하고 나서 무리가 다시 채기까지 쉬는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _restSeconds;

        /// <summary>둘레 사람과 무리를 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _people = new();
        readonly List<EnemyController> _pack = new();

        /// <summary>지금 단계</summary>
        SnatchStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>더 지나갈 수</summary>
        int _passesLeft;

        /// <summary>날아갈 곳 (단계마다)</summary>
        Vector3 _goal;

        /// <summary>채 갈 사람</summary>
        FieldUnitController _prey;

        /// <summary>둥지 (태어난 자리)</summary>
        Vector3 _nest;

        /// <summary>이번 싸움에서 했는지</summary>
        bool _done;

        /// <summary>마지막으로 끝난 시각 (게임 시간, 초)</summary>
        float _endedAt = float.NegativeInfinity;

        /// <summary>지금 채러 가거나 채 가는 중인지 (무리에서 하나만 함)</summary>
        public bool IsSnatching { get; private set; }

        /// <summary>매달린 사람의 발에서 몸까지 높이 (m)</summary>
        float Hang => Body.transform.position.y - _seat.position.y;

        #region Bind - 태어난 자리를 둥지로 삼고, 싸움이 끝나는지 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            _nest = body.transform.position;
            _done = false;
            field.CombatChanged += OnCombatChanged;
        }
        #endregion

        #region CanStart - 하늘에 있고, 이번 싸움에서 아직 안 했고, 무리에서 노래하거나 채 가는 것이 없고, 채 갈 사람이 있는지
        public override bool CanStart() => Body.IsAloft && Body.Noticed != null && !_done && !PackBusy() && PickPrey() != null;
        #endregion

        #region PackBusy - 무리에 노래하거나 채 가는 것이 있거나, 채 간 지 얼마 안 됐는지
        bool PackBusy()
        {
            Field.FindPack(Body, EnemyController.GiveUpDistance, _pack);
            foreach (EnemyController mate in _pack)
            {
                if (mate.TryGetComponent(out SnatchGimmick snatch) && (snatch.IsSnatching || Time.time - snatch._endedAt < _restSeconds)) return true;
                if (mate.TryGetComponent(out SongGimmick song) && song.IsSinging) return true;
            }
            return false;
        }
        #endregion

        #region PickPrey - 가장 가까운, 내려가 챌 수 있는 사람 (없으면 null)
        FieldUnitController PickPrey()
        {
            Field.FindInRadius(FieldTeam.Party, Body.transform.position, SeekDistance, _people);
            // 고른 사람과 거리
            FieldUnitController best = null;
            float bestDistance = float.MaxValue;
            foreach (FieldUnitController person in _people)
            {
                float distance = Body.FlatDistance(person.transform.position);
                if (distance >= bestDistance || !CanTake(person)) continue;
                best = person;
                bestDistance = distance;
            }
            return best;
        }
        #endregion

        #region CanTake - 그 사람에게 내려갈 수 있는지: 살아 있고, 안 잡혔고, 나무 밑이 아니고, 둥지에 있지 않음
        /// <param name="person">채 갈 사람</param>
        bool CanTake(FieldUnitController person)
        {
            if (person == null || !person.IsAlive || person.IsHeld || Field.IsUnderTree(person.transform.position)) return false;
            return !_toNest || (person.transform.position - _nest).sqrMagnitude > _nestRadius * _nestRadius;
        }
        #endregion

        #region Enter - 채 갈 사람을 정하고, 그림자로 지나가거나 바로 노려보기부터
        public override void Enter()
        {
            IsSnatching = true;
            _prey = PickPrey();
            _passesLeft = _passes;
            if (_passesLeft > 0) StartPass();
            else Begin(SnatchStep.Ready, EnemyPose.Low, _readySeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">시작할 단계</param>
        /// <param name="pose">그 단계의 자세</param>
        /// <param name="seconds">그 단계의 시간 (초)</param>
        void Begin(SnatchStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region StartPass - 그 사람 머리 위를 지나 맞은편 하늘로 가기 시작
        void StartPass()
        {
            _passesLeft--;
            // 그 사람 쪽 (바로 위면 앞쪽)
            Vector3 way = Vector3.ProjectOnPlane(_prey.transform.position - Body.transform.position, Vector3.up);
            if (way.sqrMagnitude < 1f) way = Body.transform.forward;
            _goal = _prey.transform.position + way.normalized * PassBeyond + Vector3.up * _height;
            Begin(SnatchStep.Pass, EnemyPose.Stand, 0f);
        }
        #endregion

        #region StartRise - 놓고(떠 있으면 거기서 떨어짐) 솟아오르기 (후딜)
        void StartRise()
        {
            Body.LetGo();
            _goal = FieldService.Below(Body.transform.position) + Vector3.up * _height;
            Begin(SnatchStep.Rise, EnemyPose.Warn, _riseSeconds);
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 다 솟아올랐으면 끝. 땅에 떨어졌으면 끝
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (!Body.IsAloft) return false;
            _left -= dt * Body.Unit.AttackRate;
            switch (_step)
            {
                case SnatchStep.Pass:
                    if (!Body.Fly(_goal, _passSpeed, dt)) return true;
                    if (!CanTake(_prey)) StartRise();
                    else if (_passesLeft > 0) StartPass();
                    else Begin(SnatchStep.Ready, EnemyPose.Low, _readySeconds);
                    return true;
                case SnatchStep.Ready:
                    Stalk(dt);
                    return true;
                case SnatchStep.Swoop:
                    Swoop(dt);
                    return true;
                case SnatchStep.Rise:
                    Body.Fly(_goal, _height / Mathf.Max(0.1f, _riseSeconds), dt);
                    return _left > 0f;
                default:
                    Haul(dt);
                    return true;
            }
        }
        #endregion

        #region Stalk - 그 사람 머리 위 앞에서 노려봄. 다 노려봤으면 내려오고, 못 내려가게 됐으면 솟아오름
        /// <param name="dt">이번 프레임 시간 (초)</param>
        void Stalk(float dt)
        {
            if (!CanTake(_prey))
            {
                StartRise();
                return;
            }
            // 그 사람 자리, 거기서 이 몸 쪽으로 물러난 머리 위
            Vector3 at = _prey.transform.position;
            bool there = Body.Fly(GimmickCalculator.Orbit(at, Body.transform.position, ReadyGap, 0f) + Vector3.up * ReadyHeight, _swoopSpeed, dt);
            Body.Turn(at - Body.transform.position, TurnSpeed, dt);
            if (!there) _left = Mathf.Max(_left, dt);
            if (_left > 0f) return;
            _done = _once;
            _goal = at;
            Begin(SnatchStep.Swoop, EnemyPose.Strike, 0f);
        }
        #endregion

        #region Swoop - 그 사람에게 내려옴 (가까워지면 방향을 못 바꿈). 닿은 자리에 그 사람이 있으면 채서 오르고, 아니면 헛침
        /// <param name="dt">이번 프레임 시간 (초)</param>
        void Swoop(float dt)
        {
            if (_prey == null)
            {
                StartRise();
                return;
            }
            if ((_goal - Body.transform.position).sqrMagnitude > CommitDistance * CommitDistance) _goal = _prey.transform.position;
            if (Field.IsUnderTree(_goal))
            {
                StartRise();
                return;
            }
            if (!Body.Fly(_goal + Vector3.up * Hang, _swoopSpeed, dt)) return;
            // 닿은 자리에서 그 사람까지
            float gap = Vector3.ProjectOnPlane(_prey.transform.position - Body.transform.position, Vector3.up).magnitude;
            if (gap > _grabRadius || !Body.Grab(_prey, _seat, false))
            {
                StartRise();
                return;
            }
            _goal = Body.transform.position + Vector3.up * _liftHeight;
            Begin(SnatchStep.Lift, EnemyPose.Warn, 0f);
        }
        #endregion

        #region Haul - 채서 오르고, 떨어뜨리거나 둥지로 날아가 내려놓음. 크게 다치면 놓치고 솟아오름
        /// <param name="dt">이번 프레임 시간 (초)</param>
        void Haul(float dt)
        {
            if (!Body.StillHolds() || Body.IsWounded)
            {
                StartRise();
                return;
            }
            switch (_step)
            {
                case SnatchStep.Lift:
                    if (!Body.Fly(_goal, _liftHeight / _liftSeconds, dt)) return;
                    if (!_toNest)
                    {
                        StartRise();
                        return;
                    }
                    _goal = _nest + Vector3.up * (Hang + NestLift);
                    Begin(SnatchStep.Carry, EnemyPose.Stand, 0f);
                    return;
                case SnatchStep.Carry:
                    if (!Body.Fly(_goal, _carrySpeed, dt)) return;
                    _goal = _nest + Vector3.up * Hang;
                    Begin(SnatchStep.SetDown, EnemyPose.Stand, 0f);
                    return;
                default:
                    if (Body.Fly(_goal, SetDownSpeed, dt)) StartRise();
                    return;
            }
        }
        #endregion

        #region Exit - 끝난 때를 적음 (무리가 바로 또 채러 가지 않게)
        public override void Exit()
        {
            IsSnatching = false;
            _endedAt = Time.time;
        }
        #endregion

        #region OnCombatChanged - 싸움이 끝났으면 다음 싸움에서 다시 할 수 있음
        /// <param name="inCombat">싸우는 중인지</param>
        void OnCombatChanged(bool inCombat)
        {
            if (!inCombat) _done = false;
        }
        #endregion

        #region Unlisten - 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Field != null) Field.CombatChanged -= OnCombatChanged;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠
        void OnDestroy() => Unlisten();
        #endregion
    }
}
