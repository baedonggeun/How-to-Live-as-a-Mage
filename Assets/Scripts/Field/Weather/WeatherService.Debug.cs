#if UNITY_EDITOR
using System.Globalization;

namespace Mage
{
    /// <summary>날씨 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 오늘 날씨 값 줄, 날씨 고르기 (자기 날씨 데이터만 씀. 하늘은 천천히 따라 바뀌고, 다음 날 아침엔 다시 뽑음)</summary>
    public sealed partial class WeatherService
    {
        #region DebugStatus - 오늘 날씨와 뽑은 날
        [DebugControl("날씨", "오늘 날씨")]
        string DebugStatus => string.Format(CultureInfo.InvariantCulture, "{0} ({1}일째에 뽑음)", DebugName(_data.Now), _data.Day);
        #endregion

        #region DebugClear - 맑음으로
        [DebugControl("날씨", "맑음으로")]
        string DebugClear() => DebugSet(Weather.Clear);
        #endregion

        #region DebugRain - 비로
        [DebugControl("날씨", "비로")]
        string DebugRain() => DebugSet(Weather.Rain);
        #endregion

        #region DebugFog - 안개로
        [DebugControl("날씨", "안개로")]
        string DebugFog() => DebugSet(Weather.Fog);
        #endregion

        #region DebugSet - 오늘 날씨를 바꿈. 한 일
        /// <param name="weather">바꿀 날씨</param>
        string DebugSet(Weather weather)
        {
            _data.Now = weather;
            return string.Format(CultureInfo.InvariantCulture, "오늘 날씨 = {0} (하늘은 천천히 바뀜)", DebugName(weather));
        }
        #endregion

        #region DebugName - 날씨 이름 (패널 글)
        /// <param name="weather">날씨</param>
        static string DebugName(Weather weather) => weather switch
        {
            Weather.Rain => "비",
            Weather.Fog => "안개",
            _ => "맑음",
        };
        #endregion
    }
}
#endif
