using System;
using UnityEngine;

namespace Mage
{
    // 적이 살피는 파티 모습: 누가 이 적을 보고 있는지, 맨 뒤 사람이 누구인지, 플레이어가 주문을 쓰는 중인지, 사이가 가려졌는지
    public sealed partial class FieldService
    {
        /// <summary>모험가가 보는 앞쪽 각도 (도, 양쪽을 합친 것)</summary>
        const float SightAngle = 100f;

        /// <summary>시선 하나에 걸린 콜라이더를 담는 수</summary>
        const int SightHitCount = 16;

        /// <summary>플레이어 화면의 여섯 면 (다시 씀)</summary>
        readonly Plane[] _screen = new Plane[6];

        /// <summary>시선에 걸린 콜라이더 (다시 씀)</summary>
        readonly RaycastHit[] _sightHits = new RaycastHit[SightHitCount];

        /// <summary>플레이어 화면을 그리는 카메라 (숲 상태가 넣음. 없으면 플레이어도 모험가처럼 앞쪽 각도로 봄)</summary>
        public Camera Eye { get; set; }

        /// <summary>플레이어가 주문을 쓰는 중인지 묻는 법 (숲 상태가 넣음. 없으면 안 쓰는 것으로 침)</summary>
        public Func<bool> CastingSource { get; set; }

        /// <summary>플레이어가 주문을 쓰는 중인지 (그리거나 조준하는 중, 코덱스를 펼친 중)</summary>
        public bool IsPlayerCasting => CastingSource != null && Player.IsAlive && CastingSource();

        #region IsWatched - 이 몸을 보고 있는 살아 있는 파티 사람이 있는지 (같은 층)
        /// <param name="unit">볼 몸</param>
        public bool IsWatched(FieldUnitController unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            foreach (FieldUnitController person in _units)
            {
                if (person == null || !person.IsAlive || person.Team != FieldTeam.Party || !SameLevel(person.transform.position, unit.transform.position)) continue;
                if (Sees(person, unit)) return true;
            }
            return false;
        }
        #endregion

        #region Sees - 그 사람이 이 몸을 보고 있는지: 플레이어는 화면에 보일 때, 모험가는 앞쪽 100도 안에 있을 때. 바위나 나무에 가려지면 아님
        /// <param name="person">보는 사람</param>
        /// <param name="unit">볼 몸</param>
        bool Sees(FieldUnitController person, FieldUnitController unit)
        {
            if (person != Player || Eye == null)
                return GimmickCalculator.IsWithin(person.transform.position, person.transform.forward, unit.transform.position, SightAngle) && !IsBlocked(person.AimPoint, unit.AimPoint);
            GeometryUtility.CalculateFrustumPlanes(Eye, _screen);
            return GeometryUtility.TestPlanesAABB(_screen, new Bounds(unit.AimPoint, Vector3.one * (unit.Radius * 2f))) && !IsBlocked(Eye.transform.position, unit.AimPoint);
        }
        #endregion

        #region IsBlocked - 두 점 사이를 바위·나무·벽이 가리는지 (사람과 몬스터는 안 가림). 화살·주문을 쏘는 몬스터와 활을 쏘는 모험가도 물음
        /// <param name="from">보는 점</param>
        /// <param name="to">볼 점</param>
        /// <param name="radius">그 사이를 지나갈 것의 반지름 (m, 0이면 시선)</param>
        public bool IsBlocked(Vector3 from, Vector3 to, float radius = 0f)
        {
            // 보는 점에서 볼 점까지
            Vector3 way = to - from;
            // 시선에 걸린 수
            int count = radius > 0f
                ? Physics.SphereCastNonAlloc(from, radius, way.normalized, _sightHits, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                : Physics.RaycastNonAlloc(from, way.normalized, _sightHits, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (_sightHits[i].collider.GetComponentInParent<FieldUnitController>() == null) return true;
            return false;
        }
        #endregion

        #region Rearmost - 맨 뒤 사람: 그 거리 안, 같은 층의 살아 있는 파티 사람 중 플레이어가 보는 쪽에서 가장 뒤에 있는 사람. 없으면 null
        /// <param name="from">찾는 적 자리</param>
        /// <param name="maxDistance">최대 거리 (m)</param>
        public FieldUnitController Rearmost(Vector3 from, float maxDistance)
        {
            // 플레이어 자리와 보는 쪽
            Vector3 center = Player.transform.position;
            Vector3 forward = Player.transform.forward;
            // 찾은 사람과, 플레이어에서 앞으로 나와 있는 거리 (뒤면 -)
            FieldUnitController best = null;
            float bestAhead = float.MaxValue;
            foreach (FieldUnitController person in _units)
            {
                if (person == null || !person.IsAlive || person.Team != FieldTeam.Party || !SameLevel(person.transform.position, from)) continue;
                if (Distance(from, person.transform.position) > maxDistance) continue;
                // 이 사람이 앞으로 나와 있는 거리
                float ahead = Vector3.Dot(Flat(person.transform.position - center), forward);
                if (ahead >= bestAhead) continue;
                bestAhead = ahead;
                best = person;
            }
            return best;
        }
        #endregion
    }
}
