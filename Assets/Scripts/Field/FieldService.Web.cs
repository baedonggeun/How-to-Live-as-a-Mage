using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 거미굴과 거미줄: 굴을 등록하고 그 자리가 든 굴을 찾음, 거미줄이 흔들림 알림, 감긴 채 남은 사람 찾기
    public sealed partial class FieldService
    {
        /// <summary>굴 밖에서 거미줄이 흔들리는 것을 알아채는 거리 (m). '둘레에 거미가 있다'도 이 거리</summary>
        public const float WebHearing = 15f;

        /// <summary>사람을 때리는 적인지 묻기 (토끼나 사슴이면 아님. 물을 때마다 새로 안 만들게 담아 둠)</summary>
        static readonly Predicate<FieldUnitController> Bites = unit => unit.TryGetComponent(out EnemyController enemy) && enemy.Monster.Damage > 0f;

        /// <summary>등록한 거미굴</summary>
        readonly List<DenView> _dens = new();

        /// <summary>그 굴에 거미가 사는지 묻는 함수 (상태가 이음. 시험용 평지의 굴이면 아님)</summary>
        public Func<DenView, bool> IsLivedIn { get; set; } = _ => false;

        /// <summary>거미줄이 흔들림 (자리): 누가 건드렸거나, 감긴 사람이 스스로 풀려고 함</summary>
        public event Action<Vector3> WebShaken;

        #region RegisterDen - 거미굴 등록 (비었거나 이미 있으면 무시)
        /// <param name="den">거미굴</param>
        public void RegisterDen(DenView den)
        {
            if (den == null || _dens.Contains(den)) return;
            _dens.Add(den);
        }
        #endregion

        #region NearestDen - 같은 층에서 가장 가까운 거미굴 (없으면 null)
        /// <param name="from">기준점</param>
        public DenView NearestDen(Vector3 from)
        {
            // 찾은 굴과 거리 제곱
            DenView best = null;
            float bestSq = float.MaxValue;
            foreach (DenView den in _dens)
            {
                if (den == null || !SameLevel(den.transform.position, from)) continue;
                // 굴 가운데까지 평면 거리 제곱
                float sq = Flat(den.transform.position - from).sqrMagnitude;
                if (sq >= bestSq) continue;
                bestSq = sq;
                best = den;
            }
            return best;
        }
        #endregion

        #region DenAt - 그 자리가 든 거미굴 (굴 밖이면 null)
        /// <param name="point">볼 자리</param>
        public DenView DenAt(Vector3 point)
        {
            // 가장 가까운 굴
            DenView den = NearestDen(point);
            return den != null && den.Contains(point) ? den : null;
        }
        #endregion

        #region ReportWebShaken - 거미줄이 흔들림을 알림
        /// <param name="position">흔들린 자리</param>
        public void ReportWebShaken(Vector3 position) => WebShaken?.Invoke(position);
        #endregion

        #region HasEnemyNear - 둘레에 사람을 때리는 적이 드러나 있는지 (굴 안이면 그 굴 전체, 굴 밖이면 15m 안). 거미가 사는 굴 안이면 안 보여도(나무 위에 숨었거나, 파티가 멀어서 안 놓임) 있는 것으로 침
        /// <param name="at">기준점</param>
        public bool HasEnemyNear(Vector3 at)
        {
            // 그 자리가 든 굴
            DenView den = DenAt(at);
            return (den != null && IsLivedIn(den)) || Nearest(FieldTeam.Enemy, at, den != null ? den.Radius * 2f : WebHearing, only: Bites) != null;
        }
        #endregion

        #region NearestWebbed - 거미줄에 감긴 채 남은 사람 중 가장 가까운 사람 (몬스터가 끌고 가는 중이면 아님. 없으면 null)
        /// <param name="from">기준점</param>
        /// <param name="maxDistance">찾는 거리 (m)</param>
        public FieldUnitController NearestWebbed(Vector3 from, float maxDistance)
        {
            // 찾은 사람과 거리
            FieldUnitController best = null;
            float bestDistance = maxDistance;
            foreach (FieldUnitController unit in _units)
            {
                if (unit == null || !unit.IsWebbed || unit.Holder != null || !SameLevel(unit.transform.position, from)) continue;
                // 거리
                float distance = Distance(from, unit.transform.position);
                if (distance > bestDistance) continue;
                bestDistance = distance;
                best = unit;
            }
            return best;
        }
        #endregion
    }
}
