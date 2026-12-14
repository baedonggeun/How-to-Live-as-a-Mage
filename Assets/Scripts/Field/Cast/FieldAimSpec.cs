using UnityEngine;

namespace Mage
{
    /// <summary>조준해서 고른 것 (발사할 때 현장 시전이 만들어 효과에 넘김): 목표(특정 물체)·자리(좌표·범위). 방향 조준·조준 없음이면 둘 다 없음</summary>
    public readonly struct FieldAimSpec
    {
        /// <summary>고른 목표 (없으면 null)</summary>
        public FieldUnitController Target { get; }

        /// <summary>고른 땅 자리 (없으면 null)</summary>
        public Vector3? Point { get; }

        #region FieldAimSpec - 목표·자리를 받음
        /// <param name="target">고른 목표 (없으면 null)</param>
        /// <param name="point">고른 땅 자리 (없으면 null)</param>
        public FieldAimSpec(FieldUnitController target, Vector3? point)
        {
            Target = target;
            Point = point;
        }
        #endregion
    }
}
