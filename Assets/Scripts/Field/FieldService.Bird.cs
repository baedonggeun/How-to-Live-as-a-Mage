using System;
using UnityEngine;

namespace Mage
{
    // 새: 다가와서 앉아 있는 새를 놀라게 하는 몸을 찾고, 날아가 없어진 새를 등록에서 뺌
    public sealed partial class FieldService
    {
        /// <summary>그 몬스터가 새 곁을 그냥 지나다니는 초식 동물인지 (FieldState가 생태계에 이음)</summary>
        public Predicate<EnemyController> IsGrazer { get; set; } = _ => false;

        #region NearestThreat - 그 자리에 앉은 새를 놀라게 할 가장 가까운 몸: 파티의 사람과, 살아 있는 육식 동물과 몬스터 (숨어 다가오는 표범도. 초식 동물과, 굴이나 땅속이나 물속에 든 몸은 뺌). 없으면 null
        /// <param name="at">새가 앉은 자리</param>
        /// <param name="distance">놀라는 거리 (m)</param>
        public FieldUnitController NearestThreat(Vector3 at, float distance)
        {
            // 찾은 몸과 거리
            FieldUnitController best = Nearest(FieldTeam.Party, at, distance);
            float bestDistance = best != null ? Distance(at, best.transform.position) : distance;
            foreach (EnemyController enemy in _enemies)
            {
                if (enemy == null || !enemy.Unit.IsAlive || enemy.Unit.Cover == FieldCover.Inside || !SameLevel(enemy.transform.position, at)) continue;
                // 거리
                float gap = Distance(at, enemy.transform.position);
                if (gap > bestDistance || IsGrazer(enemy)) continue;
                best = enemy.Unit;
                bestDistance = gap;
            }
            return best;
        }
        #endregion

        #region Unregister - 곧 없어질 몸을 등록에서 뺌 (날아가 버렸거나 주운 새)
        /// <param name="unit">뺄 몸</param>
        public void Unregister(FieldUnitController unit) => _units.Remove(unit);
        #endregion
    }
}
