using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 차원문 둘레의 변이한 지역: 등록하고, 어떤 자리가 안인지 답함
    public sealed partial class FieldService
    {
        /// <summary>등록된 변이한 지역</summary>
        readonly List<MutatedAreaView> _mutatedAreas = new();

        #region RegisterMutatedArea - 변이한 지역 등록 (비었거나 이미 있으면 무시)
        /// <param name="area">등록할 변이한 지역</param>
        public void RegisterMutatedArea(MutatedAreaView area)
        {
            if (area == null || _mutatedAreas.Contains(area)) return;
            _mutatedAreas.Add(area);
        }
        #endregion

        #region InMutatedArea - 그 자리가 어느 변이한 지역 안인지 (같은 층에서 봄)
        /// <param name="position">볼 자리</param>
        public bool InMutatedArea(Vector3 position)
        {
            foreach (MutatedAreaView area in _mutatedAreas)
                if (area != null && SameLevel(position, area.transform.position) && area.Contains(position)) return true;
            return false;
        }
        #endregion
    }
}
