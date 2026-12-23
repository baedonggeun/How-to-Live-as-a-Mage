using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Mage
{
    /// <summary>현장 시전 효과 (MonoBehaviour 아님. 플레이어의 현장 시전(FieldCastController)과 룬을 그리는 몬스터의 기믹(RuneCastGimmick)이 저마다 만들어 씀. 아래에서 적은 시전자의 상대 편): 룬 조합이 정한 효과(SpellEffectSpec)대로 적을 맞히거나, 필드를 놓거나, 무기 강화·돌 피부를 입힘 (방호막·마나 회복·순간이동은 시전자 몫이라 안 함). 날아가는 법마다 탄은 SpellEffectService.Shot.cs, 그 자리에 바로 생기는 것은 SpellEffectService.Place.cs, 날씨가 바꾸는 것은 SpellEffectService.Weather.cs, 몬스터 몸속에서 쓰는 것은 SpellEffectService.Held.cs, 몬스터가 걷는 사람을 겨누는 법은 SpellEffectService.Lead.cs. 조준 보정 대상(적·무기 든 몸·아군)·시선이 닿은 땅 자리·마법사가 설 수 있는 자리도 알려 줌 (조준 표시). 색은 주문 색, 없으면 원소 기본색. 효과 프리팹이 있으면 입힘</summary>
    public sealed partial class SpellEffectService
    {
        /// <summary>조준 보정: 앞쪽 최대 거리 (m, v1)</summary>
        const float AimMaxDistance = 60f;

        /// <summary>조준 보정: 시선에서 최대 가로 거리 (m, v1)</summary>
        const float AimMaxOffset = 3.5f;

        /// <summary>땅 자리 조준 최대 거리 (m, v1)</summary>
        const float GroundMaxDistance = 40f;

        /// <summary>설 수 있는 땅(NavMesh)을 찾는 거리 (m, 임시)</summary>
        const float StandDistance = 1f;

        /// <summary>설 수 있는 땅을 시선이 닿은 면에서 이만큼 앞에서 찾음 (m, NavMesh가 벽에서 떨어진 거리). 벽을 보면 벽 속이 아니라 벽 앞 땅이 나옴</summary>
        const float StandOffset = 0.5f;

        /// <summary>시선이 내 몸에 닿으면 이만큼 안쪽에서 다시 쏨 (m. 시작점을 품은 몸에는 안 닿음)</summary>
        const float SelfSkip = 0.01f;

        /// <summary>원소 기본색 (주문에 색을 안 정했을 때, 임시). 섞인 원소·원소 없음은 흰색</summary>
        static readonly Dictionary<SpellElement, Color> ElementColors = new()
        {
            { SpellElement.Mana, new Color(0.7f, 0.55f, 1f) },
            { SpellElement.Earth, new Color(0.6f, 0.45f, 0.3f) },
            { SpellElement.Water, new Color(0.35f, 0.65f, 1f) },
            { SpellElement.Air, new Color(0.85f, 0.95f, 1f) },
            { SpellElement.Fire, new Color(1f, 0.55f, 0.15f) },
            { SpellElement.Electric, new Color(1f, 0.95f, 0.3f) },
            { SpellElement.Light, new Color(1f, 0.98f, 0.8f) },
            { SpellElement.Dark, new Color(0.3f, 0.15f, 0.4f) },
            { SpellElement.Life, new Color(0.45f, 0.9f, 0.4f) },
            { SpellElement.Ether, new Color(0.4f, 0.95f, 0.9f) },
        };

        /// <summary>범위 안 적 (주문을 낼 때마다 다시 씀)</summary>
        readonly List<FieldUnitController> _found = new();

        /// <summary>설 자리까지 걸어가는 길 (자리를 볼 때마다 다시 씀)</summary>
        readonly NavMeshPath _path = new();

        /// <summary>주문 탄 프리팹</summary>
        readonly SpellProjectileController _projectilePrefab;

        /// <summary>주문 필드 프리팹</summary>
        readonly SpellFieldController _fieldPrefab;

        /// <summary>겨누는 눈 (플레이어 Head, 몬스터는 손). 탄이 이 앞에서 나감</summary>
        readonly Transform _eye;

        /// <summary>시전자 몸 (피해 출처·발 높이)</summary>
        readonly FieldUnitController _caster;

        /// <summary>맞힐 편 (시전자의 상대 편)</summary>
        readonly FieldTeam _foes;

        /// <summary>현장 규칙 (조준 보정·범위 찾기·탄·필드·떨어진 자리 알림이 씀)</summary>
        readonly FieldService _field;

        #region SpellEffectService - 탄·필드 프리팹·눈·시전자 몸·현장 규칙을 받음. 플레이어 것만 젖은 몸에 번진 전기 알림을 구독함 (여럿이 들으면 겹쳐 보임. 현장 규칙과 같이 숲마다 새로 만들어짐)
        /// <param name="projectilePrefab">주문 탄 프리팹</param>
        /// <param name="fieldPrefab">주문 필드 프리팹</param>
        /// <param name="eye">겨누는 눈</param>
        /// <param name="caster">시전자 몸</param>
        /// <param name="field">현장 규칙</param>
        public SpellEffectService(SpellProjectileController projectilePrefab, SpellFieldController fieldPrefab, Transform eye, FieldUnitController caster, FieldService field)
        {
            _projectilePrefab = projectilePrefab != null ? projectilePrefab : throw new ArgumentNullException(nameof(projectilePrefab));
            _fieldPrefab = fieldPrefab != null ? fieldPrefab : throw new ArgumentNullException(nameof(fieldPrefab));
            _eye = eye != null ? eye : throw new ArgumentNullException(nameof(eye));
            _caster = caster != null ? caster : throw new ArgumentNullException(nameof(caster));
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _foes = caster.Team == FieldTeam.Party ? FieldTeam.Enemy : FieldTeam.Party;
            if (caster == field.Player) _field.ShockSpread += ShowShock;
        }
        #endregion

        #region Apply - 룬 조합이 정한 일을 냄: 맞히기·필드(둘은 지금 날씨에서의 위력으로)·무기 강화·돌 피부 (방호막·마나 회복·순간이동·효과 없음은 무시)
        /// <param name="cast">쓸 주문</param>
        /// <param name="aim">조준해서 고른 목표·자리 (방향 조준·조준 없음이면 둘 다 없음)</param>
        public void Apply(FieldCastSpec cast, FieldAimSpec aim)
        {
            BurnWeb(cast);
            // 이 주문 색
            Color color = ColorOf(cast);
            switch (cast.Effect.Work)
            {
                case SpellWork.Hit when IsInside:
                    Strike(InWeather(cast), _caster.Holder, color);
                    break;
                case SpellWork.Hit:
                    Hit(InWeather(cast), aim, color);
                    break;
                case SpellWork.Field:
                    PlaceField(InWeather(cast), Center(cast, aim), color);
                    break;
                case SpellWork.Enhance:
                    Buff(aim.Target, color, unit => unit.Enhance(cast.Power, cast.Duration));
                    break;
                case SpellWork.Guard:
                    Buff(aim.Target, color, unit => unit.Guard(cast.Power, cast.Duration));
                    break;
            }
        }
        #endregion

        #region Hit - 날아가는 법 표 10칸대로 적을 맞힘: 던지기·곧게·포물선·유도·하나씩 유도는 탄, 물체·자리·범위·내 둘레·뿜기는 바로
        /// <param name="cast">쓸 주문</param>
        /// <param name="aim">조준해서 고른 목표·자리</param>
        /// <param name="color">색</param>
        void Hit(FieldCastSpec cast, FieldAimSpec aim, Color color)
        {
            switch (cast.Effect.Flight)
            {
                case SpellFlight.Throw:
                case SpellFlight.Straight:
                    ShootAhead(cast, AimDirection(cast, aim), color);
                    break;
                case SpellFlight.Lob:
                    Lob(cast, Center(cast, aim), color);
                    break;
                case SpellFlight.Homing:
                    Shoot(cast, AimDirection(cast, aim), color).Follow(TargetOf(aim));
                    break;
                case SpellFlight.HomingEach:
                    ShootEach(cast, Center(cast, aim), color);
                    break;
                case SpellFlight.OnTarget:
                    Strike(cast, TargetOf(aim), color);
                    break;
                case SpellFlight.Spray:
                    Spray(cast, color);
                    break;
                default:
                    Burst(cast, Center(cast, aim), color);
                    break;
            }
        }
        #endregion

        #region AssistTarget - 조준 보정 대상: 시선 60m 안·가로 3.5m 안 겨눌 수 있는 산 몸(기본 적) 중 시선에 가장 가까운 것 (v1). 없으면 null. 몬스터 몸속에서는 어디를 보든 그 몬스터가 적
        /// <param name="kind">겨눌 수 있는 몸 (적·무기 든 몸·아군)</param>
        public FieldUnitController AssistTarget(SpellTargetKind kind = SpellTargetKind.Enemy) => IsInside && kind == SpellTargetKind.Enemy ? _caster.Holder : _field.AimTarget(new Ray(_eye.position, _eye.forward), AimMaxDistance, AimMaxOffset, kind);
        #endregion

        #region GroundPoint - 시선이 40m 안에서 닿은 곳 (몸이면 그 발밑, 없으면 앞 40m 마법사 발 높이). 좌표·범위 조준 자리, 고른 자리가 없을 때 기본 자리. 몬스터 몸속에서는 그 몬스터의 발밑
        public Vector3 GroundPoint()
        {
            if (IsInside) return _caster.Holder.transform.position;
            if (!TryLook(out RaycastHit hit))
                return _caster.transform.position + Vector3.ProjectOnPlane(_eye.forward, Vector3.up).normalized * GroundMaxDistance;
            // 닿은 몸 (몸이 아니면 null)
            FieldUnitController unit = UnitOf(hit);
            return unit != null ? unit.transform.position : hit.point;
        }
        #endregion

        #region TryStandPoint - 시선이 닿은 곳에 마법사가 설 수 있으면 그 자리 (순간이동). 40m 안에 닿은 것이 없거나(허공), 다른 몸이 서 있거나, 바로 앞에 걸을 수 있는 땅이 없거나, 지금 자리에서 걸어갈 수 없는 곳이면(벽 속·벽 위·맵 밖) false
        /// <param name="point">설 자리 (땅)</param>
        public bool TryStandPoint(out Vector3 point)
        {
            point = default;
            if (!TryLook(out RaycastHit hit)) return false;
            if (UnitOf(hit) != null || !NavMesh.SamplePosition(hit.point + hit.normal * StandOffset, out NavMeshHit ground, StandDistance, NavMesh.AllAreas)) return false;
            point = ground.position;
            return !_field.IsOccupied(point, _caster) && CanWalkTo(point);
        }
        #endregion

        #region CanWalkTo - 지금 자리에서 그 자리까지 걸어갈 길이 끝까지 있는지
        /// <param name="point">갈 자리 (NavMesh 위)</param>
        bool CanWalkTo(Vector3 point) =>
            NavMesh.CalculatePath(FieldService.Sample(_caster.transform.position), point, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete;
        #endregion

        #region TryLook - 보는 쪽으로 40m 안에서 처음 닿은 곳. 내 몸은 지나침 (서서 가까운 땅을 보면 내 몸에 먼저 닿아서). 닿은 것이 없으면 false
        /// <param name="hit">닿은 곳</param>
        bool TryLook(out RaycastHit hit)
        {
            // 눈에서 보는 쪽 시선
            var look = new Ray(_eye.position, _eye.forward);
            if (!Physics.Raycast(look, out hit, GroundMaxDistance, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (UnitOf(hit) != _caster) return true;
            look.origin = hit.point + look.direction * SelfSkip;
            return Physics.Raycast(look, out hit, GroundMaxDistance, ~0, QueryTriggerInteraction.Ignore);
        }
        #endregion

        #region UnitOf - 시선이 닿은 몸. 몸이 아니면 null
        /// <param name="hit">닿은 곳</param>
        static FieldUnitController UnitOf(RaycastHit hit) => hit.collider.GetComponentInParent<FieldUnitController>();
        #endregion

        #region ColorOf - 주문 색: 주문에 색이 있으면 그 색, 없으면 원소 기본색
        /// <param name="cast">주문</param>
        static Color ColorOf(FieldCastSpec cast)
        {
            if (cast.Color.a > 0f) return cast.Color;
            return ElementColors.TryGetValue(cast.Effect.Element, out Color color) ? color : Color.white;
        }
        #endregion

        #region TargetOf - 맞힐 적: 고른 목표 (살아 있을 때), 없으면 조준 보정 적. 둘 다 없으면 null
        /// <param name="aim">조준해서 고른 목표</param>
        FieldUnitController TargetOf(FieldAimSpec aim) => aim.Target != null && aim.Target.IsAlive ? aim.Target : AssistTarget();
        #endregion

        #region Center - 자리·범위에 생기는 것의 가운데: 내 둘레면 마법사 발밑, 아니면 고른 자리, 고른 목표의 발밑, 시선이 닿은 곳 차례
        /// <param name="cast">주문</param>
        /// <param name="aim">조준해서 고른 자리·목표</param>
        Vector3 Center(FieldCastSpec cast, FieldAimSpec aim)
        {
            if (cast.Effect.Flight == SpellFlight.AroundSelf) return _caster.transform.position;
            return aim.Point ?? (aim.Target != null ? aim.Target.transform.position : GroundPoint());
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
    }
}
