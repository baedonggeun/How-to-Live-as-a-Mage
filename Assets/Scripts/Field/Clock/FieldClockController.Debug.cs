#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>숲 시계 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 판 시계·때 값 줄, 날짜 넣기, 그날 시각 넣기, 시계만 빨리 흐르게 하는 배속 (적·용병 속도는 그대로), 다음 날 직전으로 옮기기, 그날 안에서 때로 바로 가기 (자기 시계 데이터만 씀)</summary>
    public sealed partial class FieldClockController
    {
        /// <summary>다음 날까지 남길 판 시간 (초)</summary>
        const float DebugDayLead = 3f;

        /// <summary>시계 배속 최대</summary>
        const int DebugSpeedMax = 600;

        /// <summary>시계 배속 (1 = 보통. Update가 판 시간에 곱함, 숲을 나가면 1로)</summary>
        int _debugSpeed = 1;

        #region DebugStatus - 판 시각·날짜 (시계를 받기 전엔 -)
        [DebugControl("시계", "시계")]
        string DebugStatus => _data == null ? "-" : string.Format(CultureInfo.InvariantCulture, "{0:F0}초 · {1}일째", _data.PlaySeconds, _data.Day);
        #endregion

        #region DebugPart - 지금 때와 그 때가 끝나기까지 남은 시간
        [DebugControl("시계", "때")]
        string DebugPart => string.Format(CultureInfo.InvariantCulture, "{0} ({1:F0}초 남음)", DebugPartName(Part),
            DayPartCalculator.StartOf(Part) + DayPartCalculator.LengthOf(Part) - TimeOfDay);
        #endregion

        #region DebugDay - 날짜 (넣으면 그날 아침으로. 1 이상)
        [DebugControl("시계", "날짜")]
        int DebugDay
        {
            get => _data != null ? _data.Day : 1;
            set
            {
                if (_data == null) return;
                _data.PlaySeconds = (Mathf.Max(1, value) - 1) * ClockEntry.DaySeconds;
            }
        }
        #endregion

        #region DebugTimeOfDay - 그날 흐른 시간 (초, 0~599. 날짜는 그대로. 300 저녁, 360 밤, 540 새벽)
        [DebugControl("시계", "그날 시각 (초)")]
        int DebugTimeOfDay
        {
            get => _data != null ? (int)TimeOfDay : 0;
            set
            {
                if (_data == null) return;
                _data.PlaySeconds = (_data.Day - 1) * ClockEntry.DaySeconds + Mathf.Clamp(value, 0, (int)ClockEntry.DaySeconds - 1);
            }
        }
        #endregion

        #region DebugSpeed - 시계 배속 (1~600. 하루 10분이 60배면 10초)
        [DebugControl("시계", "시계 배속")]
        int DebugSpeed
        {
            get => _debugSpeed;
            set => _debugSpeed = Mathf.Clamp(value, 1, DebugSpeedMax);
        }
        #endregion

        #region DebugNextDaySoon - 판 시각을 지금 날 끝 3초 전으로 (이미 그 안이면 그대로)
        [DebugControl("시계", "다음 날 직전으로")]
        string DebugNextDaySoon()
        {
            if (_data == null) return "시계를 아직 안 받음";
            // 지금 날 끝 3초 전 판 시각
            float at = _data.Day * ClockEntry.DaySeconds - DebugDayLead;
            if (_data.PlaySeconds < at) _data.PlaySeconds = at;
            return string.Format(CultureInfo.InvariantCulture, "{0}일째 끝 3초 전으로 (3초 뒤 {1}일째)", _data.Day, _data.Day + 1);
        }
        #endregion

        #region DebugToDay - 오늘 낮(아침)으로
        [DebugControl("시계", "낮으로")]
        string DebugToDay() => DebugGoTo(DayPart.Day);
        #endregion

        #region DebugToEvening - 오늘 저녁으로
        [DebugControl("시계", "저녁으로")]
        string DebugToEvening() => DebugGoTo(DayPart.Evening);
        #endregion

        #region DebugToNight - 오늘 밤으로
        [DebugControl("시계", "밤으로")]
        string DebugToNight() => DebugGoTo(DayPart.Night);
        #endregion

        #region DebugToDawn - 오늘 새벽으로
        [DebugControl("시계", "새벽으로")]
        string DebugToDawn() => DebugGoTo(DayPart.Dawn);
        #endregion

        #region DebugGoTo - 판 시각을 오늘 그 때의 하늘이 다 된 순간으로: 낮·밤은 시작, 저녁·새벽은 한가운데 (이미 지났으면 되돌아감. 날짜는 그대로). 한 일
        /// <param name="part">갈 때</param>
        public string DebugGoTo(DayPart part)
        {
            if (_data == null) return "시계를 아직 안 받음";
            // 그 때가 시작하고 하늘이 다 바뀌기까지 (초)
            float ready = part is DayPart.Evening or DayPart.Dawn ? DayPartCalculator.LengthOf(part) * 0.5f : 0f;
            _data.PlaySeconds = (_data.Day - 1) * ClockEntry.DaySeconds + DayPartCalculator.StartOf(part) + ready;
            return string.Format(CultureInfo.InvariantCulture, "{0}일째 {1}으로 ({2:F0}초 남음)", _data.Day, DebugPartName(part), DayPartCalculator.LengthOf(part) - ready);
        }
        #endregion

        #region DebugPartName - 때 이름 (패널 글)
        /// <param name="part">때</param>
        static string DebugPartName(DayPart part) => part switch
        {
            DayPart.Evening => "저녁",
            DayPart.Night => "밤",
            DayPart.Dawn => "새벽",
            _ => "낮",
        };
        #endregion
    }
}
#endif
