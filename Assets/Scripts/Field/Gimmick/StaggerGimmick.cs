using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '경직' (고블린 전투병): 한 번에 전체 체력의 정한 비율보다 많이 잃으면, 하던 것을 그만두고 나동그라져 잠깐 누워 있다가 일어남. 누워 있는 동안 또 크게 맞아도 처음부터 다시 눕지는 않음. 조금씩 여러 번 깎인 것은 안 셈</summary>
    public sealed partial class StaggerGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum StaggerStep
        {
            /// <summary>나동그라지기</summary>
            Fall,

            /// <summary>누워 있기</summary>
            Lie,

            /// <summary>일어나기</summary>
            Rise,
        }

        /// <summary>한 번에 전체 체력의 이 비율보다 많이 잃으면 걸림 (0~1)</summary>
        [SerializeField, Range(0f, 1f)] float _hpRatio = 1f / 3f;

        /// <summary>나동그라지는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _fallSeconds = 0.25f;

        /// <summary>누워 있는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _lieSeconds = 1.2f;

        /// <summary>일어나는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _riseSeconds = 0.5f;

        /// <summary>지금 단계</summary>
        StaggerStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>크게 맞아서 나동그라져야 하는지 (다 일어나면 지움)</summary>
        bool _struck;

        #region Bind - 안 맞은 채로 시작하고, 맞는지 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            _struck = false;
            body.Unit.Damaged += OnDamaged;
        }
        #endregion

        #region CanStart - 방금 크게 맞았는지
        public override bool CanStart() => _struck;
        #endregion

        #region Enter - 나동그라지기부터
        public override void Enter() => Begin(StaggerStep.Fall, EnemyPose.Fallen, _fallSeconds);
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(StaggerStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 제자리에서 나동그라지기 → 누워 있기 → 일어나기. 상태 이상 공격 빠르기로 흐름 (빙결이면 누운 채로 굳음). 다 일어났으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            if (_left > 0f) return true;
            switch (_step)
            {
                case StaggerStep.Fall:
                    Begin(StaggerStep.Lie, EnemyPose.Fallen, _lieSeconds);
                    return true;
                case StaggerStep.Lie:
                    Begin(StaggerStep.Rise, EnemyPose.Stand, _riseSeconds);
                    return true;
                default:
                    return false;
            }
        }
        #endregion

        #region Exit - 누워 있는 동안 또 크게 맞은 것까지 지움
        public override void Exit() => _struck = false;
        #endregion

        #region OnDamaged - 한 번에 정한 비율보다 많이 잃었으면 다음 프레임에 바로 나동그라짐
        /// <param name="unit">맞은 몸 (이 적)</param>
        /// <param name="amount">실제 피해</param>
        /// <param name="source">때린 몸</param>
        void OnDamaged(FieldUnitController unit, float amount, FieldUnitController source)
        {
            if (amount <= unit.MaxHp * _hpRatio) return;
            _struck = true;
            Body.Recheck();
        }
        #endregion

        #region Unlisten - 맞는지 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Body != null) Body.Unit.Damaged -= OnDamaged;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠
        void OnDestroy() => Unlisten();
        #endregion
    }
}
