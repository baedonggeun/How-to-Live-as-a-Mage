using UnityEngine;

namespace Mage
{
    /// <summary>하늘 모습 계산: 낮과 밤은 그대로 머물고, 저녁은 낮 → 저녁 → 밤, 새벽은 밤 → 새벽 → 낮으로 천천히 바뀜. 그 위에 날씨를 겹침</summary>
    public static class SkyCalculator
    {
        #region At - 그날 시각의 맑은 하늘 모습
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        /// <param name="day">낮</param>
        /// <param name="evening">저녁 한가운데</param>
        /// <param name="night">밤</param>
        /// <param name="dawn">새벽 한가운데</param>
        public static SkySpec At(float timeOfDay, in SkySpec day, in SkySpec evening, in SkySpec night, in SkySpec dawn)
        {
            // 그 때가 얼마쯤 지났는지 (0~1)
            float progress = DayPartCalculator.ProgressAt(timeOfDay);
            return DayPartCalculator.PartAt(timeOfDay) switch
            {
                DayPart.Evening => Through(day, evening, night, progress),
                DayPart.Night => night,
                DayPart.Dawn => Through(night, dawn, day, progress),
                _ => day,
            };
        }
        #endregion

        #region Over - 하늘 모습 위에 날씨를 weight만큼 겹침: 흐린 하늘을 덮고, 빛·주변광을 줄이고, 안개·빗줄기를 더함
        /// <param name="look">하늘 모습</param>
        /// <param name="weather">겹칠 날씨</param>
        /// <param name="weight">겹치는 정도 (0~1)</param>
        public static SkySpec Over(SkySpec look, in SkyWeatherEntry weather, float weight)
        {
            if (weight <= 0f) return look;
            // 원래 하늘 덮개가 흐린 하늘 밑으로 비치는 정도와, 겹친 뒤 덮는 정도
            float under = look.Cover * (1f - weight);
            float cover = weight + under;
            look.Top = Color.Lerp(weather.Top * look.Brightness, look.Top, under / cover);
            look.Horizon = Color.Lerp(weather.Horizon * look.Brightness, look.Horizon, under / cover);
            look.Cover = cover;
            look.LightPower *= Mathf.Lerp(1f, weather.LightScale, weight);
            // 주변광·하늘 반사에 곱할 배율
            float ambient = Mathf.Lerp(1f, weather.AmbientScale, weight);
            look.Ambient *= ambient;
            look.Reflection *= ambient;
            look.Fog += weather.Fog * weight;
            look.Rain = Mathf.Max(look.Rain, weather.Rain * weight);
            return look;
        }
        #endregion

        #region Through - 처음 모습에서 가운데 모습을 거쳐 끝 모습으로
        /// <param name="from">처음 모습</param>
        /// <param name="middle">가운데 모습</param>
        /// <param name="to">끝 모습</param>
        /// <param name="t">얼마쯤 왔는지 (0~1)</param>
        static SkySpec Through(in SkySpec from, in SkySpec middle, in SkySpec to, float t) =>
            t < 0.5f ? Blend(from, middle, t * 2f) : Blend(middle, to, t * 2f - 1f);
        #endregion

        #region Blend - 두 모습을 섞음 (천천히 시작해 천천히 끝남). 해와 달이 바뀌면 빛이 꺼진 가운데에서 자리·색을 바꿈
        /// <param name="from">처음 모습</param>
        /// <param name="to">끝 모습</param>
        /// <param name="t">얼마쯤 왔는지 (0~1)</param>
        static SkySpec Blend(in SkySpec from, in SkySpec to, float t)
        {
            // 부드럽게 바꾼 비율
            float blend = Mathf.SmoothStep(0f, 1f, t);
            var look = new SkySpec
            {
                LightHeight = Mathf.Lerp(from.LightHeight, to.LightHeight, blend),
                LightColor = Color.Lerp(from.LightColor, to.LightColor, blend),
                LightPower = Mathf.Lerp(from.LightPower, to.LightPower, blend),
                Ambient = Color.Lerp(from.Ambient, to.Ambient, blend),
                Reflection = Mathf.Lerp(from.Reflection, to.Reflection, blend),
                Top = Color.Lerp(from.Top, to.Top, blend),
                Horizon = Color.Lerp(from.Horizon, to.Horizon, blend),
                Cover = Mathf.Lerp(from.Cover, to.Cover, blend),
                Brightness = Mathf.Lerp(from.Brightness, to.Brightness, blend),
                Fog = Mathf.Lerp(from.Fog, to.Fog, blend),
                Rain = Mathf.Lerp(from.Rain, to.Rain, blend),
                Night = Mathf.Lerp(from.Night, to.Night, blend),
            };
            if (from.Night > 0f == to.Night > 0f) return look;
            // 지금 떠 있는 쪽 (앞 절반은 지는 쪽, 뒤 절반은 뜨는 쪽)
            SkySpec up = blend < 0.5f ? from : to;
            look.LightHeight = up.LightHeight;
            look.LightColor = up.LightColor;
            look.LightPower = up.LightPower * Mathf.Abs(blend * 2f - 1f);
            return look;
        }
        #endregion
    }
}
