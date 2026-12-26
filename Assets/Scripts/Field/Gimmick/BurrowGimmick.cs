using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '땅속에서 솟기' (크리스탈 웜): 땅속에서 발소리를 듣고 쫓아가, 걷고 있는 사람의 앞쪽 발밑을 흔들었다가 솟아 뭄. 발소리가 끊기면 놓침 (멈춰 선 사람은 못 찾음). 바위가 떨어져 땅이 울리면 발소리보다 먼저 그리로 가서 솟음. 솟은 다음에는 몸이 드러난 채 잠깐 멈칫했다가 다시 파고듦. 숨어 있기(LurkGimmick, 땅속) 위에 붙임</summary>
    public sealed partial class BurrowGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum BurrowStep
        {
            /// <summary>땅속으로 쫓아가기</summary>
            Crawl,

            /// <summary>발밑 흔들기</summary>
            Quake,

            /// <summary>솟아 물기</summary>
            Erupt,

            /// <summary>드러난 채 멈칫하기</summary>
            Exposed,

            /// <summary>파고들기</summary>
            Dig,
        }

        /// <summary>이만큼 지난 소리는 잊음 (초)</summary>
        const float FreshSeconds = 1f;

        /// <summary>마지막 발소리에서 이만큼 안이면 아직 걷고 있는 것 (초)</summary>
        const float WalkingSeconds = 0.5f;

        /// <summary>발소리가 이만큼 안 들리면 놓침 (초)</summary>
        const float LoseSeconds = 1f;

        /// <summary>이보다 느리면 어느 쪽으로 걷는지 아직 모르는 것 (m/s)</summary>
        const float MinWalkSpeed = 0.5f;

        /// <summary>솟는 시간 (초)</summary>
        const float EruptSeconds = 0.3f;

        /// <summary>솟은 자리에서 이만큼 안이면 한가운데 선 것 (m)</summary>
        const float CenterDistance = 0.1f;

        /// <summary>땅속으로 가는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _speed = 9f;

        /// <summary>땅울림이 들리는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _rumbleDistance = 30f;

        /// <summary>걷는 사람에게 이만큼 다가가면 발밑을 흔듦 (m)</summary>
        [SerializeField, Min(0f)] float _strikeDistance = 2.5f;

        /// <summary>발밑을 흔드는 시간 (초)</summary>
        [SerializeField, Min(0.1f)] float _quakeSeconds = 1f;

        /// <summary>솟으며 무는 반지름 (m)</summary>
        [SerializeField, Min(0f)] float _biteRadius = 1.7f;

        /// <summary>문 사람을 바깥으로 밀어내는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _pushDistance = 2f;

        /// <summary>몸이 드러난 채 멈칫하는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _exposedSeconds = 2.5f;

        /// <summary>파고드는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _digSeconds = 0.7f;

        /// <summary>땅 위에 보이는 흙 연출 (인스펙터에서만 연결)</summary>
        [SerializeField] BurrowSequence _dirt;

        /// <summary>쫓는 사람이 어느 쪽으로 걷는지 재는 것</summary>
        readonly WalkDetector _walk = new();

        /// <summary>문 사람 (솟을 때마다 다시 씀)</summary>
        readonly List<FieldUnitController> _bitten = new();

        /// <summary>지금 단계</summary>
        BurrowStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>발소리를 낸 사람 (땅울림을 쫓으면 null)</summary>
        FieldUnitController _walker;

        /// <summary>마지막 소리가 난 자리</summary>
        Vector3 _heardAt;

        /// <summary>아직 안 쫓아간 소리가 있는지</summary>
        bool _heard;

        /// <summary>그 소리가 난 시각 (게임 시간, 초)</summary>
        float _heardTime;

        /// <summary>쫓는 동안 소리가 안 들린 시간 (초)</summary>
        float _silence;

        /// <summary>솟을 자리</summary>
        Vector3 _spot;

        #region Bind - 발소리와 주문이 떨어지는 소리를 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            _step = BurrowStep.Dig;
            _heard = false;
            _walker = null;
            _dirt.Hide();
            field.StepHeard += OnStepHeard;
            field.SpellLanded += OnSpellLanded;
        }
        #endregion

        #region CanStart - 방금 발소리나 땅울림을 들었는지
        public override bool CanStart() => _heard && Time.time - _heardTime <= FreshSeconds;
        #endregion

        #region Enter - 땅속에서 쫓아가기부터 (걷는 쪽은 처음부터 다시 잼). 비가 와서 땅 위에 올라와 있었으면 파고들기부터 하고, 아직 소리가 들리면 다시 시작함
        public override void Enter()
        {
            if (Body.IsWild && Body.Unit.Cover == FieldCover.Open)
            {
                Begin(BurrowStep.Dig, EnemyPose.Sunk, _digSeconds);
                return;
            }
            _silence = 0f;
            if (_walker != null) _walk.Begin(_walker);
            Body.SetCover(FieldCover.Inside);
            Begin(BurrowStep.Crawl, EnemyPose.Sunk, 0f);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(BurrowStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 쫓아가기 → 발밑 흔들기 → 솟아 물기 → 멈칫하기 → 파고들기. 쫓아가다가 발소리를 놓치거나 다 파고들었으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            switch (_step)
            {
                case BurrowStep.Crawl:
                    return Crawl(dt);
                case BurrowStep.Quake:
                    Quake(dt);
                    return true;
                case BurrowStep.Erupt:
                    Body.Halt();
                    _dirt.Shake(_spot, _biteRadius, 1f, dt);
                    _left -= dt * Body.Unit.AttackRate;
                    if (_left > 0f) return true;
                    _dirt.Hide();
                    Begin(BurrowStep.Exposed, EnemyPose.Spent, _exposedSeconds);
                    return true;
                case BurrowStep.Exposed:
                    Body.Halt();
                    _left -= dt * Body.Unit.AttackRate;
                    if (_left <= 0f) Begin(BurrowStep.Dig, EnemyPose.Sunk, _digSeconds);
                    return true;
                default:
                    Body.Halt();
                    _left -= dt * Body.Unit.AttackRate;
                    if (_left > 0f) return true;
                    Body.SetCover(FieldCover.Inside);
                    Body.Leave();
                    return false;
            }
        }
        #endregion

        #region Crawl - 마지막 소리가 난 자리로 땅속으로 곧게 감. 땅울림이면 그 자리에 닿았을 때, 발소리면 아직 걷고 있는 사람에게 다가갔을 때 발밑을 흔듦. 발소리를 놓쳤으면 false
        /// <param name="dt">프레임 시간 (초)</param>
        bool Crawl(float dt)
        {
            _heard = false;
            // 소리가 난 자리에 닿았는지
            bool arrived = Body.Slip(FieldService.Sample(_heardAt), _speed, dt);
            _dirt.Crawl(FieldService.Sample(Body.transform.position), dt);
            if (_walker == null)
            {
                if (arrived) BeginQuake(_heardAt);
                return true;
            }
            _walk.Look(_walker, Body.Sensing, dt);
            _silence += dt;
            if (_silence > LoseSeconds || !_walker.IsAlive) return false;
            if (_silence <= WalkingSeconds && _walk.Velocity.sqrMagnitude > MinWalkSpeed * MinWalkSpeed && Body.DistanceTo(_walker.transform.position) <= _strikeDistance)
                BeginQuake(_walker.transform.position + _walk.Velocity * _quakeSeconds);
            return true;
        }
        #endregion

        #region BeginQuake - 솟을 자리를 정하고 흔들기 시작. 걷는 사람이면 다 흔들었을 때 있을 자리라서, 멈추거나 방향을 바꾸면 피함
        /// <param name="spot">솟을 자리</param>
        void BeginQuake(Vector3 spot)
        {
            _spot = FieldService.Sample(spot);
            Begin(BurrowStep.Quake, EnemyPose.Sunk, _quakeSeconds);
        }
        #endregion

        #region Quake - 솟을 자리를 점점 세게 흔들며 땅속으로 그 밑에 감. 다 흔들었으면 솟아서 둘레의 사람을 모두 물고 바깥으로 밀어냄 (한가운데 선 사람은 웜이 오던 쪽 앞으로)
        /// <param name="dt">프레임 시간 (초)</param>
        void Quake(float dt)
        {
            _left -= dt;
            _dirt.Shake(_spot, _biteRadius, 1f - Mathf.Max(0f, _left) / _quakeSeconds, dt);
            Body.Slip(_spot, Body.FlatDistance(_spot) / Mathf.Max(_left, dt), dt);
            if (_left > 0f) return;
            Body.transform.position = _spot;
            Body.SetCover(FieldCover.Open);
            Body.Land();
            Begin(BurrowStep.Erupt, EnemyPose.Erupt, EruptSeconds);
            Field.FindInRadius(FieldTeam.Party, _spot, _biteRadius, _bitten);
            foreach (FieldUnitController person in _bitten)
            {
                // 솟은 자리에서 그 사람 쪽
                Vector3 away = Vector3.ProjectOnPlane(person.transform.position - _spot, Vector3.up);
                if (away.sqrMagnitude < CenterDistance * CenterDistance) away = Body.transform.forward;
                person.TakeDamage(Body.Monster.Damage, Body.Unit);
                person.Push(away.normalized * _pushDistance);
            }
        }
        #endregion

        #region Exit - 쫓아가기를 끝내고 흙 연출을 감춤. 땅속에서 쓰러졌으면(남은 지속 피해) 시체가 드러남
        public override void Exit()
        {
            _step = BurrowStep.Dig;
            _dirt.Hide();
            if (!Body.Unit.IsAlive) Body.SetCover(FieldCover.Open);
        }
        #endregion

        #region OnStepHeard - 파티의 발소리가 남: 살아 있고 들리는 거리 안(같은 층. 깊이 숨는 때면 짧아짐)이면 기억하고, 아직 아무도 못 알아챘으면 그 사람을 알아챔. 땅울림을 쫓는 중이거나, 더 가까운 사람의 발소리를 쫓는 중이면 무시
        /// <param name="walker">걸은 사람</param>
        /// <param name="distance">그 소리가 들리는 거리 (m)</param>
        void OnStepHeard(FieldUnitController walker, float distance)
        {
            if (!Body.Unit.IsAlive || !FieldService.SameLevel(walker.transform.position, Body.transform.position)) return;
            // 그 사람까지 거리 (m)
            float gap = Body.DistanceTo(walker.transform.position);
            if (gap > distance * Body.Sense) return;
            // 앞서 들은 소리가 아직 남아 있는지
            bool fresh = Time.time - _heardTime <= FreshSeconds;
            if (_walker == null && (_step == BurrowStep.Crawl || (_heard && fresh))) return;
            if (_walker != null && _walker != walker && fresh && _silence <= WalkingSeconds && Body.DistanceTo(_heardAt) < gap) return;
            Hear(walker, walker.transform.position);
            if (Body.Noticed == null) Body.Spot(walker);
        }
        #endregion

        #region OnSpellLanded - 흙 주문(바위)이 떨어져 땅이 울림: 살아 있고 들리는 거리 안(같은 층)이면 쫓던 발소리를 잊고 그 자리를 기억함
        /// <param name="position">떨어진 자리</param>
        /// <param name="element">주문 원소</param>
        void OnSpellLanded(Vector3 position, SpellElement element)
        {
            if (element != SpellElement.Earth || !Body.Unit.IsAlive || !FieldService.SameLevel(position, Body.transform.position) || Body.DistanceTo(position) > _rumbleDistance) return;
            Hear(null, position);
        }
        #endregion

        #region Hear - 소리 하나를 기억함
        /// <param name="walker">발소리를 낸 사람 (땅울림이면 null)</param>
        /// <param name="position">소리가 난 자리</param>
        void Hear(FieldUnitController walker, Vector3 position)
        {
            _walker = walker;
            _heardAt = position;
            _heard = true;
            _heardTime = Time.time;
            _silence = 0f;
        }
        #endregion

        #region Unlisten - 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Field == null) return;
            Field.StepHeard -= OnStepHeard;
            Field.SpellLanded -= OnSpellLanded;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠 (치운 몬스터가 현장 규칙에 안 남게)
        void OnDestroy() => Unlisten();
        #endregion
    }
}
