using UnityEngine;

namespace Mage
{
    /// <summary>판 시각 → 하루의 때: 하루 10분이 낮 5분 → 저녁 1분 → 밤 3분 → 새벽 1분 (기획 '낮밤과 날씨'). 하루의 0초가 낮의 시작</summary>
    public static class DayPartCalculator
    {
        /// <summary>낮 길이 (게임 초)</summary>
        const float DayLength = 300f;

        /// <summary>저녁 길이 (게임 초)</summary>
        const float EveningLength = 60f;

        /// <summary>밤 길이 (게임 초)</summary>
        const float NightLength = 180f;

        /// <summary>새벽 길이 (게임 초). 네 때를 더하면 하루 (ClockEntry.DaySeconds)</summary>
        const float DawnLength = 60f;

        #region TimeOfDay - 판 시각에서 그날 흐른 시간 (0 ~ 하루 길이, 초)
        /// <param name="playSeconds">판 시각 (초)</param>
        public static float TimeOfDay(float playSeconds) => Mathf.Repeat(playSeconds, ClockEntry.DaySeconds);
        #endregion

        #region PartAt - 그날 시각의 때
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        public static DayPart PartAt(float timeOfDay)
        {
            if (timeOfDay < StartOf(DayPart.Evening)) return DayPart.Day;
            if (timeOfDay < StartOf(DayPart.Night)) return DayPart.Evening;
            return timeOfDay < StartOf(DayPart.Dawn) ? DayPart.Night : DayPart.Dawn;
        }
        #endregion

        #region StartOf - 그 때가 시작하는 그날 시각 (초)
        /// <param name="part">때</param>
        public static float StartOf(DayPart part) => part switch
        {
            DayPart.Evening => DayLength,
            DayPart.Night => DayLength + EveningLength,
            DayPart.Dawn => DayLength + EveningLength + NightLength,
            _ => 0f,
        };
        #endregion

        #region LengthOf - 그 때의 길이 (초)
        /// <param name="part">때</param>
        public static float LengthOf(DayPart part) => part switch
        {
            DayPart.Evening => EveningLength,
            DayPart.Night => NightLength,
            DayPart.Dawn => DawnLength,
            _ => DayLength,
        };
        #endregion

        #region ProgressAt - 그날 시각이 그 때의 얼마쯤인지 (0 = 막 시작, 1 = 끝)
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        public static float ProgressAt(float timeOfDay)
        {
            // 지금 때
            DayPart part = PartAt(timeOfDay);
            return Mathf.Clamp01((timeOfDay - StartOf(part)) / LengthOf(part));
        }
        #endregion
    }
}
