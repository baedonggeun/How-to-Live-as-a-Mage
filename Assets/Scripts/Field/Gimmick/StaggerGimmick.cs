using UnityEngine;

namespace Mage
{
    /// <summary>경직에 걸리는 까닭 (종마다 하나)</summary>
    public enum StaggerCause
    {
        /// <summary>한 번에 크게 맞음 (고블린 전투병)</summary>
        HardHit,

        /// <summary>불 주문으로 둘레가 밝아져 눈이 부심 (아울베어)</summary>
        Firelight,

        /// <summary>하늘에서 감전됨 (와이번·하피). 땅까지 떨어진 다음 누움</summary>
        ShockInAir,

        /// <summary>숨은 나무가 주문에 맞음 (드라이어드). 밖으로 떨어진 다음 누움</summary>
        HiddenTreeHit,
    }

    /// <summary>기믹 '경직' (고블린 전투병·아울베어·와이번·하피·드라이어드): 크게 맞거나 눈이 부시거나 하늘에서 감전되거나 숨은 나무가 주문에 맞으면(종마다 다름) 하던 것을 그만두고 잠깐 아무것도 못 함. 전투병은 나동그라지고, 아울베어는 선 채로 멈칫함. 그러는 동안 또 걸려도 처음부터 다시 하지는 않음</summary>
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

        /// <summary>무엇에 걸리는지</summary>
        [SerializeField] StaggerCause _cause = StaggerCause.HardHit;

        /// <summary>걸려 있는 동안의 자세 (전투병은 나동그라짐, 아울베어는 눈을 가림)</summary>
        [SerializeField] EnemyPose _pose = EnemyPose.Fallen;

        /// <summary>한 번에 전체 체력의 이 비율보다 많이 잃으면 걸림 (0~1, 크게 맞아 걸리는 종. 조금씩 여러 번 깎인 것은 안 셈)</summary>
        [SerializeField, Range(0f, 1f)] float _hpRatio = 1f / 3f;

        /// <summary>이 안에 불 주문이 떨어지면 걸림 (m, 눈이 부셔 걸리는 종)</summary>
        [SerializeField, Min(0f)] float _lightDistance = 10f;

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

        /// <summary>방금 걸렸는지 (다 일어나면 지움)</summary>
        bool _struck;

        #region Bind - 안 걸린 채로 시작하고, 이 종이 걸리는 까닭만 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            _struck = false;
            switch (_cause)
            {
                case StaggerCause.HardHit: body.Unit.Damaged += OnDamaged; break;
                case StaggerCause.Firelight: field.SpellLanded += OnSpellLanded; break;
                case StaggerCause.HiddenTreeHit: body.Unit.SpellHit += OnSpellHit; break;
                default: body.Unit.StatusChanged += OnStatusChanged; break;
            }
        }
        #endregion

        #region CanStart - 방금 걸렸는지
        public override bool CanStart() => _struck;
        #endregion

        #region Enter - 나동그라지기(멈칫하기)부터
        public override void Enter() => Begin(StaggerStep.Fall, _pose, _fallSeconds);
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

        #region Tick - 하늘에 있었으면 먼저 땅까지 떨어짐. 그다음 제자리에서 나동그라지기 → 누워 있기 → 일어나기. 상태 이상 공격 빠르기로 흐름 (빙결이면 누운 채로 굳음). 다 일어났으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (!Body.Drop(dt)) return true;
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            if (_left > 0f) return true;
            switch (_step)
            {
                case StaggerStep.Fall:
                    Begin(StaggerStep.Lie, _pose, _lieSeconds);
                    return true;
                case StaggerStep.Lie:
                    Begin(StaggerStep.Rise, EnemyPose.Stand, _riseSeconds);
                    return true;
                default:
                    return false;
            }
        }
        #endregion

        #region Exit - 그러는 동안 또 걸린 것까지 지움
        public override void Exit() => _struck = false;
        #endregion

        #region OnDamaged - 한 번에 정한 비율보다 많이 잃었으면 다음 프레임에 바로 나동그라짐
        /// <param name="unit">맞은 몸 (이 적)</param>
        /// <param name="amount">실제 피해</param>
        /// <param name="source">때린 몸</param>
        void OnDamaged(FieldUnitController unit, float amount, FieldUnitController source)
        {
            if (amount <= unit.MaxHp * _hpRatio) return;
            Strike();
        }
        #endregion

        #region OnSpellLanded - 불 주문이 가까이(같은 층) 떨어져 둘레가 밝아졌으면 눈이 부셔 멈칫함
        /// <param name="position">떨어진 자리</param>
        /// <param name="element">주문 원소</param>
        void OnSpellLanded(Vector3 position, SpellElement element)
        {
            if ((element & SpellElement.Fire) == 0 || !Body.Unit.IsAlive || !FieldService.SameLevel(position, Body.transform.position)) return;
            if (Body.DistanceTo(position) <= _lightDistance) Strike();
        }
        #endregion

        #region OnStatusChanged - 하늘에서 감전됐으면 떨어짐
        /// <param name="unit">이 몸</param>
        void OnStatusChanged(FieldUnitController unit)
        {
            if (Body.IsAloft && unit.HasStatus(FieldStatus.Shock)) Strike();
        }
        #endregion

        #region OnSpellHit - 나무 속에 숨은 채로 주문에 맞았으면(숲이 알려 줌) 밖으로 떨어짐
        /// <param name="unit">이 몸</param>
        /// <param name="element">맞은 원소</param>
        /// <param name="source">쓴 몸 (없으면 null)</param>
        void OnSpellHit(FieldUnitController unit, SpellElement element, FieldUnitController source)
        {
            if (unit.Cover == FieldCover.Inside) Strike();
        }
        #endregion

        #region Strike - 걸림: 다음 프레임에 바로 시작하게 함
        void Strike()
        {
            _struck = true;
            Body.Recheck();
        }
        #endregion

        #region Unlisten - 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Body != null)
            {
                Body.Unit.Damaged -= OnDamaged;
                Body.Unit.StatusChanged -= OnStatusChanged;
                Body.Unit.SpellHit -= OnSpellHit;
            }
            if (Field != null) Field.SpellLanded -= OnSpellLanded;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠
        void OnDestroy() => Unlisten();
        #endregion
    }
}
