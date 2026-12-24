using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '후려치기' (고블린 전투병·홉고블린·오크 전사): 닿는 거리에 있는 한 사람에게 치켜들기(준비) → 휘두르기(때리기) → 후딜. 몇 번 휘두르는지, 따라붙는지, 누구까지 맞는지, 밀어내는지는 종마다 다름 (전투병은 따라붙으며 여러 번, 홉고블린은 제자리에서 한 번 크게 휘둘러 뒤로 밀어냄, 오크 전사는 앞에 선 사람을 한꺼번에 밀어냄). 휘두르는 순간 멀어진 사람은 안 맞음</summary>
    public sealed partial class SwingGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum SwingStep
        {
            /// <summary>치켜들기 (준비)</summary>
            Wind,

            /// <summary>휘두르기 (때리기)</summary>
            Strike,

            /// <summary>휘두르는 사이에 다시 치켜들기 (때리기)</summary>
            Lift,

            /// <summary>후딜</summary>
            Recover,
        }

        /// <summary>그 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>한 번 휘두른 자세를 보이는 시간 (초)</summary>
        const float StrikeSeconds = 0.15f;

        /// <summary>치켜드는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _windSeconds = 0.5f;

        /// <summary>치켜드는 자세 (준비. 와이번은 몸을 틀고 꼬리를 듦)</summary>
        [SerializeField] EnemyPose _windPose = EnemyPose.Raise;

        /// <summary>휘두르는 자세 (때리기. 와이번은 꼬리를 뻗고 휘돎)</summary>
        [SerializeField] EnemyPose _strikePose = EnemyPose.Swing;

        /// <summary>맞는 순간보다 이만큼 먼저 휘두르는 자세를 지음 (초, 준비 시간 안에서). 와이번은 꼬리가 앞을 지날 때 맞음</summary>
        [SerializeField, Min(0f)] float _strikeLead;

        /// <summary>한 번에 이어서 휘두르는 수</summary>
        [SerializeField, Min(1)] int _swings = 1;

        /// <summary>여러 번 휘두를 때 사이에 다시 치켜드는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _liftSeconds = 0.15f;

        /// <summary>다 휘두른 뒤 빈틈 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 0.5f;

        /// <summary>치켜들고 휘두르는 동안 그 사람이 물러나면 따라붙는지. 끄면 제자리에서 휘두름</summary>
        [SerializeField] bool _follows;

        /// <summary>앞에 선 사람을 다 때리는 너비 (도, 양쪽을 합친 것). 0이면 노린 한 사람만 맞음</summary>
        [SerializeField, Range(0f, 360f)] float _frontAngle;

        /// <summary>맞은 사람을 뒤로 밀어내는 거리 (m, 0이면 안 밀어냄)</summary>
        [SerializeField, Min(0f)] float _pushDistance;

        /// <summary>닿는 거리에 이만큼 둘러서 있어야 함 (명. 와이번은 둘러싸였을 때만 꼬리로 후려침)</summary>
        [SerializeField, Min(1)] int _crowd = 1;

        /// <summary>휘두를 때 닿는 거리보다 이만큼 더 멀어도 맞음 (m). 그보다 멀면 헛침</summary>
        [SerializeField, Min(0f)] float _missMargin = 0.8f;

        /// <summary>앞에 선 사람을 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _front = new();

        /// <summary>지금 단계</summary>
        SwingStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>더 휘두를 수</summary>
        int _swingsLeft;

        /// <summary>때리는 사람 (시작할 때 정하고 끝날 때까지 안 바꿈)</summary>
        FieldUnitController _victim;

        #region CanStart - 땅에 있고, 알아챈 사람이 닿는 거리에 있고, 정한 수만큼 둘러서 있는지
        public override bool CanStart()
        {
            if (Body.IsAloft || Body.Noticed == null || Body.DistanceTo(Body.Noticed.transform.position) > Body.Reach(Body.Noticed)) return false;
            if (_crowd <= 1) return true;
            Field.FindInRadius(FieldTeam.Party, Body.transform.position, Body.Monster.AttackRange + Body.Unit.Radius, _front);
            return _front.Count >= _crowd;
        }
        #endregion

        #region Enter - 때릴 사람을 정하고 치켜들기부터
        public override void Enter()
        {
            _victim = Body.Noticed;
            _swingsLeft = _swings;
            Begin(SwingStep.Wind, _windPose, _windSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(SwingStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 지금 단계를 돌림 (상태 이상 공격 빠르기로 흐름). 휘두르다가 그 사람이 쓰러지면 바로 후딜. 후딜이 끝나면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            // 이번 프레임 전에 남아 있던 시간
            float before = _left;
            _left -= dt * Body.Unit.AttackRate;
            if (_step == SwingStep.Recover)
            {
                Body.Halt();
                return _left > 0f;
            }
            if (_victim == null || !_victim.IsAlive)
            {
                Begin(SwingStep.Recover, EnemyPose.Spent, _recoverSeconds);
                return true;
            }
            Press(dt);
            if (_step == SwingStep.Wind && before > _strikeLead && _left <= _strikeLead) Body.BeginStep(_strikePose);
            if (_left > 0f) return true;
            if (_step != SwingStep.Strike) Strike();
            else if (_swingsLeft > 0) Begin(SwingStep.Lift, _windPose, _liftSeconds);
            else Begin(SwingStep.Recover, EnemyPose.Spent, _recoverSeconds);
            return true;
        }
        #endregion

        #region Press - 그 사람을 봄. 따라붙는 종이면 닿는 거리 밖으로 물러난 사람을 쫓아가고, 아니면 제자리에 섬
        /// <param name="dt">프레임 시간 (초)</param>
        void Press(float dt)
        {
            // 그 사람 자리
            Vector3 at = _victim.transform.position;
            Body.Turn(at - Body.transform.position, TurnSpeed, dt);
            if (_follows && Body.DistanceTo(at) > Body.Reach(_victim)) Body.Walk(at, Body.Monster.Speed);
            else Body.Halt();
        }
        #endregion

        #region Strike - 한 번 휘두름: 노린 사람만, 또는 앞에 선 사람을 다 (종마다)
        void Strike()
        {
            _swingsLeft--;
            if (_frontAngle > 0f) HitFront();
            else Hit(_victim);
            Begin(SwingStep.Strike, _strikePose, StrikeSeconds);
        }
        #endregion

        #region HitFront - 몸 앞 정한 너비 안에 선 사람을 다 때림
        void HitFront()
        {
            // 몸 자리
            Vector3 from = Body.transform.position;
            Field.FindInRadius(FieldTeam.Party, from, Body.Monster.AttackRange + Body.Unit.Radius + _missMargin, _front);
            foreach (FieldUnitController person in _front)
                if (GimmickCalculator.IsWithin(from, Body.transform.forward, person.transform.position, _frontAngle)) Hit(person);
        }
        #endregion

        #region Hit - 그 사람이 아직 닿으면 때리고, 밀어내는 종이면 뒤로 밀어냄. 그사이 다른 몬스터에게 잡혀 숨겨졌으면 헛침
        /// <param name="person">맞을 사람</param>
        void Hit(FieldUnitController person)
        {
            if (person.Cover == FieldCover.Inside || Body.DistanceTo(person.transform.position) > Body.Reach(person) + _missMargin) return;
            person.TakeDamage(Body.Monster.Damage, Body.Unit);
            if (_pushDistance > 0f) person.Push(Vector3.ProjectOnPlane(person.transform.position - Body.transform.position, Vector3.up).normalized * _pushDistance);
        }
        #endregion
    }
}
