#if UNITY_EDITOR
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>차원문 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 발견 수 값 줄, 발견 기록 지우기, 가장 가까운 안 발견 차원문과 어떤 자리가 어느 변이한 지역 안인지 (현장 상태가 씀), 변이한 지역마다 크기 바꿔 보기</summary>
    public sealed partial class PortalService
    {
        /// <summary>바꿔 볼 수 있는 가장 큰 크기 (m. 모양은 문에서 484m까지 재어 둠)</summary>
        const int DebugMaxSize = 470;

        /// <summary>차원문 이름 (변이한 지역의 Look 차례. 디버그 패널에만 보임)</summary>
        static readonly string[] DebugNames = { "수정 동굴", "화산", "하늘섬", "가라앉은 신전" };

        #region DebugStatus - 발견한 차원문 / 차원문 수
        [DebugControl("숲", "차원문")]
        string DebugStatus => string.Format(CultureInfo.InvariantCulture, "발견 {0} / {1}", FoundCount, Total);
        #endregion

        #region DebugForget - 발견 기록을 지움 (자리는 그대로)
        [DebugControl("숲", "차원문 발견 지우기")]
        public string DebugForget()
        {
            _data.Found.Clear();
            return "발견 기록을 지움 (문에서 36m 안에 가면 다시 발견)";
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

        #region DebugCrystalCave - 수정 동굴 둘레의 변이한 지역 크기 (바꾸면 땅 색과 안팎이 바로 바뀜. 다시 들어오면 원래대로)
        [DebugControl("변이한 지역", "수정 동굴 크기 (m)")]
        int DebugCrystalCave
        {
            get => DebugSizeOf(0);
            set => DebugResize(0, value);
        }
        #endregion

        #region DebugVolcano - 화산 둘레의 변이한 지역 크기
        [DebugControl("변이한 지역", "화산 크기 (m)")]
        int DebugVolcano
        {
            get => DebugSizeOf(1);
            set => DebugResize(1, value);
        }
        #endregion

        #region DebugSkyIsland - 하늘섬 둘레의 변이한 지역 크기
        [DebugControl("변이한 지역", "하늘섬 크기 (m)")]
        int DebugSkyIsland
        {
            get => DebugSizeOf(2);
            set => DebugResize(2, value);
        }
        #endregion

        #region DebugSunkenTemple - 가라앉은 신전 둘레의 변이한 지역 크기
        [DebugControl("변이한 지역", "가라앉은 신전 크기 (m)")]
        int DebugSunkenTemple
        {
            get => DebugSizeOf(3);
            set => DebugResize(3, value);
        }
        #endregion

        #region DebugAreaAt - 그 자리가 어느 변이한 지역 안인지와 그 문에서 땅 표면을 따라 잰 거리 (모양을 재어 둔 데보다 멀면 가장 가까운 문까지 곧은 거리)
        /// <param name="position">볼 자리</param>
        public string DebugAreaAt(Vector3 position)
        {
            // 땅을 따라 가장 가까운 변이한 지역과 그 문에서의 거리
            MutatedAreaView area = _portals.Select(portal => portal.Area).OrderBy(a => a.DistanceTo(position)).ThenBy(a => FlatSqr(a.transform.position, position)).First();
            float walk = area.DistanceTo(position);
            return float.IsInfinity(walk)
                ? string.Format(CultureInfo.InvariantCulture, "밖 (가장 가까운 {0} 문까지 곧게 {1:F0}m)", DebugNames[area.Look], Mathf.Sqrt(FlatSqr(area.transform.position, position)))
                : string.Format(CultureInfo.InvariantCulture, "{0} {1} (문에서 {2:F0}m, 크기 {3:F0}m)", DebugNames[area.Look], area.Contains(position) ? "안" : "밖", walk, area.Size);
        }
        #endregion

        #region DebugAreaOf - 그 차원문 둘레의 변이한 지역
        /// <param name="look">어느 차원문인지 (DebugNames 차례)</param>
        MutatedAreaView DebugAreaOf(int look) => _portals.Select(portal => portal.Area).First(area => area.Look == look);
        #endregion

        #region DebugSizeOf - 그 차원문 둘레의 변이한 지역 크기 (m)
        /// <param name="look">어느 차원문인지</param>
        int DebugSizeOf(int look) => Mathf.RoundToInt(DebugAreaOf(look).Size);
        #endregion

        #region DebugResize - 그 차원문 둘레의 변이한 지역 크기를 바꾸고 바닥을 다시 물들임
        /// <param name="look">어느 차원문인지</param>
        /// <param name="size">크기 (m, 0~470)</param>
        void DebugResize(int look, int size)
        {
            DebugAreaOf(look).DebugResize(Mathf.Clamp(size, 0, DebugMaxSize));
            ShowAreas();
        }
        #endregion
    }
}
#endif
