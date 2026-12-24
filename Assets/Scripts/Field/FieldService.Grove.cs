using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 드라이어드 숲: 숲을 등록하고, 거기 사는 몬스터가 자기 숲을 찾음. 나무로 돌아간 트렌트는 등록에서 뺌
    public sealed partial class FieldService
    {
        /// <summary>등록한 드라이어드 숲</summary>
        readonly List<GroveController> _groves = new();

        #region RegisterGrove - 드라이어드 숲 등록 (이미 있으면 무시)
        /// <param name="grove">드라이어드 숲</param>
        public void RegisterGrove(GroveController grove)
        {
            if (grove == null) throw new ArgumentNullException(nameof(grove));
            if (!_groves.Contains(grove)) _groves.Add(grove);
        }
        #endregion

        #region GroveAt - 그 자리가 든 드라이어드 숲 (숲 밖이면 null)
        /// <param name="point">볼 자리</param>
        public GroveController GroveAt(Vector3 point)
        {
            foreach (GroveController grove in _groves)
                if (grove != null && SameLevel(grove.transform.position, point) && grove.Contains(point)) return grove;
            return null;
        }
        #endregion

        #region RemoveEnemy - 곧 없어질 적을 등록에서 뺌 (쫓기를 그만둔 다음에 부름)
        /// <param name="enemy">뺄 적</param>
        public void RemoveEnemy(EnemyController enemy)
        {
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            _enemies.Remove(enemy);
            _units.Remove(enemy.Unit);
        }
        #endregion
    }
}
