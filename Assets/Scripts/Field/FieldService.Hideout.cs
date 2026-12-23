using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 동물이 숨는 곳: 토끼 굴·산양 절벽·비버 연못을 등록하고, 가까운 곳을 찾아 줌
    public sealed partial class FieldService
    {
        /// <summary>등록된 숨는 곳</summary>
        readonly List<HideoutView> _hideouts = new();

        #region RegisterHideout - 숨는 곳 등록 (비었거나 이미 있으면 무시)
        /// <param name="hideout">등록할 곳</param>
        public void RegisterHideout(HideoutView hideout)
        {
            if (hideout == null || _hideouts.Contains(hideout)) return;
            _hideouts.Add(hideout);
        }
        #endregion

        #region NearestHideout - 그 종류의 숨는 곳 중 기준점과 같은 층에서 입구가 가장 가까운 것 (평면 거리). 없으면 null
        /// <param name="kind">종류</param>
        /// <param name="from">기준점</param>
        public HideoutView NearestHideout(HideoutKind kind, Vector3 from)
        {
            // 찾은 곳과 거리 제곱
            HideoutView best = null;
            float bestSq = float.MaxValue;
            foreach (HideoutView hideout in _hideouts)
            {
                if (hideout == null || hideout.Kind != kind || !SameLevel(hideout.Mouth.position, from)) continue;
                // 입구까지 평면 거리 제곱
                float sq = Flat(hideout.Mouth.position - from).sqrMagnitude;
                if (sq >= bestSq) continue;
                bestSq = sq;
                best = hideout;
            }
            return best;
        }
        #endregion
    }
}
