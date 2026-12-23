using NUnit.Framework;

namespace Mage.Tests
{
    /// <summary>떨어짐 계산 확인: 5m까지 안 다치고, 15m면 체력을 다 잃고, 그 사이는 높을수록 많이 다침. 땅에 닿은 속도로 높이를 되돌림</summary>
    public sealed class FallCalculatorTests
    {
        /// <summary>비교 허용 오차</summary>
        const float Tolerance = 0.001f;

        #region DamageGrowsWithHeight - 떨어진 높이마다 잃는 체력 비율
        /// <param name="height">떨어진 높이 (m)</param>
        /// <param name="ratio">잃는 체력 비율</param>
        [TestCase(0.6f, 0f)]
        [TestCase(5f, 0f)]
        [TestCase(7f, 0.2f)]
        [TestCase(10f, 0.5f)]
        [TestCase(15f, 1f)]
        [TestCase(25f, 2f)]
        public void DamageGrowsWithHeight(float height, float ratio) =>
            Assert.That(FallCalculator.DamageRatio(height), Is.EqualTo(ratio).Within(Tolerance));
        #endregion

        #region SpeedTellsHeight - 중력 20에서 초속 20m로 닿았으면 10m에서 떨어진 것 (중력 부호는 안 가림)
        /// <param name="gravity">중력 가속도 (m/s²)</param>
        [TestCase(20f)]
        [TestCase(-20f)]
        public void SpeedTellsHeight(float gravity) =>
            Assert.That(FallCalculator.HeightOf(20f, gravity), Is.EqualTo(10f).Within(Tolerance));
        #endregion
    }
}
