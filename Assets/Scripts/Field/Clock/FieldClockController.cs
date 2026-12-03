using System;
using UnityEngine;

namespace Mage
{
    /// <summary>숲 시계 캡슐: 시계 판 데이터를 받아 게임 시간만큼 판 시간을 흐르게 하고 (숲에서만, 멈췄으면 안 흐름) 날짜가 넘어갈 때마다 하루씩 알림 (식량). 기지에서 잠으로 넘기는 건 ClockService</summary>
    public sealed partial class FieldClockController : MonoBehaviour
    {
        /// <summary>시계 판 데이터 (없으면 안 함)</summary>
        ClockEntry _data;

        /// <summary>마지막으로 알린 날짜 (받을 때 지금 날짜)</summary>
        int _day;

        /// <summary>하루가 지남 (새 날짜. 디버그로 여러 날을 건너뛰면 하루마다 한 번씩)</summary>
        public event Action<int> DayPassed;

        /// <summary>지금 날짜 (1일부터. 받기 전엔 1)</summary>
        public int Day => _data != null ? _data.Day : 1;

        #region Init - 시계 판 데이터를 받고 지금 날짜를 알린 날짜로 둠
        /// <param name="data">시계 판 데이터</param>
        public void Init(ClockEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _day = _data.Day;
        }
        #endregion

        #region Update - 멈췄으면 안 함. 시간을 더하고, 날짜가 넘어갔으면 넘어간 날마다 알림 (디버그로 날짜를 되돌렸으면 거기서부터 셈)
        void Update()
        {
            if (_data == null) return;
            // 이번 프레임 게임 시간 (초)
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
#if UNITY_EDITOR
            // 디버그 패널 시계 배속 (에디터 전용)
            dt *= _debugSpeed;
#endif
            _data.PlaySeconds += dt;
            if (_data.Day < _day) _day = _data.Day;
            while (_day < _data.Day)
            {
                _day++;
                DayPassed?.Invoke(_day);
            }
        }
        #endregion
    }
}
