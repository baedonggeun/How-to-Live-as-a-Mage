using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '삼키기' (슬라임, 슬라임 퀸): 알아챈 사람이 닿는 거리에 있으면 부풀었다가 덮쳐서 몸속에 가둠. 가둔 사람은 1분에 정한 비율만큼 체력을 잃음. 불이나 얼음 주문에 맞으면 뱉고, 뱉은 사람도 같이 타거나 얼어붙음. 못 삼켰거나 뱉었으면 퍼져서 잠깐 빈틈이 됨. 자기가 타는 중이거나 얼었으면 못 삼킴. 슬라임은 가두고 가만히 있고, 퀸은 가둔 채로 다른 기믹과 기본 행동을 함 (한 번에 한 사람만)</summary>
    public sealed partial class SwallowGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum SwallowStep
        {
            /// <summary>부풀기</summary>
            Swell,

            /// <summary>덮쳐 삼키기</summary>
            Gulp,

            /// <summary>몸속에 가두기</summary>
            Keep,

            /// <summary>퍼지기</summary>
            Spread,
        }

        /// <summary>부풀면서 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 360f;

        /// <summary>덮치는 속도 (m/s)</summary>
        const float GulpSpeed = 14f;

        /// <summary>덮치기 시작해서 이만큼 지나도 못 닿으면 놓친 것 (초)</summary>
        const float GulpSeconds = 0.4f;

        /// <summary>가둔 사람이 체력을 잃는 간격 (초)</summary>
        const float DrainSeconds = 6f;

        /// <summary>1분 (초)</summary>
        const float MinuteSeconds = 60f;

        /// <summary>가둔 사람이 있을 자리 (몸의 한 곳. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _seat;

        /// <summary>부푸는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _swellSeconds = 0.7f;

        /// <summary>부푸는 동안 닿는 거리보다 이만큼 더 멀어지면 놓침 (m)</summary>
        [SerializeField, Min(0f)] float _missMargin = 0.8f;

        /// <summary>가둔 사람이 1분에 잃는 체력 (최대 체력 대비, 0~1)</summary>
        [SerializeField, Range(0f, 1f)] float _drainPerMinute = 0.1f;

        /// <summary>뱉을 때 앞으로 밀어내는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _spitDistance = 1.5f;

        /// <summary>퍼져 있는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _spreadSeconds = 1f;

        /// <summary>가둔 채로 다른 기믹과 기본 행동을 하는지 (슬라임 퀸). 끄면 뱉을 때까지 가두고 가만히 있음</summary>
        [SerializeField] bool _fightsOn;

        /// <summary>지금 단계</summary>
        SwallowStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>가둔 사람이 다음에 체력을 잃을 때까지 (초)</summary>
        float _drainLeft;

        /// <summary>삼키려는 사람</summary>
        FieldUnitController _prey;

        /// <summary>뱉으면서 그 사람에게 걸 상태 이상 (뱉을 일이 없으면 None)</summary>
        FieldStatus _spit;

        /// <summary>다른 일을 하다가 뱉어서 이제 퍼질 차례인지</summary>
        bool _spat;

        /// <summary>타는 중이거나 얼어서 못 삼키는지</summary>
        bool Sick => Body.Unit.HasStatus(FieldStatus.Burn) || Body.Unit.HasStatus(FieldStatus.Freeze);

        #region Bind - 주문에 맞는지 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            _spat = false;
            body.Unit.SpellHit += OnSpellHit;
        }
        #endregion

        #region Flow - 가둔 채로 다른 일을 하는 종: 뱉을 일이 생겼으면 (뛰어오른 중이면 땅에 내려선 다음에) 뱉고, 아니면 가둔 사람이 체력을 잃음
        /// <param name="dt">프레임 시간 (초)</param>
        public override void Flow(float dt)
        {
            if (!_fightsOn || !Body.StillHolds()) return;
            if (_spit == FieldStatus.None)
            {
                Digest(dt);
                return;
            }
            if (Body.IsAloft) return;
            Spit();
            _spat = true;
            Body.Recheck();
        }
        #endregion

        #region CanStart - 다른 일을 하다가 뱉었거나, 알아챈 사람이 닿는 거리에 있고 아직 아무도 안 가뒀고 타거나 얼지 않았는지
        public override bool CanStart() => _spat || (Body.Noticed != null && Body.Held == null && !Sick && Body.DistanceTo(Body.Noticed.transform.position) <= Body.Reach(Body.Noticed));
        #endregion

        #region Enter - 그 사람을 노리고 부풀기부터. 다른 일을 하다가 뱉었으면 퍼지기만
        public override void Enter()
        {
            if (_spat)
            {
                _spat = false;
                Miss();
                return;
            }
            _prey = Body.Noticed;
            _spit = FieldStatus.None;
            Begin(SwallowStep.Swell, EnemyPose.Swell, _swellSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(SwallowStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 부풀기 → 덮쳐 삼키기 → 몸속에 가두기. 놓쳤거나 뱉었으면 퍼지기. 가둔 사람이 쓰러지거나 다른 데로 옮겨졌으면 바로 끝. 가둔 채로 다른 일을 하는 종은 삼키자마자 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            switch (_step)
            {
                case SwallowStep.Swell:
                    Swell(dt);
                    return true;
                case SwallowStep.Gulp:
                    return Gulp(dt);
                case SwallowStep.Keep:
                    return Keep(dt);
                default:
                    Body.Halt();
                    _left -= dt * Body.Unit.AttackRate;
                    return _left > 0f;
            }
        }
        #endregion

        #region Swell - 그 사람 쪽을 보며 부풂. 다 부풀었을 때 아직 닿으면 덮치고, 멀어졌거나 타거나 얼었으면 놓침
        /// <param name="dt">프레임 시간 (초)</param>
        void Swell(float dt)
        {
            Body.Halt();
            if (Sick || !_prey.IsAlive || _prey.IsHeld)
            {
                Miss();
                return;
            }
            Body.Turn(_prey.transform.position - Body.transform.position, TurnSpeed, dt);
            _left -= dt * Body.Unit.AttackRate;
            if (_left > 0f) return;
            if (Body.DistanceTo(_prey.transform.position) > Body.Reach(_prey) + _missMargin) Miss();
            else Begin(SwallowStep.Gulp, EnemyPose.Swell, GulpSeconds);
        }
        #endregion

        #region Gulp - 그 사람 위로 덮침. 두 몸이 닿으면 몸속에 가두고 (몸통끼리 부딪혀 더는 안 겹침), 시간 안에 못 닿으면 놓침. 가둔 채로 다른 일을 하는 종이 가뒀으면 false
        /// <param name="dt">프레임 시간 (초)</param>
        bool Gulp(float dt)
        {
            Body.Slip(FieldService.Sample(_prey.transform.position), GulpSpeed, dt);
            _left -= dt;
            if (Body.DistanceTo(_prey.transform.position) <= Body.Unit.Radius + _prey.Radius && Body.Grab(_prey, _seat, true, _fightsOn))
            {
                Body.Land();
                _drainLeft = DrainSeconds;
                Begin(SwallowStep.Keep, EnemyPose.Full, 0f);
                return !_fightsOn;
            }
            if (_left > 0f && _prey.IsAlive && !_prey.IsHeld) return true;
            Body.Land();
            Miss();
            return true;
        }
        #endregion

        #region Keep - 제자리에서 가두고 있음. 뱉을 일이 생겼으면 뱉고 퍼짐. 그 사람이 없어졌으면 false
        /// <param name="dt">프레임 시간 (초)</param>
        bool Keep(float dt)
        {
            Body.Halt();
            if (!Body.StillHolds()) return false;
            if (_spit == FieldStatus.None)
            {
                Digest(dt);
                return true;
            }
            Spit();
            Miss();
            return true;
        }
        #endregion

        #region Digest - 가둔 사람이 6초마다 체력을 잃음
        /// <param name="dt">프레임 시간 (초)</param>
        void Digest(float dt)
        {
            _drainLeft -= dt;
            if (_drainLeft > 0f) return;
            _drainLeft += DrainSeconds;
            Body.Held.TakeDamage(Body.Held.MaxHp * _drainPerMinute * DrainSeconds / MinuteSeconds, Body.Unit);
        }
        #endregion

        #region Spit - 가둔 사람을 앞으로 뱉고 같은 상태 이상을 걺
        void Spit()
        {
            // 뱉을 사람
            FieldUnitController person = Body.Held;
            Body.LetGo();
            person.ApplyStatus(_spit, Body.Unit);
            person.Push(Body.transform.forward * _spitDistance);
            _spit = FieldStatus.None;
        }
        #endregion

        #region Miss - 퍼지기 시작 (놓쳤거나 뱉은 다음의 빈틈)
        void Miss() => Begin(SwallowStep.Spread, EnemyPose.Puddle, _spreadSeconds);
        #endregion

        #region Exit - 덮치던 중이면 길찾기 바닥으로 돌아옴 (슬라임이 가둔 사람은 몸이 놓음)
        public override void Exit()
        {
            if (_step == SwallowStep.Gulp) Body.Land();
            _step = SwallowStep.Spread;
        }
        #endregion

        #region OnSpellHit - 사람을 가둔 채 얼거나 불 주문에 맞으면 뱉게 함
        /// <param name="unit">맞은 몸 (이 적)</param>
        /// <param name="element">주문 원소</param>
        /// <param name="source">쓴 몸</param>
        void OnSpellHit(FieldUnitController unit, SpellElement element, FieldUnitController source)
        {
            if (Body.Held == null) return;
            if (unit.HasStatus(FieldStatus.Freeze)) _spit = FieldStatus.Freeze;
            else if ((element & SpellElement.Fire) != 0) _spit = FieldStatus.Burn;
        }
        #endregion

        #region Unlisten - 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Body != null) Body.Unit.SpellHit -= OnSpellHit;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠
        void OnDestroy() => Unlisten();
        #endregion
    }
}
