using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    /// <summary>현장 시전 효과 (MonoBehaviour 아님. FieldCastController가 만들어 씀): 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽, 목표에 바로·자리 둘레 범위에 바로(피해 + 상태 이상), 무기 강화·돌 피부를 냄 (방호막·마나 회복은 시전자 몫이라 안 함). 탄 방향은 조준해서 고른 목표·자리, 없으면 조준 보정(시선 60m 안·가로 3.5m 안 적). 던지는 탄(원소가 있고 대상·속도 룬이 없음)은 손 세기로 던져 중력을 받고, 나머지 탄은 곧게 날다 던진 탄이 45°로 가장 멀리 가는 거리의 2배에서 사라짐. 벽·범위는 고른 자리·목표, 없으면 시선이 닿은 곳. 조준 보정 대상(적·무기 든 몸·아군)·시선이 닿은 땅 자리도 알려 줌 (조준 표시). 색은 주문 색, 없으면 효과 기본색. 효과 프리팹이 있으면 입힘</summary>
    public sealed class SpellEffectService
    {
        /// <summary>조준 보정: 앞쪽 최대 거리 (m, v1)</summary>
        const float AimMaxDistance = 60f;

        /// <summary>조준 보정: 시선에서 최대 가로 거리 (m, v1)</summary>
        const float AimMaxOffset = 3.5f;

        /// <summary>곧게 가는 주문 탄 속도 (m/s, v1)</summary>
        const float ProjectileSpeed = 34f;

        /// <summary>던지는 탄 세기 (m/s, 임시)</summary>
        const float ThrowSpeed = 12f;

        /// <summary>던지는 탄 최대 비행 시간 (초, 임시. 땅·몸에 안 닿고 떨어지기만 할 때 사라짐)</summary>
        const float ThrowLife = 4f;

        /// <summary>탄이 눈 앞 이만큼에서 나감 (m, v1)</summary>
        const float MuzzleOffset = 0.7f;

        /// <summary>화염 벽 조준점 최대 거리 (m, v1)</summary>
        const float WallMaxDistance = 40f;

        /// <summary>불 탄 색</summary>
        static readonly Color FireColor = new(1f, 0.55f, 0.15f);

        /// <summary>물 탄 색</summary>
        static readonly Color WaterColor = new(0.35f, 0.65f, 1f);

        /// <summary>무기 강화·돌 피부 터짐 크기 (반지름 m)</summary>
        const float BuffFlashRadius = 0.6f;

        /// <summary>범위 안 적 (범위 주문을 낼 때 다시 씀)</summary>
        readonly List<FieldUnitController> _burstUnits = new();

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

        #region Apply - 효과를 냄: 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽·목표에 바로·범위에 바로·무기 강화·돌 피부 (방호막·마나 회복·효과 없음은 무시)
        /// <param name="cast">쓸 주문</param>
        /// <param name="power">위력</param>
        /// <param name="aim">조준해서 고른 목표·자리 (방향 조준이면 둘 다 없음)</param>
        public void Apply(FieldCastSpec cast, float power, FieldAimSpec aim)
        {
            // 이 주문 색
            Color color = ColorOf(cast);
            switch (cast.Effect)
            {
                case SpellFieldEffect.Bolt:
                    Shoot(AimDirection(aim), power, 0f, 0f, color, cast);
                    break;
                case SpellFieldEffect.Ball:
                    Shoot(AimDirection(aim), power, cast.Area, 0f, color, cast);
                    break;
                case SpellFieldEffect.Water:
                    Shoot(AimDirection(aim), power, 0f, cast.Area, color, cast);
                    break;
                case SpellFieldEffect.Fan:
                    // 가운데 방향
                    Vector3 direction = AimDirection(aim);
                    Shoot(Quaternion.AngleAxis(-cast.Area, Vector3.up) * direction, power, 0f, 0f, color, cast);
                    Shoot(direction, power, 0f, 0f, color, cast);
                    Shoot(Quaternion.AngleAxis(cast.Area, Vector3.up) * direction, power, 0f, 0f, color, cast);
                    break;
                case SpellFieldEffect.Wall:
                    PlaceWall(cast, power, aim);
                    break;
                case SpellFieldEffect.Strike:
                    Strike(cast, power, aim, color);
                    break;
                case SpellFieldEffect.Burst:
                    Burst(cast, power, aim, color);
                    break;
                case SpellFieldEffect.Enhance:
                    Buff(aim.Target, color, unit => unit.Enhance(power, cast.Duration));
                    break;
                case SpellFieldEffect.Guard:
                    Buff(aim.Target, color, unit => unit.Guard(power, cast.Duration));
                    break;
            }
        }
        #endregion

        #region AssistTarget - 조준 보정 대상: 시선 60m 안·가로 3.5m 안 겨눌 수 있는 산 몸(기본 적) 중 시선에 가장 가까운 것 (v1). 없으면 null
        /// <param name="kind">겨눌 수 있는 몸 (적·무기 든 몸·아군)</param>
        public FieldUnitController AssistTarget(SpellTargetKind kind = SpellTargetKind.Enemy) => _field.AimTarget(new Ray(_eye.position, _eye.forward), AimMaxDistance, AimMaxOffset, kind);
        #endregion

        #region ColorOf - 주문 색: 주문에 색이 있으면 그 색, 없으면 효과 기본색 (물탄 파랑, 나머지 불색)
        /// <param name="cast">주문</param>
        static Color ColorOf(FieldCastSpec cast) => cast.Color.a > 0f ? cast.Color : cast.Effect == SpellFieldEffect.Water ? WaterColor : FireColor;
        #endregion

        #region Strike - 고른 목표(살아 있을 때, 없으면 조준 보정 적)에 바로 피해·상태 이상을 주고 그 자리에 터짐을 보임
        /// <param name="cast">주문</param>
        /// <param name="damage">피해</param>
        /// <param name="aim">조준해서 고른 목표</param>
        /// <param name="color">색</param>
        void Strike(FieldCastSpec cast, float damage, FieldAimSpec aim, Color color)
        {
            // 맞을 적
            FieldUnitController target = aim.Target != null && aim.Target.IsAlive ? aim.Target : AssistTarget();
            if (target == null) return;
            target.TakeDamage(damage, _caster);
            target.ApplyStatus(cast.Status, _caster);
            Flash(target.AimPoint, 0f, color);
        }
        #endregion

        #region Burst - 고른 자리(없으면 고른 목표의 발밑, 시선이 닿은 곳) 둘레 반지름 안 적 모두에 바로 피해·상태 이상을 주고 그 크기로 터짐을 보임
        /// <param name="cast">주문 (범위 = 반지름)</param>
        /// <param name="damage">피해</param>
        /// <param name="aim">조준해서 고른 자리·목표</param>
        /// <param name="color">색</param>
        void Burst(FieldCastSpec cast, float damage, FieldAimSpec aim, Color color)
        {
            // 범위 가운데
            Vector3 center = aim.Point ?? (aim.Target != null ? aim.Target.transform.position : GroundPoint());
            _field.FindInRadius(FieldTeam.Enemy, center, cast.Area, _burstUnits);
            foreach (FieldUnitController unit in _burstUnits)
            {
                unit.TakeDamage(damage, _caster);
                unit.ApplyStatus(cast.Status, _caster);
            }
            Flash(center, cast.Area, color);
        }
        #endregion

        #region Buff - 고른 목표(살아 있을 때)에 무기 강화·돌 피부를 걸고 작은 터짐을 보임
        /// <param name="target">조준해서 고른 목표 (없으면 null: 아무 일 없음)</param>
        /// <param name="color">색</param>
        /// <param name="apply">걸 일</param>
        void Buff(FieldUnitController target, Color color, Action<FieldUnitController> apply)
        {
            if (target == null || !target.IsAlive) return;
            apply(target);
            Flash(target.AimPoint, BuffFlashRadius, color);
        }
        #endregion

        #region Flash - 그 자리에 터짐만 잠깐 보임 (주문 탄 프리팹의 터짐 구를 빌려 씀)
        /// <param name="point">터질 곳</param>
        /// <param name="radius">반지름 (m, 0이면 기본 크기)</param>
        /// <param name="color">색</param>
        void Flash(Vector3 point, float radius, Color color)
        {
            // 터짐만 보일 탄
            SpellProjectileController flash = Object.Instantiate(_projectilePrefab, point, Quaternion.identity);
            flash.Flash(point, radius, color);
        }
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

        #region Shoot - 눈 앞에서 탄 한 발을 쏨 (적 편을 노림, 맞으면 주문 상태 이상): 던지는 탄이면 손 세기·중력, 아니면 곧게 사거리까지. 효과 프리팹이 있으면 날아가는 모습으로 입힘
        /// <param name="direction">방향</param>
        /// <param name="damage">피해</param>
        /// <param name="splash">폭발 반지름 (m)</param>
        /// <param name="push">밀쳐내기 (m)</param>
        /// <param name="color">색</param>
        /// <param name="cast">주문 (상태 이상·효과 프리팹)</param>
        void Shoot(Vector3 direction, float damage, float splash, float push, Color color, FieldCastSpec cast)
        {
            // 탄이 나갈 곳
            Vector3 from = _eye.position + direction * MuzzleOffset;
            // 중력 세기 (m/s²)
            float gravity = Physics.gravity.magnitude;
            // 곧게 가는 탄이 사라지는 거리 (던진 탄 45° 최대 거리 = 세기² / 중력의 2배, m)
            float range = 2f * ThrowSpeed * ThrowSpeed / gravity;
            // 쏜 탄
            SpellProjectileController shot = Object.Instantiate(_projectilePrefab, from, Quaternion.LookRotation(direction));
            if (cast.Thrown) shot.Launch(direction, ThrowSpeed, ThrowLife, damage, splash, push, FieldTeam.Enemy, _caster, _field, color, cast.EffectPrefab, cast.Status, gravity);
            else shot.Launch(direction, ProjectileSpeed, range / ProjectileSpeed, damage, splash, push, FieldTeam.Enemy, _caster, _field, color, cast.EffectPrefab, cast.Status);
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
