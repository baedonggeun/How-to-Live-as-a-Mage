using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '몰래 다가가기' (표범): 파티를 알아챘고 아직 안 들켰으면, 아무도 안 볼 때 맨 뒤 사람에게 다가가고 누가 보고 있으면 멈춤. 뛰어서 닿을 만큼 가까워지면 웅크렸다가(준비) 그 사람에게(걷고 있으면 걸어갈 곳으로) 곧게 뛰어 덮치고(때리기) 땅에 내려섬(후딜). 들키기 전에는 모험가가 상대하지 않음. 덮치거나 맞으면 들킨 것이고, 그다음부터는 이 기믹을 안 함 (기본 행동으로 계속 덤빔)</summary>
    public sealed partial class StalkGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum StalkStep
        {
            /// <summary>다가가기 (아무도 안 볼 때)</summary>
            Creep,

            /// <summary>멈추기 (누가 보고 있을 때)</summary>
            Freeze,

            /// <summary>웅크리기 (준비)</summary>
            Crouch,

            /// <summary>덮치기 (때리기)</summary>
            Pounce,

            /// <summary>땅에 내려서기 (후딜)</summary>
            Land,
        }

        /// <summary>웅크리면서 그 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>웅크린 사이에 그 사람이 덮치는 거리보다 이만큼 더 멀어지면 다시 다가감 (m)</summary>
        const float LostMargin = 2f;

        /// <summary>안 보일 때 다가가는 속도 (m/s, 상태 이상 배율 전). 걷는 파티를 뒤에서 따라잡아야 해서 걷는 속도(5.6)보다 빠름</summary>
        [SerializeField, Min(0.1f)] float _creepSpeed = 6.5f;

        /// <summary>이 안으로 다가가면 웅크림 (m). 그 사람이 걸어서 멀어지고 있으면 뛰어서 닿을 만큼 더 다가감</summary>
        [SerializeField, Min(0.5f)] float _pounceDistance = 5f;

        /// <summary>웅크리는 시간 (초, 준비). 누가 보고 있는 동안에는 안 흐름</summary>
        [SerializeField, Min(0f)] float _windSeconds = 0.5f;

        /// <summary>뛰는 속도 (m/s, 상태 이상 배율 전)</summary>
        [SerializeField, Min(0.1f)] float _leapSpeed = 14f;

        /// <summary>한 번에 뛰는 거리 (m)</summary>
        [SerializeField, Min(0.5f)] float _leapDistance = 7f;

        /// <summary>두 몸 반지름에 더해 이만큼 가까우면 덮침 (m)</summary>
        [SerializeField, Min(0f)] float _hitMargin = 0.3f;

        /// <summary>땅에 내려서는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 0.5f;

        /// <summary>뛰면서 닿은 사람을 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _near = new();

        /// <summary>지금 단계</summary>
        StalkStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>더 뛸 거리 (m)</summary>
        float _leapLeft;

        /// <summary>뛰는 방향 (평면, 길이 1)</summary>
        Vector3 _direction;

        /// <summary>노리는 사람 (맨 뒤 사람)</summary>
        FieldUnitController _prey;

        /// <summary>노리는 사람이 걷는 속도 (m/s, 방향 포함. 살필 때마다 그사이 간 거리로 잼)</summary>
        Vector3 _preyWalk;

        /// <summary>지난번 살필 때 노리는 사람이 있던 자리</summary>
        Vector3 _preyAt;

        /// <summary>지난번 살핀 다음 흐른 시간 (초)</summary>
        float _sinceLook;

        /// <summary>누가 보고 있는지 (살필 때마다 다시 봄)</summary>
        bool _watched;

        /// <summary>들켰는지 (다시 태어날 때까지 안 바뀜)</summary>
        bool _found;

        /// <summary>덮치기 시작해야 싸우는 것 (숨어 다가가는 동안은 전투 상황과 노리는 적에 안 셈)</summary>
        public override bool Fights => _step is StalkStep.Pounce or StalkStep.Land;

        #region Bind - 들키지 않은 채로 시작: 모험가가 상대하지 않게 하고, 맞는지 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            _found = false;
            body.SetCover(FieldCover.Unnoticed);
            body.Unit.Damaged += OnDamaged;
            body.Unit.SpellHit += OnSpellHit;
        }
        #endregion

        #region CanStart - 파티를 알아챘고 아직 안 들켰는지
        public override bool CanStart() => !_found && Body.Noticed != null;
        #endregion

        #region Enter - 둘레를 살피고 다가가기부터
        public override void Enter()
        {
            Begin(StalkStep.Creep, EnemyPose.Low, 0f);
            _sinceLook = 0f;
            Look();
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(StalkStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Look - 누가 보고 있는지 보고, 웅크리기 전이면 맨 뒤 사람을 다시 고름. 그 사람이 걷는 속도도 잼 (방금 고른 사람이면 서 있는 것으로 침)
        void Look()
        {
            _watched = Field.IsWatched(Body.Unit);
            // 지난번에 노리던 사람
            FieldUnitController before = _prey;
            if (_step != StalkStep.Crouch) _prey = Field.Rearmost(Body.transform.position, EnemyController.GiveUpDistance);
            if (_prey == null) return;
            // 지금 그 사람 자리
            Vector3 at = _prey.transform.position;
            _preyWalk = _prey == before && _sinceLook > 0f ? (at - _preyAt) / _sinceLook : Vector3.zero;
            _preyAt = at;
            _sinceLook = 0f;
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 덮치기 전에 들키거나 알아챈 사람이 없어지면 끝, 다 내려섰으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (!Fights)
            {
                if (_found || Body.Noticed == null) return false;
                _sinceLook += dt;
                if (Body.Sensing) Look();
                if (_prey == null || !_prey.IsAlive) return false;
            }
            switch (_step)
            {
                case StalkStep.Creep:
                    Creep();
                    return true;
                case StalkStep.Freeze:
                    Body.Halt();
                    if (!_watched) Begin(StalkStep.Creep, EnemyPose.Low, 0f);
                    return true;
                case StalkStep.Crouch:
                    Crouch(dt);
                    return true;
                case StalkStep.Pounce:
                    Pounce(dt);
                    return true;
                default:
                    Body.Halt();
                    _left -= dt * Body.Unit.AttackRate;
                    return _left > 0f;
            }
        }
        #endregion

        #region Creep - 누가 보고 있으면 멈추고, 아니면 다가감. 덮칠 만큼 가깝고(웅크리는 동안 그 사람이 걸어가도 뛰어서 닿음) 사이가 안 막혔으면 웅크림
        void Creep()
        {
            if (_watched)
            {
                Begin(StalkStep.Freeze, EnemyPose.Low, 0f);
                return;
            }
            // 노리는 사람 자리
            Vector3 at = _prey.transform.position;
            if (Body.FlatDistance(at) <= _pounceDistance && TryAim(at + _preyWalk * _windSeconds, out _) && Body.IsClear(at))
            {
                Begin(StalkStep.Crouch, EnemyPose.Ready, _windSeconds);
                return;
            }
            Body.Walk(at, _creepSpeed);
        }
        #endregion

        #region Crouch - 웅크리기: 제자리에서 뛸 쪽을 봄. 그 사람이 멀어지면 다시 다가가고, 준비가 끝나면 덮침 (누가 보고 있는 동안에는 기다림. 뛰어도 안 닿게 됐으면 다시 다가감)
        /// <param name="dt">프레임 시간 (초)</param>
        void Crouch(float dt)
        {
            Body.Halt();
            // 그 사람 자리
            Vector3 at = _prey.transform.position;
            if (Body.FlatDistance(at) > _pounceDistance + LostMargin)
            {
                Begin(StalkStep.Creep, EnemyPose.Low, 0f);
                return;
            }
            // 지금 뛰면 닿는지
            bool reaches = TryAim(at, out Vector3 way);
            Body.Turn(way, TurnSpeed, dt);
            if (_watched) return;
            _left -= dt * Body.Unit.AttackRate;
            if (_left > 0f) return;
            if (!reaches)
            {
                Begin(StalkStep.Creep, EnemyPose.Low, 0f);
                return;
            }
            Reveal();
            _leapLeft = _leapDistance;
            _direction = Vector3.ProjectOnPlane(way, Vector3.up).normalized;
            Begin(StalkStep.Pounce, EnemyPose.Leap, 0f);
        }
        #endregion

        #region TryAim - 노리는 사람이 그 자리에서 지금처럼 걸어갈 때, 한 번에 뛰는 거리로 닿는지. 닿으면 만날 곳 쪽, 안 닿으면 그 자리 쪽을 뛸 방향으로
        /// <param name="at">그 사람이 있을 자리</param>
        /// <param name="way">뛸 방향 (길이는 안 맞춤)</param>
        bool TryAim(Vector3 at, out Vector3 way)
        {
            way = at - Body.transform.position;
            // 뛰는 속도, 닿기까지 걸리는 시간 (초)
            float speed = _leapSpeed * Body.Unit.MoveScale;
            float seconds = GimmickCalculator.MeetSeconds(way, _preyWalk, speed, Body.Unit.Radius + _prey.Radius + _hitMargin);
            // 닿는지 (못 따라잡으면 무한대라 아님)
            bool reaches = seconds * speed <= _leapDistance;
            if (reaches) way += _preyWalk * seconds;
            return reaches;
        }
        #endregion

        #region Pounce - 뛰기 시작할 때의 방향으로 곧게 뜀 (바로 그때 옆으로 꺾으면 빗나감). 닿은 사람(노린 사람 먼저)을 한 번 때리고 내려섬. 다 뛰었거나 막혀도 내려섬
        /// <param name="dt">프레임 시간 (초)</param>
        void Pounce(float dt)
        {
            // 이번 프레임에 뛸 거리, 뛰기 전 자리
            float distance = Mathf.Min(_leapSpeed * Body.Unit.MoveScale * dt, _leapLeft);
            Vector3 from = Body.transform.position;
            // 안 막히고 뛰었는지
            bool passed = distance > 0f && Body.Dash(_direction * distance);
            _leapLeft -= distance;
            // 뛴 자리
            Vector3 to = Body.transform.position;
            Field.FindInRadius(FieldTeam.Party, (from + to) * 0.5f, (to - from).magnitude * 0.5f + Body.Unit.Radius + _hitMargin, _near);
            if (_near.Count > 0) (_near.Contains(_prey) ? _prey : _near[0]).TakeDamage(Body.Monster.Damage, Body.Unit);
            if (_near.Count > 0 || !passed || _leapLeft <= 0f) Begin(StalkStep.Land, EnemyPose.Recover, _recoverSeconds);
        }
        #endregion

        #region Reveal - 들킴: 이제부터 모험가도 상대함
        void Reveal()
        {
            if (_found) return;
            _found = true;
            Body.SetCover(FieldCover.Open);
        }
        #endregion

        #region OnDamaged - 맞으면 들킴
        /// <param name="unit">맞은 몸 (이 적)</param>
        /// <param name="amount">실제 피해</param>
        /// <param name="source">때린 몸</param>
        void OnDamaged(FieldUnitController unit, float amount, FieldUnitController source) => Reveal();
        #endregion

        #region OnSpellHit - 피해가 없는 주문(구속·진흙)에 맞아도 들킴
        /// <param name="unit">맞은 몸 (이 적)</param>
        /// <param name="element">주문 원소</param>
        /// <param name="source">쓴 몸</param>
        void OnSpellHit(FieldUnitController unit, SpellElement element, FieldUnitController source) => Reveal();
        #endregion

        #region Unlisten - 맞는지 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Body == null) return;
            Body.Unit.Damaged -= OnDamaged;
            Body.Unit.SpellHit -= OnSpellHit;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠
        void OnDestroy() => Unlisten();
        #endregion
    }
}
