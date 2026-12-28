using UnityEngine;

namespace Mage
{
    /// <summary>까마귀가 모일 곳 하나: 자리와 모이는 수</summary>
    public readonly struct CarrionSpec
    {
        /// <summary>모일 곳 (땅)</summary>
        public Vector3 At { get; }

        /// <summary>모이는 까마귀 수 (0이면 안 모임)</summary>
        public int Crows { get; }

        #region CarrionSpec - 자리와 모이는 수를 받음
        /// <param name="at">모일 곳 (땅)</param>
        /// <param name="crows">모이는 까마귀 수</param>
        public CarrionSpec(Vector3 at, int crows)
        {
            At = at;
            Crows = crows;
        }
        #endregion
    }
}
