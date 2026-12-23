using NUnit.Framework;

namespace Mage.Tests
{
    /// <summary>차원문 번짐 계산 확인: 첫날 100m, 하루에 10m씩, 850m에서 멈춤</summary>
    public sealed class PortalSpreadCalculatorTests
    {
        /// <summary>비교 허용 오차</summary>
        const float Tolerance = 0.001f;

        #region SpreadGrowsByDay - 날마다의 반지름
        /// <param name="day">며칠째인지</param>
        /// <param name="radius">반지름 (m)</param>
        [TestCase(1, 100f)]
        [TestCase(2, 110f)]
        [TestCase(8, 170f)]
        [TestCase(76, 850f)]
        [TestCase(300, 850f)]
        public void SpreadGrowsByDay(int day, float radius) =>
            Assert.That(PortalSpreadCalculator.Radius(day), Is.EqualTo(radius).Within(Tolerance));
        #endregion
    }
}
