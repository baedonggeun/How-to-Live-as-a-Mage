#if UNITY_EDITOR
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>무리의 건물 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 서 있는 건물과 불탄 건물 값 줄, 지금 모습으로 바로 바꾸기</summary>
    public sealed partial class CampService
    {
        #region DebugStatus - 자리마다 '자리 id 단계'나 '자리 id 불탐' (안 보이는 것은 뺌)
        [DebugControl("건물", "서 있는 건물")]
        string DebugStatus
        {
            get
            {
                // 보이는 건물
                string[] shown = _camps.Select(DebugLine).Where(line => line.Length > 0).ToArray();
                return shown.Length == 0 ? "없음" : string.Join(", ", shown);
            }
        }
        #endregion

        #region DebugShow - 건물을 다 지금 모습으로 바꿈 (눈앞에 있는 것도)
        [DebugControl("건물", "지금 모습으로 바로 바꾸기")]
        string DebugShow()
        {
            Open(_party);
            return DebugStatus;
        }
        #endregion

        #region DebugLine - 건물 하나의 모습 (안 보이면 빈 글)
        /// <param name="camp">건물</param>
        static string DebugLine(CampView camp)
        {
            if (camp.Ruin != null && camp.Ruin.activeSelf) return camp.Point.Id + " 불탐";
            // 켜진 가장 높은 단계 (없으면 -1)
            int stage = System.Array.FindLastIndex(camp.Stages, group => group != null && group.activeSelf);
            return stage < 0 ? string.Empty : string.Format(CultureInfo.InvariantCulture, "{0} {1}단계", camp.Point.Id, stage);
        }
        #endregion
    }
}
#endif
