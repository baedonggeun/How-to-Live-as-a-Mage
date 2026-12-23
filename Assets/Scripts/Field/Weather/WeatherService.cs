using System;
using Random = UnityEngine.Random;

namespace Mage
{
    /// <summary>날씨 캡슐 (MonoBehaviour 아님. FieldState가 만들고 이음): 날씨 판 데이터를 받아 하루에 한 번 뽑음. 같은 날엔 다시 안 뽑아서 전초기지에 들렀다 나와도 같은 날씨. 날씨가 주는 영향은 WeatherCalculator, 보이는 것은 SkyController</summary>
    public sealed partial class WeatherService
    {
        /// <summary>날씨 판 데이터</summary>
        readonly WeatherEntry _data;

        /// <summary>오늘 날씨 (Refresh 뒤)</summary>
        public Weather Now => _data.Now;

        #region WeatherService - 날씨 판 데이터를 받음
        /// <param name="data">날씨 판 데이터</param>
        public WeatherService(WeatherEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }
        #endregion

        #region Refresh - 그날 날씨를 아직 안 뽑았으면 뽑음 (숲에 들어올 때, 숲에서 하루가 지날 때)
        /// <param name="day">오늘 날짜</param>
        public void Refresh(int day)
        {
            if (_data.Day == day) return;
            _data.Day = day;
            _data.Now = WeatherPool.Draw(Random.value);
        }
        #endregion
    }
}
