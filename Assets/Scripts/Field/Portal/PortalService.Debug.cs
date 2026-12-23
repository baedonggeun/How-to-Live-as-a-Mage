#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>차원문 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 발견 수 값 줄, 발견 기록 지우기, 열린 자리 다시 뽑기, 가장 가까운 안 발견 차원문 (숲 상태가 씀)</summary>
    public sealed partial class PortalService
    {
        #region DebugStatus - 발견한 차원문 / 차원문 수
        [DebugControl("숲", "차원문")]
        string DebugStatus => string.Format(CultureInfo.InvariantCulture, "발견 {0} / {1}", FoundCount, Total);
        #endregion

        #region DebugForget - 발견 기록을 지움 (자리는 그대로)
        [DebugControl("숲", "차원문 발견 지우기")]
        string DebugForget()
        {
            _data.Found.Clear();
            return "발견 기록을 지움 (문에서 36m 안에 가면 다시 발견)";
        }
        #endregion

        #region DebugReopen - 후보 자리를 다시 뽑아 옮김 (새 게임처럼. 발견 기록도 지움)
        [DebugControl("숲", "차원문 자리 다시 뽑기")]
        string DebugReopen()
        {
            _data.Found.Clear();
            _data.Sites.Clear();
            Place();
            return "후보 자리 셋 중에서 다시 뽑아 옮김 (둘레의 변이 짐승은 나갔다 들어와야 옮겨짐)";
        }
        #endregion

        #region DebugNearestHidden - 그 자리에서 가장 가까운 안 발견 차원문 (다 발견했으면 null)
        /// <param name="from">마법사 자리</param>
        public Transform DebugNearestHidden(Vector3 from)
        {
            // 찾은 차원문과 거리 제곱
            Transform best = null;
            float bestSq = float.MaxValue;
            foreach (PortalView portal in _portals)
            {
                if (portal == null || _data.Found.Contains(portal.Id)) continue;
                // 거리 제곱
                float sq = FlatSqr(portal.transform.position, from);
                if (sq >= bestSq) continue;
                bestSq = sq;
                best = portal.transform;
            }
            return best;
        }
        #endregion
    }
}
#endif
