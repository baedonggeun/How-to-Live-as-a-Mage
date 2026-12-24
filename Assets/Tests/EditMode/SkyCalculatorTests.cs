using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage.Tests
{
    /// <summary>하늘과 빛 계산: 해·달이 뜨고 지는 때와 자리, 바뀌는 순간, 땅을 비추는 조명과 낮 그늘, 밤에 보이는 거리, 날씨, 빛줄기, 해를 볼 때 앞면을 비추는 빛, 분위기 연출이 나오는 때와 날씨, 모형과 같은 값</summary>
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

        #region Level - 색의 밝기
        /// <param name="color">색 (선형)</param>
        static float Level(Color color) => color.r * 0.3f + color.g * 0.55f + color.b * 0.15f;
        #endregion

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

        #region SunIsUpInDaytime - 해가 떠 있는지는 해 높이와 같이 바뀜 (지는 순간과 뜨는 순간 앞뒤)
        [TestCase(0f, true)]
        [TestCase(329f, true)]
        [TestCase(331f, false)]
        [TestCase(450f, false)]
        [TestCase(569f, false)]
        [TestCase(571f, true)]
        public void SunIsUpInDaytime(float time, bool up)
        {
            Assert.That(SkyCalculator.IsSunUp(time), Is.EqualTo(up));
            Assert.That(At(time).SunHeight > 0f, Is.EqualTo(up), "해 높이");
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
                    Assert.That(before.LampLight.maxColorComponent, Is.LessThan(Tolerance), $"{time:F1}초 바로 앞 조명");
                    Assert.That(now.LampLight.maxColorComponent, Is.LessThan(Tolerance), $"{time:F1}초 바로 뒤 조명");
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
                Assert.That(now.LampLight.maxColorComponent, Is.EqualTo(before.LampLight.maxColorComponent).Within(0.06f), $"{time:F1}초 조명");
                Assert.That(now.Shadow, Is.EqualTo(before.Shadow).Within(0.01f), $"{time:F1}초 그림자 진하기");
                Assert.That(now.Above.g, Is.EqualTo(before.Above.g).Within(0.01f), $"{time:F1}초 주변광");
                Assert.That(now.Exposure, Is.EqualTo(before.Exposure).Within(0.15f), $"{time:F1}초 화면 밝기");
                Assert.That(now.Night, Is.EqualTo(before.Night).Within(0.02f), $"{time:F1}초 밤이 된 정도");
                Assert.That(now.Mist, Is.EqualTo(before.Mist).Within(0.01f), $"{time:F1}초 낮은 안개");
                Assert.That(now.Haze, Is.EqualTo(before.Haze).Within(0.01f), $"{time:F1}초 먼 곳 안개");
                Assert.That((now.GradeLow - before.GradeLow).magnitude, Is.LessThan(0.01f), $"{time:F1}초 어두운 데 색 보정");
                Assert.That((now.GradeHigh - before.GradeHigh).magnitude, Is.LessThan(0.01f), $"{time:F1}초 밝은 데 색 보정");
                before = now;
            }
        }
        #endregion

        #region LampNeverSinks - 땅을 비추는 조명은 해·달과 같은 쪽에서 오되 30도 아래로 안 내려가고, 가장 높이 떴을 때는 해·달과 같은 높이
        [Test]
        public void LampNeverSinks()
        {
            for (float time = 0f; time < 600f; time += 1f)
            {
                // 그때의 조명 높이 (도)와, 비추는 해나 달과 벌어진 방위 (도)
                SkySpec look = At(time);
                float height = Mathf.Asin(look.LampFrom.y) * Mathf.Rad2Deg;
                float apart = Vector3.Angle(Vector3.ProjectOnPlane(look.LampFrom, Vector3.up), Vector3.ProjectOnPlane(look.LightFrom, Vector3.up));
                Assert.That(height, Is.InRange(29.99f, 55.01f), $"{time:F0}초 높이");
                Assert.That(apart, Is.LessThan(0.1f), $"{time:F0}초 방위");
            }
            Assert.That(Vector3.Angle(At(Noon).LampFrom, At(Noon).Sun), Is.LessThan(0.1f), "한낮은 해와 같음");
            Assert.That(Vector3.Angle(At(Midnight).LampFrom, -At(Midnight).Sun), Is.LessThan(0.1f), "한밤은 달과 같음");
            Assert.That(Mathf.Asin(At(330f).LampFrom.y) * Mathf.Rad2Deg, Is.EqualTo(30f).Within(0.1f), "해가 지평선에 있을 때");
        }
        #endregion

        #region DayShadeIsBright - 맑은 낮 그늘은 정한 밝기이고, 그림자는 햇빛의 85%만 가림
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        /// <param name="level">위를 보는 면에 닿는 그늘 빛의 밝기</param>
        [TestCase(16f, 0.5f)]
        [TestCase(Noon, 0.5f)]
        [TestCase(306f, 0.437f)]
        [TestCase(315f, 0.361f)]
        public void DayShadeIsBright(float timeOfDay, float level)
        {
            SkySpec look = At(timeOfDay);
            Assert.That(Level(look.Above), Is.EqualTo(level).Within(0.005f), "위를 보는 면");
            Assert.That(Level(look.Below), Is.EqualTo(level * 0.715f).Within(0.005f), "아래를 보는 면");
            Assert.That(look.Shadow, Is.LessThan(0.87f), "그림자");
        }
        #endregion

        #region NightKeepsItsLight - 밤은 높은 데서 비춰도 땅이 받는 달빛이 달이 바로 비출 때와 같고, 그림자가 빛을 다 가리고, 그늘은 날씨마다 전과 같은 밝기
        [Test]
        public void NightKeepsItsLight()
        {
            foreach (float time in new[] { 370f, 400f, Midnight, 520f })
            {
                SkySpec night = At(time);
                Assert.That(night.LampLight.g * night.LampFrom.y, Is.EqualTo(night.Light.g * night.LightFrom.y).Within(Tolerance), $"{time:F0}초 달빛");
                Assert.That(night.Shadow, Is.EqualTo(1f), $"{time:F0}초 그림자");
            }
            Assert.That(Level(At(Midnight).Above), Is.EqualTo(0.1137f).Within(0.0005f), "맑은 한밤 그늘");
            Assert.That(Level(SkyCalculator.At(Midnight, 1f, 0f).Above), Is.EqualTo(0.1165f).Within(0.0005f), "비 오는 한밤 그늘");
            Assert.That(Level(SkyCalculator.At(Midnight, 0f, 1f).Above), Is.EqualTo(0.0997f).Within(0.0005f), "안개 낀 한밤 그늘");
        }
        #endregion

        #region DullDayIsAsBrightAsShade - 비·안개 날 낮의 땅은 맑은 날 그늘만큼 밝음. 안개 날은 그늘 빛이 같고, 비 오는 날은 땅에 닿는 빛을 다 더하면 맑은 날 그늘(그늘 빛 + 그림자를 새어 든 햇빛)과 같음
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        [TestCase(16f)]
        [TestCase(Noon)]
        [TestCase(306f)]
        public void DullDayIsAsBrightAsShade(float timeOfDay)
        {
            SkySpec clear = At(timeOfDay);
            SkySpec rainy = SkyCalculator.At(timeOfDay, 1f, 0f);
            // 맑은 날 그늘과 비 오는 날의 땅이 받는 빛
            float shade = Level(clear.Above) + Level(clear.LampLight) * clear.LampFrom.y * (1f - clear.Shadow);
            float wet = Level(rainy.Above) + Level(rainy.LampLight) * rainy.LampFrom.y * rainy.Direct;
            Assert.That(wet, Is.EqualTo(shade).Within(0.005f), "비");
            Assert.That(Level(SkyCalculator.At(timeOfDay, 0f, 1f).Above), Is.EqualTo(Level(clear.Above)).Within(0.005f), "안개");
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
            Assert.That(At(Noon).Above.b / At(Noon).Above.r, Is.GreaterThan(1.5f).And.LessThan(2.5f), "맑으면 파란 기가 절반쯤 남은 빛");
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

        #region MistLiesLowWhenSunIsLow - 낮은 안개는 해 뜰 때 가장 짙고 해 질 때 4분의 3, 밤에 3분의 1. 해가 30도 넘게 오르거나 비·안개 날에는 없음
        [Test]
        public void MistLiesLowWhenSunIsLow()
        {
            // 해 뜰 때의 짙기
            float most = At(Sunrise).Mist;
            Assert.That(most, Is.EqualTo(0.9f).Within(Tolerance), "해 뜰 때");
            Assert.That(At(Sunset).Mist, Is.EqualTo(most * 0.75f).Within(Tolerance), "해 질 때");
            Assert.That(At(Midnight).Mist, Is.EqualTo(most / 3f).Within(Tolerance), "밤");
            Assert.That(At(50f).Mist, Is.LessThan(0.001f), "낮이 시작하고 50초 뒤");
            Assert.That(At(Noon).Mist, Is.EqualTo(0f), "한낮");
            Assert.That(SkyCalculator.At(Sunrise, 1f, 0f).Mist, Is.EqualTo(0f), "비");
            Assert.That(SkyCalculator.At(Sunrise, 0f, 1f).Mist, Is.EqualTo(0f), "안개");
        }
        #endregion

        #region MoodFollowsTimeAndWeather - 구름 그림자와 꽃가루는 맑은 낮에만, 반딧불이는 비 안 오는 밤에만, 먼 곳 안개는 밤에 거의 없고, 비·안개 날 화면 가장자리는 절반만 어두움
        [Test]
        public void MoodFollowsTimeAndWeather()
        {
            // 한낮과 한밤, 비와 안개 낀 한낮과 한밤
            SkySpec noon = At(Noon), midnight = At(Midnight);
            SkySpec rainyNoon = SkyCalculator.At(Noon, 1f, 0f), foggyNoon = SkyCalculator.At(Noon, 0f, 1f);
            SkySpec rainyNight = SkyCalculator.At(Midnight, 1f, 0f), foggyNight = SkyCalculator.At(Midnight, 0f, 1f);
            Assert.That(new[] { noon.Cloudy, midnight.Cloudy, rainyNoon.Cloudy, foggyNoon.Cloudy }, Is.EqualTo(new[] { 1f, 0f, 0f, 0f }), "구름 그림자");
            Assert.That(new[] { noon.Pollen, midnight.Pollen, rainyNoon.Pollen, foggyNoon.Pollen }, Is.EqualTo(new[] { 1f, 0f, 0f, 0f }), "꽃가루");
            Assert.That(new[] { noon.Fireflies, midnight.Fireflies, rainyNight.Fireflies, foggyNight.Fireflies }, Is.EqualTo(new[] { 0f, 1f, 0f, 1f }), "반딧불이");
            Assert.That(noon.Haze, Is.EqualTo(0.82f).Within(Tolerance), "한낮의 먼 곳 안개");
            Assert.That(midnight.Haze, Is.LessThan(noon.Haze * 0.2f), "밤의 먼 곳 안개");
            Assert.That(rainyNoon.Haze, Is.EqualTo(0f), "비 오는 날의 먼 곳 안개");
            Assert.That(noon.Edge, Is.EqualTo(1f), "맑은 날의 화면 가장자리");
            Assert.That(rainyNoon.Edge, Is.EqualTo(0.5f), "비 오는 날의 화면 가장자리");
            Assert.That(foggyNoon.Edge, Is.EqualTo(0.5f), "안개 낀 날의 화면 가장자리");
        }
        #endregion

        #region GradeIsHalfOnDullDays - 색 보정은 정한 때에 정한 값이고, 비·안개 날에는 절반
        [Test]
        public void GradeIsHalfOnDullDays()
        {
            // 해 질 때 (표에 적힌 때)
            SkySpec clear = At(308f), rainy = SkyCalculator.At(308f, 1f, 0f);
            Assert.That((clear.GradeLow - new Vector4(0.95f, 0.92f, 1.14f, 1.1f)).magnitude, Is.LessThan(Tolerance), "어두운 데는 보랏빛");
            Assert.That((clear.GradeHigh - new Vector4(1.1f, 0.99f, 0.86f, 0.17f)).magnitude, Is.LessThan(Tolerance), "밝은 데는 금빛");
            Assert.That((rainy.GradeLow - (clear.GradeLow + SkyCalculator.PlainLow) * 0.5f).magnitude, Is.LessThan(Tolerance), "비 오는 날 어두운 데");
            Assert.That((rainy.GradeHigh - (clear.GradeHigh + SkyCalculator.PlainHigh) * 0.5f).magnitude, Is.LessThan(Tolerance), "비 오는 날 밝은 데");
        }
        #endregion

        #region BounceWarmsTheShadySide - 보조광은 낮에 해 반대쪽을 보는 면을 더 밝고 따뜻하게 하고, 세기가 0이거나 밤이면 주변광 그대로
        [Test]
        public void BounceWarmsTheShadySide()
        {
            // 한낮에 해 반대쪽과 해 쪽을 보는 면
            SkySpec noon = At(Noon);
            Vector3 toward = Vector3.ProjectOnPlane(noon.Sun, Vector3.up).normalized;
            Vector3[] sides = { -toward, toward };
            SphericalHarmonicsL2 plain = SkyCalculator.Probe(noon.Above, noon.Below);
            // 보조광이 없을 때와 있을 때, 0일 때의 두 면의 빛
            Color[] before = new Color[2], after = new Color[2], off = new Color[2];
            plain.Evaluate(sides, before);
            SkyCalculator.Bounced(plain, noon, 1f).Evaluate(sides, after);
            SkyCalculator.Bounced(plain, noon, 0f).Evaluate(sides, off);
            Assert.That(Level(after[0]), Is.GreaterThan(Level(before[0]) * 1.3f), "그늘진 면이 밝아짐");
            Assert.That(Level(after[0]), Is.GreaterThan(Level(after[1]) * 1.3f), "해 쪽 면보다 더 밝아짐");
            Assert.That(after[0].r / after[0].b, Is.GreaterThan(before[0].r / before[0].b * 1.3f), "따뜻한 색");
            Assert.That(Level(off[0]), Is.EqualTo(Level(before[0])).Within(Tolerance), "세기 0");
            // 한밤
            SkySpec midnight = At(Midnight);
            SkyCalculator.Probe(midnight.Above, midnight.Below).Evaluate(sides, before);
            SkyCalculator.Bounced(SkyCalculator.Probe(midnight.Above, midnight.Below), midnight, 1f).Evaluate(sides, after);
            Assert.That(Level(after[0]), Is.EqualTo(Level(before[0])).Within(Tolerance), "밤");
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
