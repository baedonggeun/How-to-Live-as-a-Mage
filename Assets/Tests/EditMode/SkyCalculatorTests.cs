using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>하늘 모습 계산: 때마다 어떤 모습인지, 해와 달이 바뀌는 순간, 날씨가 겹치는 정도</summary>
    public sealed class SkyCalculatorTests
    {
        /// <summary>견줄 때 봐주는 차이</summary>
        const float Tolerance = 0.001f;

        /// <summary>낮 (덮개 없음)</summary>
        static readonly SkySpec Day = new() { LightHeight = 50f, LightColor = Color.white, LightPower = 1f, Ambient = Color.white, Reflection = 1f, Top = Color.blue, Horizon = Color.white, Brightness = 1f };

        /// <summary>저녁</summary>
        static readonly SkySpec Evening = new() { LightHeight = 10f, LightColor = Color.red, LightPower = 0.8f, Ambient = Color.gray, Reflection = 0.5f, Top = Color.black, Horizon = Color.red, Cover = 1f, Brightness = 0.5f };

        /// <summary>밤 (달)</summary>
        static readonly SkySpec Night = new() { LightHeight = 40f, LightColor = Color.cyan, LightPower = 0.2f, Ambient = Color.gray, Reflection = 0.1f, Top = Color.black, Horizon = Color.blue, Cover = 1f, Brightness = 0.2f, Night = 1f };

        /// <summary>새벽</summary>
        static readonly SkySpec Dawn = new() { LightHeight = 12f, LightColor = Color.yellow, LightPower = 0.7f, Ambient = Color.gray, Reflection = 0.4f, Top = Color.black, Horizon = Color.yellow, Cover = 1f, Brightness = 0.6f };

        /// <summary>비</summary>
        static readonly SkyWeatherEntry Rainy = new() { Top = Color.gray, Horizon = Color.white, LightScale = 0.5f, AmbientScale = 0.8f, Fog = 0.01f, Rain = 1f };

        #region At - 그날 시각의 모습 (정한 네 모습으로)
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        static SkySpec At(float timeOfDay) => SkyCalculator.At(timeOfDay, Day, Evening, Night, Dawn);
        #endregion

        #region DayStaysAsWritten - 낮 동안은 정한 모습 그대로
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        [TestCase(0f)]
        [TestCase(150f)]
        [TestCase(299f)]
        public void DayStaysAsWritten(float timeOfDay) => Assert.That(At(timeOfDay), Is.EqualTo(Day));
        #endregion

        #region NightStaysAsWritten - 밤 동안은 정한 모습 그대로
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        [TestCase(360f)]
        [TestCase(450f)]
        [TestCase(539f)]
        public void NightStaysAsWritten(float timeOfDay) => Assert.That(At(timeOfDay), Is.EqualTo(Night));
        #endregion

        #region LookNeverJumps - 때가 바뀌는 순간 모습이 튀지 않음 (앞뒤 0.01초 차이가 작음)
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        [TestCase(300f)]
        [TestCase(330f)]
        [TestCase(345f)]
        [TestCase(360f)]
        [TestCase(540f)]
        [TestCase(555f)]
        [TestCase(570f)]
        public void LookNeverJumps(float timeOfDay)
        {
            // 바로 앞·바로 뒤 모습
            SkySpec before = At(timeOfDay - 0.005f);
            SkySpec after = At(timeOfDay + 0.005f);
            Assert.That(after.LightPower, Is.EqualTo(before.LightPower).Within(0.01f), "빛의 세기");
            Assert.That(after.Cover, Is.EqualTo(before.Cover).Within(0.01f), "덮는 정도");
            Assert.That(after.Night, Is.EqualTo(before.Night).Within(0.01f), "윤곽 정도");
            Assert.That(after.Horizon.r, Is.EqualTo(before.Horizon.r).Within(0.01f), "지평선 색");
        }
        #endregion

        #region MiddleOfEveningAndDawnIsTheirLook - 저녁·새벽 한가운데는 정한 모습
        [Test]
        public void MiddleOfEveningAndDawnIsTheirLook()
        {
            // 저녁 한가운데, 새벽 한가운데
            SkySpec evening = At(330f);
            SkySpec dawn = At(570f);
            Assert.That(evening.LightHeight, Is.EqualTo(Evening.LightHeight).Within(Tolerance));
            Assert.That(evening.LightPower, Is.EqualTo(Evening.LightPower).Within(Tolerance));
            Assert.That(evening.Night, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(dawn.LightHeight, Is.EqualTo(Dawn.LightHeight).Within(Tolerance));
            Assert.That(dawn.LightPower, Is.EqualTo(Dawn.LightPower).Within(Tolerance));
            Assert.That(dawn.Night, Is.EqualTo(0f).Within(Tolerance));
        }
        #endregion

        #region SunAndMoonSwapInTheDark - 해가 지고 달이 뜨는 사이 빛이 꺼지고, 그 앞은 해, 뒤는 달
        [Test]
        public void SunAndMoonSwapInTheDark()
        {
            // 저녁 뒤 절반의 가운데 (345초)와 그 앞뒤
            SkySpec before = At(340f);
            SkySpec middle = At(345f);
            SkySpec after = At(350f);
            Assert.That(before.LightHeight, Is.EqualTo(Evening.LightHeight).Within(Tolerance), "아직 해");
            Assert.That(before.LightColor, Is.EqualTo(Evening.LightColor));
            Assert.That(middle.LightPower, Is.EqualTo(0f).Within(Tolerance), "바뀌는 순간엔 빛이 없음");
            Assert.That(after.LightHeight, Is.EqualTo(Night.LightHeight).Within(Tolerance), "이제 달");
            Assert.That(after.LightColor, Is.EqualTo(Night.LightColor));
        }
        #endregion

        #region WeatherWithNoWeightChangesNothing - 안 겹치면 그대로
        [Test]
        public void WeatherWithNoWeightChangesNothing() => Assert.That(SkyCalculator.Over(Evening, Rainy, 0f), Is.EqualTo(Evening));
        #endregion

        #region FullWeatherCoversTheSky - 다 겹치면 흐린 하늘이 다 덮고 빛·주변광이 줄고 비가 옴
        [Test]
        public void FullWeatherCoversTheSky()
        {
            // 비 오는 저녁
            SkySpec look = SkyCalculator.Over(Evening, Rainy, 1f);
            Assert.That(look.Cover, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(look.Horizon.r, Is.EqualTo(Rainy.Horizon.r * Evening.Brightness).Within(Tolerance), "저녁만큼 어두운 흐린 하늘");
            Assert.That(look.LightPower, Is.EqualTo(0.4f).Within(Tolerance));
            Assert.That(look.Reflection, Is.EqualTo(0.4f).Within(Tolerance));
            Assert.That(look.Ambient.r, Is.EqualTo(Evening.Ambient.r * 0.8f).Within(Tolerance));
            Assert.That(look.Fog, Is.EqualTo(0.01f).Within(Tolerance));
            Assert.That(look.Rain, Is.EqualTo(1f).Within(Tolerance));
        }
        #endregion

        #region HalfWeatherHalfCoversClearSky - 맑은 낮에 절반만 겹치면 기본 하늘이 절반 비침
        [Test]
        public void HalfWeatherHalfCoversClearSky()
        {
            // 비가 절반 온 낮
            SkySpec look = SkyCalculator.Over(Day, Rainy, 0.5f);
            Assert.That(look.Cover, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(look.Top.r, Is.EqualTo(Rainy.Top.r).Within(Tolerance), "덮는 색은 흐린 하늘색");
            Assert.That(look.LightPower, Is.EqualTo(0.75f).Within(Tolerance));
            Assert.That(look.Rain, Is.EqualTo(0.5f).Within(Tolerance));
        }
        #endregion
    }
}
