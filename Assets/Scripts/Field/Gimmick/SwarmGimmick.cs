using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '몰려가기' (변이 짐승): 파티를 아직 못 알아챘을 때 정한 거리 안에 주문이 떨어지면, 그 자리로 달려가서 둘러봄. 가는 중이나 둘러보는 중에 또 떨어지면 새 자리로 감. 파티를 알아채면 그만두고, 다 둘러봤으면 기본 행동으로 사는 자리에 돌아감</summary>
    public sealed partial class SwarmGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum SwarmStep
        {
            /// <summary>떨어진 자리로 달려가기</summary>
            Run,

            /// <summary>둘러보기</summary>
            Look,
        }

        /// <summary>떨어진 자리에 다 온 것으로 칠 거리 (m)</summary>
        const float ArriveDistance = 2f;

        /// <summary>둘러보며 도는 속도 (도/초)</summary>
        const float LookSpeed = 120f;

        /// <summary>곧게 갈 때 걸리는 시간의 이만큼이 지나도 못 닿으면 거기서 둘러봄 (길이 돌아가거나 막힌 자리)</summary>
        const float LateScale = 2f;

        /// <summary>떨어진 지 이만큼 지난 주문은 잊음 (초). 그사이 파티를 알아채고 쫓다가 놓친 다음에 옛 자리로 가지 않게</summary>
        const float FreshSeconds = 1f;

        /// <summary>이 안에 떨어진 주문에 끌려감 (m)</summary>
        [SerializeField, Min(0f)] float _hearDistance = 60f;

        /// <summary>둘러보는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _lookSeconds = 3f;

        /// <summary>지금 단계</summary>
        SwarmStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>주문이 떨어진 자리</summary>
        Vector3 _goal;

        /// <summary>아직 안 간, 떨어진 주문이 있는지</summary>
        bool _called;

        /// <summary>그 주문이 떨어진 시각 (게임 시간, 초)</summary>
        float _calledTime;

        #region Bind - 주문이 떨어지는지 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            _called = false;
            field.SpellLanded += OnSpellLanded;
        }
        #endregion

        #region CanStart - 파티를 아직 못 알아챘고, 들리는 거리 안에 방금 주문이 떨어졌는지
        public override bool CanStart() => _called && Body.Noticed == null && Time.time - _calledTime <= FreshSeconds;
        #endregion

        #region Enter - 떨어진 자리로 달려가기부터
        public override void Enter() => Go();
        #endregion

        #region Go - 마지막으로 떨어진 자리로 달려가기 시작
        void Go()
        {
            _called = false;
            Begin(SwarmStep.Run, Body.FlatDistance(_goal) / Body.Monster.Speed * LateScale + 1f);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(SwarmStep step, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(EnemyPose.Stand);
        }
        #endregion

        #region Tick - 달려가서 둘러봄. 또 떨어졌으면 새 자리로 감. 파티를 알아챘거나 다 둘러봤으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (Body.Noticed != null) return false;
            if (_called) Go();
            _left -= dt * Body.Unit.AttackRate;
            if (_step == SwarmStep.Run)
            {
                if (_left > 0f && Body.FlatDistance(_goal) > ArriveDistance) Body.Walk(_goal, Body.Monster.Speed);
                else Begin(SwarmStep.Look, _lookSeconds);
                return true;
            }
            Body.Halt();
            Body.Turn(Body.transform.right, LookSpeed, dt);
            return _left > 0f;
        }
        #endregion

        #region OnSpellLanded - 주문이 떨어짐: 살아 있고 파티를 못 알아챘고 들리는 거리 안(같은 층)이면 갈 자리로 삼음
        /// <param name="position">떨어진 자리</param>
        /// <param name="element">주문 원소 (안 가림)</param>
        void OnSpellLanded(Vector3 position, SpellElement element)
        {
            if (!Body.Unit.IsAlive || Body.Noticed != null || !FieldService.SameLevel(position, Body.transform.position) || Body.FlatDistance(position) > _hearDistance) return;
            _goal = position;
            _called = true;
            _calledTime = Time.time;
        }
        #endregion

        #region Unlisten - 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Field != null) Field.SpellLanded -= OnSpellLanded;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠 (치운 몬스터가 현장 규칙에 안 남게)
        void OnDestroy() => Unlisten();
        #endregion
    }
}
