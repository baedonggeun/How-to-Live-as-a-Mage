using UnityEngine;

namespace Mage
{
    /// <summary>판 시계 데이터 (RunEntry가 씬을 넘어 들고 다님). 숲에서는 FieldClockController가 흘리고, 기지에서는 ClockService가 잠으로 다음 날 아침으로 넘김</summary>
    public sealed class ClockEntry
    {
        /// <summary>하루 길이 (게임 초, 기획: 하루 10분)</summary>
        public const float DaySeconds = 600f;

        /// <summary>한 주 날 수 (기획: 7일 = 1주)</summary>
        public const int WeekDays = 7;

        /// <summary>판에서 흐른 게임 시간 (초). 숲에서 흐르고, 기지에서는 여관 침대에서 자면 다음 날 0초로 넘어감</summary>
        public float PlaySeconds { get; set; }

        /// <summary>지금 날짜 (1일부터)</summary>
        public int Day => 1 + Mathf.FloorToInt(PlaySeconds / DaySeconds);

        /// <summary>지금 주 (1주부터. 1~7일이 1주)</summary>
        public int Week => 1 + (Day - 1) / WeekDays;
    }
}
