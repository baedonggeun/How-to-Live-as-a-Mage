using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage.Tests
{
    /// <summary>하늘과 빛 계산: 해·달이 뜨고 지는 때와 자리, 바뀌는 순간, 밤에 보이는 거리, 날씨, 빛줄기, 해를 볼 때 앞면을 비추는 빛, 모형과 같은 값</summary>
    public sealed class SkyCalculatorTests
    {
        /// <summary>견줄 때 봐주는 차이</summary>
        const float Tolerance = 0.001f;

        /// <summary>한낮 (해가 가장 높을 때, 초)</summary>
        const float Noon = 150f;

        /// <summary>해 질 때 (해가 5도쯤 남음, 초)</summary>
        const float Sunset = 314f;

        /// <summary>한밤 (달이 가장 높을 때, 초)</summary>
        const float Midnight = 450f;

        /// <summary>해 뜰 때 (해가 6도쯤 오름, 초)</summary>
        const float Sunrise = 588f;

        #region At - 맑은 날 그 시각의 하늘과 빛
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        static SkySpec At(float timeOfDay) => SkyCalculator.At(timeOfDay, 0f, 0f);
        #endregion

        #region SunRisesInEastAndSetsInWest - 저녁 한가운데 서쪽으로 지고, 새벽 한가운데 동쪽에서 뜸
        [Test]
        public void SunRisesInEastAndSetsInWest()
        {
            Assert.That(At(330f).SunHeight, Is.EqualTo(0f).Within(0.01f), "저녁 한가운데 지평선");
            Assert.That(At(330f).Sun.x, Is.LessThan(-0.9f), "서쪽");
            Assert.That(At(570f).SunHeight, Is.EqualTo(0f).Within(0.01f), "새벽 한가운데 지평선");
            Assert.That(At(570f).Sun.x, Is.GreaterThan(0.9f), "동쪽");
            Assert.That(At(Noon).SunHeight, Is.EqualTo(55f).Within(0.01f), "한낮이 가장 높음");
        }
        #endregion

        #region MoonLightsTheNight - 낮에는 해가, 밤에는 반대편에 뜬 달이 땅을 비춤
        [Test]
        public void MoonLightsTheNight()
        {
            // 한낮과 한밤
            SkySpec noon = At(Noon);
            SkySpec midnight = At(Midnight);
            Assert.That(noon.LightFrom, Is.EqualTo(noon.Sun));
            Assert.That(midnight.LightFrom, Is.EqualTo(-midnight.Sun));
            Assert.That(midnight.LightFrom.y, Is.GreaterThan(0.8f), "달이 높이 뜸");
            Assert.That(midnight.Light.maxColorComponent, Is.GreaterThan(0f));
            Assert.That(noon.Night, Is.EqualTo(0f));
            Assert.That(midnight.Night, Is.EqualTo(1f));
        }
        #endregion

        #region SunAndMoonSwapInTheDark - 해와 달이 바뀌는 순간에는 둘 다 꺼져 있음 (그림자가 안 튐)
        /// <param name="from">살펴볼 때의 시작 (초)</param>
        /// <param name="to">살펴볼 때의 끝 (초)</param>
        [TestCase(300f, 420f)]
        [TestCase(480f, 600f)]
        public void SunAndMoonSwapInTheDark(float from, float to)
        {
            // 바뀐 횟수
            int swaps = 0;
            SkySpec before = At(from);
            for (float time = from + 0.1f; time < to; time += 0.1f)
            {
                SkySpec now = At(time);
                if (Vector3.Dot(before.LightFrom, now.LightFrom) < 0f)
                {
                    swaps++;
                    Assert.That(before.Light.maxColorComponent, Is.LessThan(Tolerance), $"{time:F1}초 바로 앞");
                    Assert.That(now.Light.maxColorComponent, Is.LessThan(Tolerance), $"{time:F1}초 바로 뒤");
                }
                before = now;
            }
            Assert.That(swaps, Is.EqualTo(1));
        }
        #endregion

        #region LookNeverJumps - 하루 내내 빛, 주변광, 밝기, 밤이 된 정도가 튀지 않음 (0.1초 차이가 작음)
        /// <param name="rain">비</param>
        /// <param name="fog">안개</param>
        [TestCase(0f, 0f)]
        [TestCase(1f, 0f)]
        [TestCase(0f, 1f)]
        public void LookNeverJumps(float rain, float fog)
        {
            SkySpec before = SkyCalculator.At(0f, rain, fog);
            for (float time = 0.1f; time < 600f; time += 0.1f)
            {
                SkySpec now = SkyCalculator.At(time, rain, fog);
                Assert.That(now.Light.maxColorComponent, Is.EqualTo(before.Light.maxColorComponent).Within(0.06f), $"{time:F1}초 빛");
                Assert.That(now.Above.g, Is.EqualTo(before.Above.g).Within(0.01f), $"{time:F1}초 주변광");
                Assert.That(now.Exposure, Is.EqualTo(before.Exposure).Within(0.15f), $"{time:F1}초 화면 밝기");
                Assert.That(now.Night, Is.EqualTo(before.Night).Within(0.02f), $"{time:F1}초 밤이 된 정도");
                before = now;
            }
        }
        #endregion

        #region NightSwallowsDistance - 밤에는 정한 거리에서 6%만 보이고, 가까울수록 잘 보임. 낮에는 안 어두움
        /// <param name="distance">거리 (m)</param>
        /// <param name="seen">보이는 비율</param>
        [TestCase(10f, 0.73f)]
        [TestCase(20f, 0.29f)]
        [TestCase(30f, 0.06f)]
        public void NightSwallowsDistance(float distance, float seen)
        {
            // 밤에 보이는 거리가 30m일 때 진하기
            float density = SkyCalculator.NightDensity(30f, 1f);
            Assert.That(Mathf.Exp(-Mathf.Pow(distance * density, 2f)), Is.EqualTo(seen).Within(0.01f));
            Assert.That(SkyCalculator.NightDensity(30f, 0f), Is.EqualTo(0f), "낮");
        }
        #endregion

        #region ShaftsFollowSunAndWeather - 빛줄기는 해가 낮을 때 보이고, 안개 낀 날 3배 진하고, 한낮·비·밤에는 없음
        [Test]
        public void ShaftsFollowSunAndWeather()
        {
            // 해 질 때 맑은 날의 빛줄기
            float clear = At(Sunset).Shafts;
            Assert.That(clear, Is.GreaterThan(0f));
            Assert.That(SkyCalculator.At(Sunset, 0f, 1f).Shafts / clear, Is.EqualTo(3.1f).Within(0.1f), "안개");
            Assert.That(SkyCalculator.At(Sunset, 1f, 0f).Shafts, Is.EqualTo(0f), "비");
            Assert.That(At(Noon).Shafts, Is.EqualTo(0f), "한낮");
            Assert.That(At(Midnight).Shafts, Is.EqualTo(0f), "밤");
        }
        #endregion

        #region WeatherHidesTheSun - 비와 안개는 햇빛을 가리고 주변광을 회색으로 만듦
        [Test]
        public void WeatherHidesTheSun()
        {
            // 비 오는 한낮
            SkySpec rainy = SkyCalculator.At(Noon, 1f, 0f);
            Assert.That(At(Noon).Direct, Is.EqualTo(1f));
            Assert.That(rainy.Direct, Is.EqualTo(0.05f).Within(Tolerance));
            Assert.That(SkyCalculator.At(Noon, 0f, 1f).Direct, Is.EqualTo(0.22f).Within(Tolerance));
            Assert.That(rainy.Above.b / rainy.Above.r, Is.EqualTo(1.06f / 0.93f).Within(0.01f), "파란 하늘빛이 아니라 회색");
            Assert.That(At(Noon).Above.b / At(Noon).Above.r, Is.GreaterThan(3f), "맑으면 파란 하늘빛");
        }
        #endregion

        #region FillOnlyWhenLookingAtLowSun - 앞면을 비추는 노을빛은 해가 낮을 때 해 쪽을 볼 때만
        [Test]
        public void FillOnlyWhenLookingAtLowSun()
        {
            // 해 질 때 서쪽을 본 빛
            Color west = SkyCalculator.Fill(At(Sunset), Vector3.left, 0.15f);
            Assert.That(west.r, Is.GreaterThan(west.b * 2f), "노을색");
            Assert.That(SkyCalculator.Fill(At(Sunset), Vector3.right, 0.15f).maxColorComponent, Is.EqualTo(0f), "해를 등짐");
            Assert.That(SkyCalculator.Fill(At(Sunset), Vector3.forward, 0.15f).maxColorComponent, Is.LessThan(west.r * 0.05f), "옆을 봄");
            Assert.That(SkyCalculator.Fill(At(Sunset), Vector3.left, 1f).maxColorComponent, Is.EqualTo(0f), "눈부심을 안 줄임");
            Assert.That(SkyCalculator.Fill(SkyCalculator.At(Sunset, 0f, 1f), Vector3.left, 0.15f).maxColorComponent, Is.EqualTo(0f), "안개");
            Assert.That(SkyCalculator.Fill(At(Noon), At(Noon).Sun, 0.15f).maxColorComponent, Is.EqualTo(0f), "한낮");
        }
        #endregion

        #region PaleKeepsBrightness - 색을 흰빛 쪽으로 빼도 밝기는 그대로이고, 다 빼면 회색
        [Test]
        public void PaleKeepsBrightness()
        {
            // 노을빛과 다 뺀 빛
            var warm = new Color(0.4f, 0.2f, 0.1f);
            Color pale = SkyCalculator.Pale(warm, 1f);
            Assert.That(pale.r, Is.EqualTo(pale.b).Within(Tolerance), "회색");
            Assert.That(pale.r, Is.EqualTo(0.3f * warm.r + 0.55f * warm.g + 0.15f * warm.b).Within(Tolerance), "같은 밝기");
            Assert.That(SkyCalculator.Pale(warm, 0f).g, Is.EqualTo(warm.g).Within(Tolerance), "안 뺌");
        }
        #endregion

        #region NightPowerScalesOnlyNight - 밤 밝기 배율은 밤에만 곱해짐
        [Test]
        public void NightPowerScalesOnlyNight()
        {
            Assert.That(SkyCalculator.At(Midnight, 0f, 0f, 2f).Above.g, Is.EqualTo(At(Midnight).Above.g * 2f).Within(Tolerance));
            Assert.That(SkyCalculator.At(Midnight, 0f, 0f, 2f).Light.g, Is.EqualTo(At(Midnight).Light.g * 2f).Within(Tolerance));
            Assert.That(SkyCalculator.At(Noon, 0f, 0f, 2f).Above.g, Is.EqualTo(At(Noon).Above.g).Within(Tolerance));
        }
        #endregion

        #region MatchesMock - 기획의 '낮밤 모형'과 같은 빛과 하늘빛 (화면 밝기 곱한 값)
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        /// <param name="lightR">해·달빛 빨강</param>
        /// <param name="lightG">해·달빛 초록</param>
        /// <param name="lightB">해·달빛 파랑</param>
        /// <param name="skyR">하늘빛 빨강</param>
        /// <param name="skyG">하늘빛 초록</param>
        /// <param name="skyB">하늘빛 파랑</param>
        [TestCase(Noon, 2.064f, 1.874f, 1.605f, 0.062f, 0.121f, 0.242f)]
        [TestCase(Sunset, 2.445f, 1.257f, 0.414f, 0.086f, 0.137f, 0.229f)]
        [TestCase(340f, 0f, 0f, 0f, 0.045f, 0.056f, 0.084f)]
        [TestCase(Midnight, 0.188f, 0.171f, 0.146f, 0.019f, 0.032f, 0.071f)]
        public void MatchesMock(float timeOfDay, float lightR, float lightG, float lightB, float skyR, float skyG, float skyB)
        {
            SkySpec look = At(timeOfDay);
            Assert.That(look.Light.r, Is.EqualTo(lightR).Within(0.01f));
            Assert.That(look.Light.g, Is.EqualTo(lightG).Within(0.01f));
            Assert.That(look.Light.b, Is.EqualTo(lightB).Within(0.01f));
            Assert.That(look.Sky.r, Is.EqualTo(skyR).Within(0.002f));
            Assert.That(look.Sky.g, Is.EqualTo(skyG).Within(0.002f));
            Assert.That(look.Sky.b, Is.EqualTo(skyB).Within(0.002f));
        }
        #endregion

        #region HorizonGlowsOrangeAfterSunset - 해가 진 뒤 지평선은 해가 진 쪽이 가장 밝고, 자줏빛이 아니라 주황빛
        [Test]
        public void HorizonGlowsOrangeAfterSunset()
        {
            // 해가 진 쪽(0번)부터 반대쪽까지
            var colors = new Vector4[8];
            SkyCalculator.Horizon(At(340f), colors);
            for (int i = 1; i < colors.Length; i++)
                Assert.That(colors[i].x, Is.LessThanOrEqualTo(colors[i - 1].x), $"{i}번이 바로 앞보다 안 밝음");
            Assert.That(colors[0].x, Is.GreaterThan(colors[^1].x * 5f), "해가 진 쪽이 훨씬 밝음");
            Assert.That(colors[0].x, Is.GreaterThan(colors[0].y), "빨강 > 초록");
            Assert.That(colors[0].y, Is.GreaterThan(colors[0].z), "초록 > 파랑 (자줏빛이면 거꾸로)");
        }
        #endregion

        #region ProbeLightsUpAndDown - 주변광은 위를 보는 면·아래를 보는 면·옆면(그 사이)에 정한 빛을 줌
        [Test]
        public void ProbeLightsUpAndDown()
        {
            // 위에서 오는 빛과 아래에서 오는 빛
            var above = new Color(0.2f, 0.4f, 0.8f);
            var below = new Color(0.1f, 0.1f, 0.2f);
            var colors = new Color[3];
            SkyCalculator.Probe(above, below).Evaluate(new[] { Vector3.up, Vector3.down, Vector3.right }, colors);
            for (int channel = 0; channel < 3; channel++)
            {
                Assert.That(colors[0][channel], Is.EqualTo(above[channel]).Within(Tolerance), "위");
                Assert.That(colors[1][channel], Is.EqualTo(below[channel]).Within(Tolerance), "아래");
                Assert.That(colors[2][channel], Is.EqualTo((above[channel] + below[channel]) * 0.5f).Within(Tolerance), "옆");
            }
        }
        #endregion

        #region ToneNeverClips - 밝기 곡선은 밝을수록 크고 1을 안 넘음
        [Test]
        public void ToneNeverClips()
        {
            // 바로 앞 밝기의 결과
            float before = SkyCalculator.Tone(0f);
            Assert.That(before, Is.EqualTo(0f));
            for (float level = 0.05f; level < 4f; level += 0.05f)
            {
                float now = SkyCalculator.Tone(level);
                Assert.That(now, Is.GreaterThan(before).And.LessThanOrEqualTo(1f), $"밝기 {level:F2}");
                before = now;
            }
        }
        #endregion
    }
}
