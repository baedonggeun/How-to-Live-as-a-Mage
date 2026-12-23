using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    // 그 자리에 바로 생기는 것: 물체·자리 둘레·앞으로 뿜기로 맞히기, 필드 놓기, 무기 강화·돌 피부 입히기
    public sealed partial class SpellEffectService
    {
        /// <summary>뿜는 부채꼴의 가운데에서 한쪽까지 각도 (도, 임시)</summary>
        const float SprayHalfAngle = 30f;

        /// <summary>무기 강화·돌 피부 터짐 크기 (반지름 m)</summary>
        const float BuffFlashRadius = 0.6f;

        #region Strike - 목표 몸에 바로 맞힘 (날아가지 않는 탄. 상태 이상·터짐·밀쳐내기는 탄과 같음)
        /// <param name="cast">주문</param>
        /// <param name="target">맞을 적 (없으면 null: 아무 일 없음)</param>
        /// <param name="color">색</param>
        void Strike(FieldCastSpec cast, FieldUnitController target, Color color)
        {
            if (target == null) return;
            Launch(cast, target.AimPoint, (target.AimPoint - _eye.position).normalized, 0f, 0f, 0f, color).HitNow(target);
        }
        #endregion

        #region Burst - 그 자리 둘레 주문이 닿는 반지름 안 적 모두에 바로 맞히고 그 크기로 터짐을 보임 (비 오는 날 전기면 둘레의 적에게 번짐)
        /// <param name="cast">주문</param>
        /// <param name="center">가운데</param>
        /// <param name="color">색</param>
        void Burst(FieldCastSpec cast, Vector3 center, Color color)
        {
            _field.FindInRadius(FieldTeam.Enemy, center, cast.Radius, _found);
            foreach (FieldUnitController unit in _found) HitFrom(center, unit, cast);
            _field.SpreadShock(_found, cast.Power, cast.Effect.Element, _caster);
            Flash(center, cast.Radius, color);
            _field.ReportSpellLanded(center, cast.Effect.Element);
        }
        #endregion

        #region Spray - 몸에서 보는 쪽으로 뿜음: 주문이 닿는 거리 안, 앞쪽 부채꼴 안 적 모두에 바로 맞히고 부채꼴 끝에 꼭 맞는 크기로 터짐을 보임 (비 오는 날 전기면 둘레의 적에게 번짐)
        /// <param name="cast">주문</param>
        /// <param name="color">색</param>
        void Spray(FieldCastSpec cast, Color color)
        {
            // 뿜는 몸 자리
            Vector3 origin = _caster.transform.position;
            // 뿜는 평면 방향
            Vector3 forward = Vector3.ProjectOnPlane(_eye.forward, Vector3.up).normalized;
            _field.FindInRadius(FieldTeam.Enemy, origin, cast.Radius, _found);
            _found.RemoveAll(unit => Vector3.Angle(forward, Vector3.ProjectOnPlane(unit.transform.position - origin, Vector3.up)) > SprayHalfAngle);
            foreach (FieldUnitController unit in _found) HitFrom(origin, unit, cast);
            _field.SpreadShock(_found, cast.Power, cast.Effect.Element, _caster);
            // 부채꼴 끝에 꼭 맞는 구 반지름 (m)
            float radius = cast.Radius / (1f + 1f / Mathf.Sin(SprayHalfAngle * Mathf.Deg2Rad));
            Flash(_eye.position + forward * (cast.Radius - radius), radius, color);
            _field.ReportSpellLanded(origin + forward * (cast.Radius - radius), cast.Effect.Element);
        }
        #endregion

        #region HitFrom - 바로 생긴 주문이 몸 하나에 맞음: 피해·상태 이상, 물이면 가운데에서 바깥으로 밀쳐냄
        /// <param name="center">생긴 자리</param>
        /// <param name="unit">맞은 몸</param>
        /// <param name="cast">주문</param>
        void HitFrom(Vector3 center, FieldUnitController unit, FieldCastSpec cast)
        {
            unit.TakeSpell(cast.Power, cast.Status, cast.Effect.Element, _caster);
            if (cast.Push > 0f && unit.TryGetComponent(out EnemyController enemy))
                enemy.Push(Vector3.ProjectOnPlane(unit.transform.position - center, Vector3.up).normalized * cast.Push);
        }
        #endregion

        #region PlaceField - 그 자리에 필드를 놓음 (세기가 절반인 거리 = 주문이 닿는 반지름)
        /// <param name="cast">주문</param>
        /// <param name="center">가운데 (땅)</param>
        /// <param name="color">색</param>
        void PlaceField(FieldCastSpec cast, Vector3 center, Color color)
        {
            // 놓은 필드
            SpellFieldController placed = Object.Instantiate(_fieldPrefab, center, Quaternion.identity);
            placed.Launch(cast.Radius, cast.Duration, cast.Power, cast.Status, cast.Effect.Element, _caster, _field, color, cast.EffectPrefab);
            _field.ReportSpellLanded(center, cast.Effect.Element);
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
    }
}
