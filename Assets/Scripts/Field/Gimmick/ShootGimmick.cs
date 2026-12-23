using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '쏘기' (고블린 사수): 알아챈 사람이 화살이 닿는 거리에 보이고 바짝 붙은 사람이 없으면, 겨누기(준비) → 한 발 쏘기(때리기) → 새 화살 메기기(후딜). 화살은 정한 각도 안에서 아무 쪽으로나 빗나가고, 걷는 사람을 앞질러 겨누지도 않아서 옆으로 움직이면 잘 안 맞음. 겨누는 사이에 누가 바짝 붙거나 바위에 가려지거나 멀어지면 그만둠 (기본 행동대로 단검으로 때리거나 다가감)</summary>
    public sealed partial class ShootGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum ShootStep
        {
            /// <summary>겨누기 (준비)</summary>
            Aim,

            /// <summary>한 발 쏘기 (때리기)</summary>
            Shoot,

            /// <summary>새 화살 메기기 (후딜)</summary>
            Reload,
        }

        /// <summary>그 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>쏜 자세를 보이는 시간 (초)</summary>
        const float ShootSeconds = 0.15f;

        /// <summary>겨누는 사이에 쏘는 거리보다 이만큼 더 멀어지면 그만둠 (m)</summary>
        const float LostMargin = 4f;

        /// <summary>화살 속도 (m/s, 모험가의 화살과 같음)</summary>
        const float ArrowSpeed = 30f;

        /// <summary>화살이 날아가는 최대 시간 (초)</summary>
        const float ArrowLifeSeconds = 1.5f;

        /// <summary>화살 색</summary>
        static readonly Color ArrowColor = new(0.55f, 0.4f, 0.25f);

        /// <summary>화살 프리팹 (Arrow.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellProjectileController _arrowPrefab;

        /// <summary>쏘는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _range = 13f;

        /// <summary>이 안에 사람이 있으면 바짝 붙은 것이라 안 쏨 (m)</summary>
        [SerializeField, Min(0f)] float _closeDistance = 3f;

        /// <summary>겨누는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _windSeconds = 0.7f;

        /// <summary>새 화살을 메기는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 1f;

        /// <summary>화살 피해 (몬스터 데이터의 피해는 단검)</summary>
        [SerializeField, Min(0f)] float _damage = 7f;

        /// <summary>좌우·위아래로 빗나가는 각도의 끝 (도)</summary>
        [SerializeField, Min(0f)] float _missAngle = 6f;

        /// <summary>지금 단계</summary>
        ShootStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>겨누는 사람</summary>
        FieldUnitController _mark;

        #region CanStart - 알아챈 사람을 쏠 수 있는지
        public override bool CanStart() => Body.Noticed != null && CanShoot(Body.Noticed, _range);
        #endregion

        #region CanShoot - 그 사람이 그 거리 안에 보이고, 바짝 붙은 사람이 없는지
        /// <param name="person">볼 사람</param>
        /// <param name="range">거리 (m)</param>
        bool CanShoot(FieldUnitController person, float range) => Body.FlatDistance(person.transform.position) <= range
            && Field.Nearest(FieldTeam.Party, Body.transform.position, _closeDistance) == null && !Field.IsBlocked(Body.Unit.AimPoint, person.AimPoint);
        #endregion

        #region Enter - 쏠 사람을 정하고 겨누기부터
        public override void Enter()
        {
            _mark = Body.Noticed;
            Begin(ShootStep.Aim, EnemyPose.Aim, _windSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(ShootStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 제자리에서 지금 단계를 돌림 (상태 이상 공격 빠르기로 흐름). 겨누다가 못 쏘게 되면 끝(살필 차례마다 봄), 새 화살을 다 메겼으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            switch (_step)
            {
                case ShootStep.Aim:
                    if (_mark == null || !_mark.IsAlive || (Body.Sensing && !CanShoot(_mark, _range + LostMargin))) return false;
                    Body.Turn(_mark.transform.position - Body.transform.position, TurnSpeed, dt);
                    if (_left <= 0f) Shoot();
                    return true;
                case ShootStep.Shoot:
                    if (_left <= 0f) Begin(ShootStep.Reload, EnemyPose.Low, _recoverSeconds);
                    return true;
                default:
                    return _left > 0f;
            }
        }
        #endregion

        #region Shoot - 그 사람이 지금 있는 쪽으로 화살 한 발 (빗나가는 각도만큼 틀어짐)
        void Shoot()
        {
            // 화살이 나갈 곳
            Vector3 from = Body.Unit.AimPoint;
            // 겨눈 쪽에서 틀어진 방향
            Vector3 direction = Quaternion.LookRotation(_mark.AimPoint - from) * Quaternion.Euler(Random.Range(-_missAngle, _missAngle), Random.Range(-_missAngle, _missAngle), 0f) * Vector3.forward;
            // 쏜 화살
            SpellProjectileController arrow = Instantiate(_arrowPrefab, from, Quaternion.LookRotation(direction));
            arrow.Launch(direction, ArrowSpeed, ArrowLifeSeconds, _damage, 0f, 0f, FieldTeam.Party, Body.Unit, Field, ArrowColor);
            Begin(ShootStep.Shoot, EnemyPose.Recover, ShootSeconds);
        }
        #endregion
    }
}
