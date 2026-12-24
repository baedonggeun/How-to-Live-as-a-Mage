using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '시전하는 사람 노리기' (변이 짐승): 파티를 알아챘고 플레이어가 주문을 쓰면(단축키를 눌러 그리거나 조준하는 중, 코덱스를 펼친 중), 모험가를 두고 플레이어에게 달려가 준비 → 때리기 → 후딜을 되풀이함. 플레이어가 쏘거나 취소하면 그만두고 기본 행동으로 돌아가 가까운 사람을 노림 (이미 준비를 시작한 한 번은 마저 때림)</summary>
    public sealed partial class HuntCasterGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum HuntStep
        {
            /// <summary>플레이어에게 달려가기</summary>
            Rush,

            /// <summary>준비</summary>
            Wind,

            /// <summary>때리기</summary>
            Strike,

            /// <summary>후딜</summary>
            Recover,
        }

        /// <summary>준비하면서 플레이어 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>때린 자세를 보이는 시간 (초)</summary>
        const float StrikeSeconds = 0.15f;

        /// <summary>준비하는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _windSeconds = 0.7f;

        /// <summary>때린 뒤 빈틈 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 1f;

        /// <summary>준비가 끝났을 때 닿는 거리보다 이만큼 더 멀어도 맞음 (m). 그보다 멀면 헛침</summary>
        [SerializeField, Min(0f)] float _missMargin = 0.8f;

        /// <summary>지금 단계</summary>
        HuntStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        #region CanStart - 파티를 알아챘고, 플레이어가 같은 층의 쫓을 수 있는 거리(46m) 안에서 주문을 쓰는 중인지 (다른 몬스터에게 잡혀 숨겨졌으면 아님)
        public override bool CanStart() => Body.Noticed != null && Field.IsPlayerCasting && Field.Player.Cover != FieldCover.Inside
            && FieldService.SameLevel(Field.Player.transform.position, Body.transform.position) && Body.DistanceTo(Field.Player.transform.position) <= EnemyController.GiveUpDistance;
        #endregion

        #region Enter - 달려가기부터
        public override void Enter() => Begin(HuntStep.Rush, EnemyPose.Stand, 0f);
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(HuntStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 준비·후딜은 상태 이상 공격 빠르기로 흐름. 달려가는 중이거나 후딜이 끝났을 때 플레이어가 주문을 안 쓰면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            _left -= dt * Body.Unit.AttackRate;
            switch (_step)
            {
                case HuntStep.Rush:
                    if (!CanStart()) return false;
                    Rush();
                    return true;
                case HuntStep.Wind:
                    Wind(dt);
                    return true;
                case HuntStep.Strike:
                    if (_left <= 0f) Begin(HuntStep.Recover, EnemyPose.Recover, _recoverSeconds);
                    return true;
                default:
                    if (_left > 0f) return true;
                    if (!CanStart()) return false;
                    Begin(HuntStep.Rush, EnemyPose.Stand, 0f);
                    return true;
            }
        }
        #endregion

        #region Rush - 플레이어에게 달려가고, 닿으면 멈춰서 준비
        void Rush()
        {
            // 플레이어
            FieldUnitController caster = Field.Player;
            if (Body.DistanceTo(caster.transform.position) > Body.Reach(caster))
            {
                Body.Walk(caster.transform.position, Body.Monster.Speed);
                return;
            }
            Body.Halt();
            Begin(HuntStep.Wind, EnemyPose.Ready, _windSeconds);
        }
        #endregion

        #region Wind - 플레이어를 보며 준비하다가 때림 (그사이 멀어졌거나 다른 몬스터에게 잡혀 숨겨졌으면 헛침)
        /// <param name="dt">프레임 시간 (초)</param>
        void Wind(float dt)
        {
            // 플레이어
            FieldUnitController caster = Field.Player;
            Body.Halt();
            Body.Turn(caster.transform.position - Body.transform.position, TurnSpeed, dt);
            if (_left > 0f) return;
            if (caster.Cover != FieldCover.Inside && Body.DistanceTo(caster.transform.position) <= Body.Reach(caster) + _missMargin) caster.TakeDamage(Body.Monster.Damage, Body.Unit);
            Begin(HuntStep.Strike, EnemyPose.Strike, StrikeSeconds);
        }
        #endregion
    }
}
