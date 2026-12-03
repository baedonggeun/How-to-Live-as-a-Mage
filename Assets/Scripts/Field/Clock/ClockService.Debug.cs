#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>판 시계 캡슐(기지 쪽) 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 날짜·주 값 줄, 날짜 넣기, 이번 주 마지막 날로 옮기기 (자기 시계 데이터만 씀. 주 갱신·방값 끝은 자고 일어나거나 다시 들어와야 반영)</summary>
    public sealed partial class ClockService
    {
        #region DebugStatus - 날짜·주·판 시각
        [DebugControl("시계", "시계")]
        string DebugStatus => string.Format(CultureInfo.InvariantCulture, "{0}일째 · {1}주째 ({2:F0}초)", Day, Week, _data.PlaySeconds);
        #endregion

        #region DebugDay - 날짜 (넣으면 그날 아침으로. 1 이상)
        [DebugControl("시계", "날짜")]
        int DebugDay
        {
            get => Day;
            set => _data.PlaySeconds = (Mathf.Max(1, value) - 1) * ClockEntry.DaySeconds;
        }
        #endregion

        #region DebugWeekEnd - 이번 주 마지막 날(7의 배수 날) 아침으로 (자면 다음 주)
        [DebugControl("시계", "이번 주 마지막 날로")]
        string DebugWeekEnd()
        {
            // 이번 주 마지막 날
            int last = Week * ClockEntry.WeekDays;
            _data.PlaySeconds = (last - 1) * ClockEntry.DaySeconds;
            return string.Format(CultureInfo.InvariantCulture, "{0}일째 아침으로 (자면 {1}주째)", last, Week + 1);
        }
        #endregion
    }
}
#endif
