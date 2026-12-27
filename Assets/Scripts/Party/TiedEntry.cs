using System;
using UnityEngine;

namespace Mage
{
    /// <summary>거미굴에 묶인 채 두고 온 용병 하나 (파티 판 데이터). 전초기지에서는 시간이 안 흘러서, 다음에 나가면 그 자리에 그 체력으로 묶여 있음</summary>
    public sealed class TiedEntry
    {
        /// <summary>묶인 용병</summary>
        public MercenaryEntry Member { get; }

        /// <summary>묶인 자리</summary>
        public Vector3 Position { get; }

        /// <summary>남은 체력 (0~1)</summary>
        public float HpRatio { get; }

        #region TiedEntry - 묶인 용병·자리·남은 체력을 받음
        /// <param name="member">묶인 용병</param>
        /// <param name="position">묶인 자리</param>
        /// <param name="hpRatio">남은 체력 (0~1)</param>
        public TiedEntry(MercenaryEntry member, Vector3 position, float hpRatio)
        {
            Member = member ?? throw new ArgumentNullException(nameof(member));
            Position = position;
            HpRatio = hpRatio;
        }
        #endregion
    }
}
