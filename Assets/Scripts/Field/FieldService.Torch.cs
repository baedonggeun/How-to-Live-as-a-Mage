using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 불빛: 지금 켜진 횃불, 밤인지, 포효가 둘레의 횃불을 끄는 것 (불빛을 보고 찾아와 끄는 몬스터가 물음)
    public sealed partial class FieldService
    {
        /// <summary>지금 켜진 횃불을 묻는 곳 (상태가 횃불 캡슐과 이음. 안 이었으면 없음)</summary>
        public Func<IReadOnlyList<TorchView>> LitTorches { get; set; } = Array.Empty<TorchView>;

        /// <summary>지금 밤인지 묻는 곳 (상태가 시계와 이음. 안 이었으면 밤이 아님)</summary>
        public Func<bool> NightNow { get; set; } = () => false;

        /// <summary>포효에 둘레의 횃불이 꺼져야 함 (포효한 자리, 닿는 거리. 상태가 횃불 캡슐에 넘김)</summary>
        public event Action<Vector3, float> TorchesBlownOut;

        #region NearestTorch - 같은 층에서 그 거리 안에 켜져 있는 가장 가까운 횃불 (없으면 null)
        /// <param name="from">기준점</param>
        /// <param name="maxDistance">최대 거리 (m)</param>
        public TorchView NearestTorch(Vector3 from, float maxDistance)
        {
            // 찾은 횃불과 거리
            TorchView best = null;
            float bestDistance = maxDistance;
            IReadOnlyList<TorchView> torches = LitTorches();
            for (int i = 0; i < torches.Count; i++)
            {
                if (torches[i] == null || !SameLevel(torches[i].transform.position, from)) continue;
                // 거리
                float distance = Distance(from, torches[i].transform.position);
                if (distance > bestDistance) continue;
                bestDistance = distance;
                best = torches[i];
            }
            return best;
        }
        #endregion

        #region BlowOutTorches - 포효함: 그 거리 안의 횃불이 꺼지게 알림
        /// <param name="from">포효한 자리</param>
        /// <param name="radius">닿는 거리 (m)</param>
        public void BlowOutTorches(Vector3 from, float radius) => TorchesBlownOut?.Invoke(from, radius);
        #endregion
    }
}
