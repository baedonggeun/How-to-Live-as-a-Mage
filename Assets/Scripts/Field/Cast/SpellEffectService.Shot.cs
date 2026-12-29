using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    // 탄: 던지기·곧게(확산이면 세 발)·자리로 포물선·유도·범위 안 적마다 유도 한 발씩, 탄 쏘기
    public sealed partial class SpellEffectService
    {
        /// <summary>속도 룬으로 곧게 날리는 탄 속도 (m/s, v1)</summary>
        const float ProjectileSpeed = 34f;

        /// <summary>던지는 탄 세기 (m/s, 임시)</summary>
        const float ThrowSpeed = 12f;

        /// <summary>던지는 탄 최대 비행 시간 (초, 임시. 땅·몸에 안 닿고 떨어지기만 할 때 사라짐)</summary>
        const float ThrowLife = 4f;

        /// <summary>자리로 포물선을 그리는 탄의 평면 속도 (m/s, 임시)</summary>
        const float LobSpeed = 17f;

        /// <summary>자리로 포물선을 그리는 탄의 최소 비행 시간 (초, 임시. 가까운 자리도 조금은 떠서 감)</summary>
        const float LobMinSeconds = 0.5f;

        /// <summary>확산으로 나가는 탄 사이 각도 (도, 임시)</summary>
        const float SpreadAngle = 15f;

        /// <summary>탄이 눈 앞 이만큼에서 나감 (m, v1)</summary>
        const float MuzzleOffset = 0.7f;

        /// <summary>중력 세기 (m/s²)</summary>
        static float Gravity => Physics.gravity.magnitude;

        /// <summary>속도 룬으로 날린 탄이 사라지는 거리 (m): 던진 탄이 45°로 가장 멀리 가는 거리(세기² ÷ 중력)의 2배</summary>
        static float Range => 2f * ThrowSpeed * ThrowSpeed / Gravity;

        #region ShootAhead - 겨눈 쪽으로 한 발. 확산이면 양쪽으로 한 발씩 더 (부채꼴 세 발). 새를 겨눴으면 가운데 한 발이 그 새를 따라감
        /// <param name="cast">주문</param>
        /// <param name="aim">조준해서 고른 목표·자리</param>
        /// <param name="color">색</param>
        void ShootAhead(FieldCastSpec cast, FieldAimSpec aim, Color color)
        {
            // 가운데 방향, 따라갈 새 (없으면 null), 가운데에서 한쪽으로 더 쏠 발 수
            Vector3 direction = AimDirection(cast, aim);
            FieldUnitController bird = BirdOf(cast, aim);
            int side = cast.Effect.Spreads ? 1 : 0;
            for (int i = -side; i <= side; i++)
                Shoot(cast, Quaternion.AngleAxis(i * SpreadAngle, Vector3.up) * direction, color).Follow(i == 0 ? bird : null);
        }
        #endregion

        #region BirdOf - 곧게 날아가는 주문이 따라갈 새: 겨눈 몸이 새일 때만 (작고 빨라서 지금 있는 데로 쏘면 늘 뒤로 지나감). 던지는 주문이거나 새가 아니면 null
        /// <param name="cast">주문</param>
        /// <param name="aim">조준해서 고른 목표·자리</param>
        FieldUnitController BirdOf(FieldCastSpec cast, FieldAimSpec aim)
        {
            if (cast.Effect.Flight != SpellFlight.Straight || aim.Point != null) return null;
            // 겨눈 몸 (없으면 null)
            FieldUnitController target = TargetOf(aim);
            return target != null && target.TryGetComponent(out BirdController _) ? target : null;
        }
        #endregion

        #region ShootEach - 자리 둘레 범위 안 적마다 한 발씩, 저마다 그 적을 따라감
        /// <param name="cast">주문</param>
        /// <param name="center">범위 가운데</param>
        /// <param name="color">색</param>
        void ShootEach(FieldCastSpec cast, Vector3 center, Color color)
        {
            _field.FindInRadius(_foes, center, cast.Radius, _found);
            foreach (FieldUnitController unit in _found)
                Shoot(cast, (unit.AimPoint - _eye.position).normalized, color).Follow(unit);
        }
        #endregion

        #region Shoot - 눈 앞에서 탄 한 발을 쏨: 던지기면 손 세기로 던져 중력을 받고, 아니면 곧게 사거리까지. 쏜 탄
        /// <param name="cast">주문</param>
        /// <param name="direction">방향</param>
        /// <param name="color">색</param>
        SpellProjectileController Shoot(FieldCastSpec cast, Vector3 direction, Color color)
        {
            // 탄이 나갈 곳
            Vector3 from = _eye.position + direction * MuzzleOffset;
            return cast.Effect.Flight == SpellFlight.Throw
                ? Launch(cast, from, direction, ThrowSpeed, ThrowLife, Gravity, color)
                : Launch(cast, from, direction, ProjectileSpeed, Range / ProjectileSpeed, 0f, color);
        }
        #endregion

        #region Lob - 눈 앞에서 그 자리로 포물선: 평면 속도로 갈 시간을 정하고 그때 자리에 닿는 세기로 던짐 (사거리를 넘으면 사라짐)
        /// <param name="cast">주문</param>
        /// <param name="point">떨어질 자리</param>
        /// <param name="color">색</param>
        void Lob(FieldCastSpec cast, Vector3 point, Color color)
        {
            // 탄이 나갈 곳
            Vector3 from = _eye.position + (point - _eye.position).normalized * MuzzleOffset;
            // 나갈 곳에서 자리까지 (탄 아래쪽이 땅에 닿게 탄 반지름만큼 위)
            Vector3 to = point + Vector3.up * _projectilePrefab.Radius - from;
            // 자리에 닿는 시간 (초)
            float seconds = Mathf.Max(LobMinSeconds, Vector3.ProjectOnPlane(to, Vector3.up).magnitude / LobSpeed);
            // 처음 속도 (m/s. 가는 동안 중력으로 떨어질 만큼 위로 더 던짐)
            Vector3 velocity = to / seconds + Vector3.up * (0.5f * Gravity * seconds);
            Launch(cast, from, velocity.normalized, velocity.magnitude, Range / LobSpeed, Gravity, color);
        }
        #endregion

        #region Launch - 그 자리에서 주문 탄 하나를 쏨 (상대 편을 노림, 맞으면 주문 상태 이상·터짐·밀쳐내기). 효과 프리팹이 있으면 날아가는 모습으로 입힘. 쏜 탄
        /// <param name="cast">주문</param>
        /// <param name="from">나갈 곳</param>
        /// <param name="direction">방향</param>
        /// <param name="speed">속도 (m/s)</param>
        /// <param name="seconds">최대 비행 시간 (초)</param>
        /// <param name="gravity">중력 가속도 (m/s², 0이면 곧게)</param>
        /// <param name="color">색</param>
        SpellProjectileController Launch(FieldCastSpec cast, Vector3 from, Vector3 direction, float speed, float seconds, float gravity, Color color)
        {
            // 쏜 탄
            SpellProjectileController shot = Object.Instantiate(_projectilePrefab, from, Quaternion.LookRotation(direction));
            shot.Launch(direction, speed, seconds, cast.Power, cast.Splash, cast.Push, _foes, _caster, _field, color, cast.EffectPrefab, cast.Status, gravity, cast.Effect.Element);
            return shot;
        }
        #endregion

        #region AimDirection - 고른 목표(살아 있을 때)의 겨눌 점, 고른 자리(던지기면 떨어질 만큼 위로), 조준 보정 대상의 겨눌 점 차례로 그쪽 방향. 다 없으면 시선 방향 (v1)
        /// <param name="cast">주문</param>
        /// <param name="aim">조준해서 고른 목표·자리</param>
        Vector3 AimDirection(FieldCastSpec cast, FieldAimSpec aim)
        {
            if (aim.Target != null && aim.Target.IsAlive) return (aim.Target.AimPoint - _eye.position).normalized;
            if (aim.Point is Vector3 point) return cast.Effect.Flight == SpellFlight.Throw ? TossDirection(point) : (point - _eye.position).normalized;
            // 보정 대상 (없으면 null)
            FieldUnitController target = AssistTarget();
            return target != null ? (target.AimPoint - _eye.position).normalized : _eye.forward;
        }
        #endregion
    }
}
