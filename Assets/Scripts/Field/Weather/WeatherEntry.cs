namespace Mage
{
    /// <summary>날씨 판 데이터 (WeatherService만 만짐. 씬을 넘어도 그대로)</summary>
    public sealed class WeatherEntry
    {
        /// <summary>날씨를 뽑은 날 (아직 안 뽑았으면 0)</summary>
        public int Day { get; set; }

        /// <summary>그날 날씨</summary>
        public Weather Now { get; set; }
    }
}
