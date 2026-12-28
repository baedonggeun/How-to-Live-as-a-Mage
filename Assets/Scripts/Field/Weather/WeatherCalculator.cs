namespace Mage
{
    /// <summary>날씨가 주는 영향 (기획 '낮밤과 날씨'): 비 = 불 주문이 약해지고 전기가 젖은 적에게 번짐, 안개 = 적이 늦게 알아챔</summary>
    public static class WeatherCalculator
    {
        /// <summary>약해지는 쪽 위력 배율 (차원문 둘레의 변이한 지역과 같은 규칙)</summary>
        const float WeakScale = 0.75f;

        /// <summary>안개에서 적이 알아채는 거리 배율 (임시)</summary>
        const float FogNoticeScale = 0.5f;

        /// <summary>비에 젖은 적에게 전기가 번지는 거리 (m, 임시)</summary>
        public const float ShockRadius = 4f;

        /// <summary>번진 전기의 피해 배율 (맞은 피해 기준, 임시)</summary>
        public const float ShockScale = 0.5f;

        #region PowerScale - 이 날씨에서 그 원소 주문의 위력 배율 (비면 불이 약해짐)
        /// <param name="weather">날씨</param>
        /// <param name="element">주문 원소</param>
        public static float PowerScale(Weather weather, SpellElement element) =>
            weather == Weather.Rain && (element & SpellElement.Fire) != 0 ? WeakScale : 1f;
        #endregion

        #region SpreadsShock - 이 날씨에서 그 원소 주문이 둘레의 적에게 번지는지 (비 오는 날의 전기)
        /// <param name="weather">날씨</param>
        /// <param name="element">주문 원소</param>
        public static bool SpreadsShock(Weather weather, SpellElement element) =>
            weather == Weather.Rain && (element & SpellElement.Electric) != 0;
        #endregion

        #region NoticeScale - 이 날씨에서 적이 알아채는 거리 배율 (안개면 짧아짐)
        /// <param name="weather">날씨</param>
        public static float NoticeScale(Weather weather) => weather == Weather.Fog ? FogNoticeScale : 1f;
        #endregion
    }
}
