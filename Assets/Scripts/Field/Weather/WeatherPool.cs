namespace Mage
{
    /// <summary>하루 날씨 추첨: 맑음 60%, 비 20%, 안개 20% (임시)</summary>
    public static class WeatherPool
    {
        /// <summary>비가 나올 확률 (0~1, 임시)</summary>
        const float RainChance = 0.2f;

        /// <summary>안개가 나올 확률 (0~1, 임시). 나머지는 맑음</summary>
        const float FogChance = 0.2f;

        #region Draw - 뽑은 값으로 날씨를 고름
        /// <param name="roll">뽑은 값 (0~1)</param>
        public static Weather Draw(float roll)
        {
            if (roll < RainChance) return Weather.Rain;
            return roll < RainChance + FogChance ? Weather.Fog : Weather.Clear;
        }
        #endregion
    }
}
