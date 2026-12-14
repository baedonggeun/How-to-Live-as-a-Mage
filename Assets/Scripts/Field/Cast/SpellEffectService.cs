using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    /// <summary>현장 시전 효과 (MonoBehaviour 아님. FieldCastController가 만들어 씀): 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽을 냄 (방호막·마나 회복은 시전자 몫이라 안 함). 탄 방향은 조준해서 고른 목표·자리, 없으면 조준 보정(시선 60m 안·가로 3.5m 안 적). 벽은 고른 자리·목표, 없으면 시선이 닿은 곳. 조준 보정 대상·시선이 닿은 땅 자리도 알려 줌 (조준 표시). 효과 프리팹이 있으면 입힘</summary>
    public sealed class SpellEffectService
    {
        /// <summary>조준 보정: 앞쪽 최대 거리 (m, v1)</summary>
        const float AimMaxDistance = 60f;

        /// <summary>조준 보정: 시선에서 최대 가로 거리 (m, v1)</summary>
        const float AimMaxOffset = 3.5f;

        /// <summary>주문 탄 속도 (m/s, v1)</summary>
        const float ProjectileSpeed = 34f;

        /// <summary>주문 탄 최대 비행 시간 (초, v1)</summary>
        const float ProjectileLife = 1.9f;

        /// <summary>탄이 눈 앞 이만큼에서 나감 (m, v1)</summary>
        const float MuzzleOffset = 0.7f;

        /// <summary>화염 벽 조준점 최대 거리 (m, v1)</summary>
        const float WallMaxDistance = 40f;

        /// <summary>불 탄 색</summary>
        static readonly Color FireColor = new(1f, 0.55f, 0.15f);

        /// <summary>물 탄 색</summary>
        static readonly Color WaterColor = new(0.35f, 0.65f, 1f);

        /// <summary>주문 탄 프리팹</summary>
        readonly SpellProjectileController _projectilePrefab;

        /// <summary>화염 벽 프리팹</summary>
        readonly FlameWallController _wallPrefab;

        /// <summary>겨누는 눈 (플레이어 Head)</summary>
        readonly Transform _eye;

        /// <summary>시전자 몸 (피해 출처·벽 기본 높이)</summary>
        readonly FieldUnitController _caster;

        /// <summary>현장 규칙 (조준 보정·탄·벽이 씀)</summary>
        readonly FieldService _field;

        #region SpellEffectService - 탄·벽 프리팹·눈·시전자 몸·현장 규칙을 받음
        /// <param name="projectilePrefab">주문 탄 프리팹</param>
        /// <param name="wallPrefab">화염 벽 프리팹</param>
        /// <param name="eye">겨누는 눈</param>
        /// <param name="caster">시전자 몸</param>
        /// <param name="field">현장 규칙</param>
        public SpellEffectService(SpellProjectileController projectilePrefab, FlameWallController wallPrefab, Transform eye, FieldUnitController caster, FieldService field)
        {
            _projectilePrefab = projectilePrefab != null ? projectilePrefab : throw new ArgumentNullException(nameof(projectilePrefab));
            _wallPrefab = wallPrefab != null ? wallPrefab : throw new ArgumentNullException(nameof(wallPrefab));
            _eye = eye != null ? eye : throw new ArgumentNullException(nameof(eye));
            _caster = caster != null ? caster : throw new ArgumentNullException(nameof(caster));
            _field = field ?? throw new ArgumentNullException(nameof(field));
        }
        #endregion

        #region Apply - 효과를 냄: 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽 (방호막·마나 회복·효과 없음은 무시)
        /// <param name="cast">쓸 주문</param>
        /// <param name="power">위력</param>
        /// <param name="aim">조준해서 고른 목표·자리 (방향 조준이면 둘 다 없음)</param>
        public void Apply(FieldCastSpec cast, float power, FieldAimSpec aim)
        {
            switch (cast.Effect)
            {
                case SpellFieldEffect.Bolt:
                    Shoot(AimDirection(aim), power, 0f, 0f, FireColor, cast.EffectPrefab);
                    break;
                case SpellFieldEffect.Ball:
                    Shoot(AimDirection(aim), power, cast.Area, 0f, FireColor, cast.EffectPrefab);
                    break;
                case SpellFieldEffect.Water:
                    Shoot(AimDirection(aim), power, 0f, cast.Area, WaterColor, cast.EffectPrefab);
                    break;
                case SpellFieldEffect.Fan:
                    // 가운데 방향
                    Vector3 direction = AimDirection(aim);
                    Shoot(Quaternion.AngleAxis(-cast.Area, Vector3.up) * direction, power, 0f, 0f, FireColor, cast.EffectPrefab);
                    Shoot(direction, power, 0f, 0f, FireColor, cast.EffectPrefab);
                    Shoot(Quaternion.AngleAxis(cast.Area, Vector3.up) * direction, power, 0f, 0f, FireColor, cast.EffectPrefab);
                    break;
                case SpellFieldEffect.Wall:
                    PlaceWall(cast, power, aim);
                    break;
            }
        }
        #endregion

        #region AssistTarget - 조준 보정 대상: 시선 60m 안·가로 3.5m 안 산 적 중 시선에 가장 가까운 것 (v1). 없으면 null
        public FieldUnitController AssistTarget() => _field.AimTarget(new Ray(_eye.position, _eye.forward), AimMaxDistance, AimMaxOffset);
        #endregion

        #region GroundPoint - 시선이 40m 안에서 닿은 곳 (몸이면 그 발밑, 없으면 앞 40m 마법사 발 높이). 좌표·범위 조준 자리, 벽 기본 자리
        public Vector3 GroundPoint()
        {
            // 시선
            var ray = new Ray(_eye.position, _eye.forward);
            // 시선의 평면 앞 방향
            Vector3 flatForward = Vector3.ProjectOnPlane(_eye.forward, Vector3.up).normalized;
            if (!Physics.Raycast(ray, out RaycastHit hit, WallMaxDistance, ~0, QueryTriggerInteraction.Ignore))
                return _caster.transform.position + flatForward * WallMaxDistance;
            // 닿은 몸 (몸이 아니면 null)
            FieldUnitController unit = hit.collider.GetComponentInParent<FieldUnitController>();
            return unit != null ? unit.transform.position : hit.point;
        }
        #endregion

        #region AimDirection - 고른 목표(살아 있을 때)의 겨눌 점, 고른 자리, 조준 보정 대상의 겨눌 점 차례로 그쪽 방향. 다 없으면 시선 방향 (v1)
        /// <param name="aim">조준해서 고른 목표·자리</param>
        Vector3 AimDirection(FieldAimSpec aim)
        {
            if (aim.Target != null && aim.Target.IsAlive) return (aim.Target.AimPoint - _eye.position).normalized;
            if (aim.Point.HasValue) return (aim.Point.Value - _eye.position).normalized;
            // 보정 대상 (없으면 null)
            FieldUnitController target = AssistTarget();
            return target != null ? (target.AimPoint - _eye.position).normalized : _eye.forward;
        }
        #endregion

        #region Shoot - 눈 앞에서 탄 한 발을 쏨 (적 편을 노림). 효과 프리팹이 있으면 날아가는 모습으로 입힘
        /// <param name="direction">방향</param>
        /// <param name="damage">피해</param>
        /// <param name="splash">폭발 반지름 (m)</param>
        /// <param name="push">밀쳐내기 (m)</param>
        /// <param name="color">색</param>
        /// <param name="visualPrefab">효과 프리팹 (없으면 null)</param>
        void Shoot(Vector3 direction, float damage, float splash, float push, Color color, GameObject visualPrefab)
        {
            // 탄이 나갈 곳
            Vector3 from = _eye.position + direction * MuzzleOffset;
            // 쏜 탄
            SpellProjectileController shot = Object.Instantiate(_projectilePrefab, from, Quaternion.LookRotation(direction));
            shot.Launch(direction, ProjectileSpeed, ProjectileLife, damage, splash, push, FieldTeam.Enemy, _caster, _field, color, visualPrefab);
        }
        #endregion

        #region PlaceWall - 고른 자리, 고른 목표의 발밑, 시선이 닿은 곳(GroundPoint) 차례로 그곳에 시선과 수직인 불벽
        /// <param name="cast">화염 벽 주문</param>
        /// <param name="damagePerSecond">초당 피해</param>
        /// <param name="aim">조준해서 고른 목표·자리</param>
        void PlaceWall(FieldCastSpec cast, float damagePerSecond, FieldAimSpec aim)
        {
            // 벽 가운데
            Vector3 center = aim.Point ?? (aim.Target != null ? aim.Target.transform.position : GroundPoint());
            // 세운 벽
            FlameWallController wall = Object.Instantiate(_wallPrefab, center, Quaternion.identity);
            wall.Launch(center, _eye.right, cast.Area, cast.Duration, damagePerSecond, _caster, _field, cast.EffectPrefab);
        }
        #endregion
    }
}
