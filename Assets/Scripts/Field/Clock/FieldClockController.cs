using System;
using UnityEngine;

namespace Mage
{
    /// <summary>숲 시계 캡슐: 시계 판 데이터를 받아 게임 시간만큼 판 시간을 흐르게 하고 (숲에서만, 멈췄으면 안 흐름) 날짜가 넘어갈 때마다 하루씩 알림 (식량·날씨), 때(낮·저녁·밤·새벽)가 바뀌면 알림. 기지에서 잠으로 넘기는 건 ClockService</summary>
    public sealed partial class FieldClockController : MonoBehaviour
    {
        /// <summary>시계 판 데이터 (없으면 안 함)</summary>
        ClockEntry _data;

        /// <summary>마지막으로 알린 날짜 (받을 때 지금 날짜)</summary>
        int _day;

        /// <summary>마지막으로 알린 때 (받을 때 지금 때)</summary>
        DayPart _part;

        /// <summary>하루가 지남 (새 날짜. 디버그로 여러 날을 건너뛰면 하루마다 한 번씩)</summary>
        public event Action<int> DayPassed;

        /// <summary>때가 바뀜 (새 때. 디버그로 여러 때를 건너뛰면 마지막 때만)</summary>
        public event Action<DayPart> PartChanged;

        /// <summary>지금 날짜 (1일부터. 받기 전엔 1)</summary>
        public int Day => _data != null ? _data.Day : 1;

        /// <summary>그날 흐른 시간 (게임 초, 0 = 아침. 받기 전엔 0)</summary>
        public float TimeOfDay => _data != null ? DayPartCalculator.TimeOfDay(_data.PlaySeconds) : 0f;

        /// <summary>지금 때</summary>
        public DayPart Part => DayPartCalculator.PartAt(TimeOfDay);

        #region Init - 시계 판 데이터를 받고 지금 날짜·때를 알린 것으로 둠
        /// <param name="data">시계 판 데이터</param>
        public void Init(ClockEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _day = _data.Day;
            _part = Part;
        }
        #endregion

        #region Update - 멈췄으면 안 함. 시간을 더하고, 날짜가 넘어갔으면 넘어간 날마다 알림 (디버그로 날짜를 되돌렸으면 거기서부터 셈), 때가 바뀌었으면 알림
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
            // 지금 때
            DayPart part = Part;
            if (part == _part) return;
            _part = part;
            PartChanged?.Invoke(part);
        }
        #endregion
    }
}
