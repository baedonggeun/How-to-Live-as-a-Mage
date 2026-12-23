using NUnit.Framework;

namespace Mage.Tests
{
    /// <summary>하루의 때 확인: 낮 5분 → 저녁 1분 → 밤 3분 → 새벽 1분이 하루 10분, 하루의 시작과 자고 난 아침은 낮, 때 안에서 얼마쯤인지</summary>
    public sealed class DayPartCalculatorTests
    {
        /// <summary>시간 비교 허용 오차 (초)</summary>
        const float Tolerance = 0.001f;

        #region PartChangesAtBorders - 경계에서 때가 바뀜 (경계 그 순간은 다음 때)
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        /// <param name="expected">때</param>
        [TestCase(0f, DayPart.Day)]
        [TestCase(299.9f, DayPart.Day)]
        [TestCase(300f, DayPart.Evening)]
        [TestCase(359.9f, DayPart.Evening)]
        [TestCase(360f, DayPart.Night)]
        [TestCase(539.9f, DayPart.Night)]
        [TestCase(540f, DayPart.Dawn)]
        [TestCase(599.9f, DayPart.Dawn)]
        public void PartChangesAtBorders(float timeOfDay, DayPart expected) =>
            Assert.That(DayPartCalculator.PartAt(timeOfDay), Is.EqualTo(expected));
        #endregion

        #region PartsFillTheDay - 네 때의 길이를 더하면 하루, 때마다 앞 때가 끝나는 시각에 시작
        [Test]
        public void PartsFillTheDay()
        {
            // 앞 때까지 더한 길이 (초)
            float sum = 0f;
            foreach (DayPart part in new[] { DayPart.Day, DayPart.Evening, DayPart.Night, DayPart.Dawn })
            {
                Assert.That(DayPartCalculator.StartOf(part), Is.EqualTo(sum).Within(Tolerance));
                sum += DayPartCalculator.LengthOf(part);
            }
            Assert.That(sum, Is.EqualTo(ClockEntry.DaySeconds).Within(Tolerance));
        }
        #endregion

        #region DaysRepeat - 다음 날도 같은 차례 (이틀째 0초 = 낮, 이틀째 400초 = 밤)
        [Test]
        public void DaysRepeat()
        {
            Assert.That(DayPartCalculator.TimeOfDay(ClockEntry.DaySeconds), Is.EqualTo(0f).Within(Tolerance));
            Assert.That(DayPartCalculator.PartAt(DayPartCalculator.TimeOfDay(ClockEntry.DaySeconds + 400f)), Is.EqualTo(DayPart.Night));
        }
        #endregion

        #region SleepWakesInTheMorning - 밤에 자면 다음 날 낮의 시작
        [Test]
        public void SleepWakesInTheMorning()
        {
            // 첫날 밤의 시계
            var data = new ClockEntry { PlaySeconds = 400f };
            new ClockService(data).Sleep();
            Assert.That(data.Day, Is.EqualTo(2));
            Assert.That(DayPartCalculator.TimeOfDay(data.PlaySeconds), Is.EqualTo(0f).Within(Tolerance));
        }
        #endregion

        #region ProgressRunsInsideThePart - 때 안에서 0부터 1까지 흐름
        [Test]
        public void ProgressRunsInsideThePart()
        {
            Assert.That(DayPartCalculator.ProgressAt(300f), Is.EqualTo(0f).Within(Tolerance));
            Assert.That(DayPartCalculator.ProgressAt(330f), Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(DayPartCalculator.ProgressAt(450f), Is.EqualTo(0.5f).Within(Tolerance));
        }
        #endregion
    }
}
