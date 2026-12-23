using UnityEngine;

namespace Mage
{
    /// <summary>무엇이 일어난 자리로 몰려가는지</summary>
    public enum SwarmCause
    {
        /// <summary>주문이 떨어짐 (변이 짐승)</summary>
        SpellLanded,

        /// <summary>거미줄이 흔들림 (거대 거미)</summary>
        WebShaken,
    }

    /// <summary>기믹 '몰려가기' (변이 짐승·거대 거미): 파티를 아직 못 알아챘을 때 정한 거리 안에 주문이 떨어지거나 거미줄이 흔들리면, 그 자리로 달려가서 둘러봄. 거미줄이 굴 안에서 흔들렸으면 그 굴에 사는 거미가 다 감 (나무 위에 숨어 있었으면 내려와서). 가는 중이나 둘러보는 중에 또 일어나면 새 자리로 감. 파티를 알아채면 그만두고, 다 둘러봤으면 기본 행동으로 사는 자리에 돌아감</summary>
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

        /// <summary>그 자리에 다 온 것으로 칠 거리 (m)</summary>
        const float ArriveDistance = 2f;

        /// <summary>둘러보며 도는 속도 (도/초)</summary>
        const float LookSpeed = 120f;

        /// <summary>곧게 갈 때 걸리는 시간의 이만큼이 지나도 못 닿으면 거기서 둘러봄 (길이 돌아가거나 막힌 자리)</summary>
        const float LateScale = 2f;

        /// <summary>떨어진 지 이만큼 지난 주문은 잊음 (초). 그사이 파티를 알아채고 쫓다가 놓친 다음에 옛 자리로 가지 않게</summary>
        const float FreshSeconds = 1f;

        /// <summary>무엇에 끌려가는지</summary>
        [SerializeField] SwarmCause _cause;

        /// <summary>이 안에서 일어난 것에 끌려감 (m)</summary>
        [SerializeField, Min(0f)] float _hearDistance = 60f;

        /// <summary>둘러보는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _lookSeconds = 3f;

        /// <summary>지금 단계</summary>
        SwarmStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>주문이 떨어지거나 거미줄이 흔들린 자리</summary>
        Vector3 _goal;

        /// <summary>아직 안 간 자리가 있는지</summary>
        bool _called;

        /// <summary>그 일이 일어난 시각 (게임 시간, 초)</summary>
        float _calledTime;

        /// <summary>사는 거미굴 (거미줄에 끌려가는 종만)</summary>
        DenView _den;

        /// <summary>끌려갈 수 있는지 (파티를 못 알아챘거나, 알아챘어도 나무 위에 숨어서 기다리는 중)</summary>
        bool IsFree => Body.Noticed == null || Body.IsAloft;

        #region Bind - 주문이 떨어지는지, 또는 거미줄이 흔들리는지 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            _called = false;
            if (_cause == SwarmCause.SpellLanded)
            {
                field.SpellLanded += OnSpellLanded;
                return;
            }
            _den = field.NearestDen(body.transform.position);
            field.WebShaken += OnWebShaken;
        }
        #endregion

        #region CanStart - 파티를 아직 못 알아챘거나 나무 위에 숨어 있고, 들리는 거리 안에서 방금 일어난 일이 있는지
        public override bool CanStart() => _called && IsFree && Time.time - _calledTime <= FreshSeconds;
        #endregion

        #region Enter - 그 자리로 달려가기부터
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
            if (!Body.Drop(dt)) return true;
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
            if (Hears(position)) Call(position);
        }
        #endregion

        #region OnWebShaken - 거미줄이 흔들림: 굴 안이면 그 굴에 사는 거미가 다, 굴 밖이면 들리는 거리 안의 거미가 갈 자리로 삼음
        /// <param name="position">흔들린 자리</param>
        void OnWebShaken(Vector3 position)
        {
            if (Hears(position) || (_den != null && _den == Field.DenAt(position))) Call(position);
        }
        #endregion

        #region Hears - 그 자리가 같은 층이고 들리는 거리 안인지
        /// <param name="position">일어난 자리</param>
        bool Hears(Vector3 position) => FieldService.SameLevel(position, Body.transform.position) && Body.DistanceTo(position) <= _hearDistance;
        #endregion

        #region Call - 살아 있고 싸우는 중이 아니면 갈 자리로 삼음
        /// <param name="position">일어난 자리</param>
        void Call(Vector3 position)
        {
            if (!Body.Unit.IsAlive || !IsFree) return;
            _goal = position;
            _called = true;
            _calledTime = Time.time;
        }
        #endregion

        #region Unlisten - 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Field == null) return;
            Field.SpellLanded -= OnSpellLanded;
            Field.WebShaken -= OnWebShaken;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠 (치운 몬스터가 현장 규칙에 안 남게)
        void OnDestroy() => Unlisten();
        #endregion
    }
}
