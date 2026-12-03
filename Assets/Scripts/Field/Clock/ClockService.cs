using System;

namespace Mage
{
    /// <summary>판 시계 캡슐의 기지 쪽 (MonoBehaviour 아님. HubState가 만들고 이음): 시계 판 데이터를 받아 지금 날짜·주를 알려 주고, 여관 침대에서 자면 다음 날 아침(그날 0초)으로 넘김. 숲에서 흐르게 하는 건 FieldClockController</summary>
    public sealed partial class ClockService
    {
        /// <summary>시계 판 데이터</summary>
        readonly ClockEntry _data;

        /// <summary>지금 날짜 (1일부터)</summary>
        public int Day => _data.Day;

        /// <summary>지금 주 (1주부터)</summary>
        public int Week => _data.Week;

        #region ClockService - 시계 판 데이터를 받음
        /// <param name="data">시계 판 데이터</param>
        public ClockService(ClockEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }
        #endregion

        #region Sleep - 자고 일어남: 판 시각을 다음 날 0초로 (그날 남은 시간은 버림). 새 날짜
        public int Sleep()
        {
            _data.PlaySeconds = _data.Day * ClockEntry.DaySeconds;
            return _data.Day;
        }
        #endregion
    }
}
