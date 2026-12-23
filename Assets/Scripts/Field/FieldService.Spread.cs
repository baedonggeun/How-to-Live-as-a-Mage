using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 차원문 번짐: 번짐을 등록하고, 어떤 자리가 번짐 안인지 답함
    public sealed partial class FieldService
    {
        /// <summary>등록된 번짐</summary>
        readonly List<PortalSpreadView> _spreads = new();

        #region RegisterSpread - 번짐 등록 (비었거나 이미 있으면 무시)
        /// <param name="spread">등록할 번짐</param>
        public void RegisterSpread(PortalSpreadView spread)
        {
            if (spread == null || _spreads.Contains(spread)) return;
            _spreads.Add(spread);
        }
        #endregion

        #region InSpread - 그 자리가 어느 번짐 안인지 (같은 층에서 봄)
        /// <param name="position">볼 자리</param>
        public bool InSpread(Vector3 position)
        {
            foreach (PortalSpreadView spread in _spreads)
                if (spread != null && SameLevel(position, spread.transform.position) && spread.Contains(position)) return true;
            return false;
        }
        #endregion
    }
}
