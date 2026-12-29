using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>새가 나는 길 계산 확인: 시체에 모이는 까마귀 수, 새마다 다른 빠르기와 쪽, 맴도는 자리와 높이</summary>
    public sealed class BirdCalculatorTests
    {
        #region CrowsTellTheAge - 첫날 셋, 이틀째 여섯, 사흘째부터 아홉. 토끼만 한 시체에는 안 모임
        /// <param name="size">시체의 몸 크기 배율</param>
        /// <param name="days">쓰러진 날부터 지난 날</param>
        /// <param name="crows">모이는 수</param>
        [TestCase(0.95f, 0, 3)]
        [TestCase(0.95f, 1, 6)]
        [TestCase(0.95f, 2, 9)]
        [TestCase(0.95f, 7, 9)]
        [TestCase(0.55f, 0, 3)]
        [TestCase(0.4f, 2, 0)]
        [TestCase(0.39f, 0, 0)]
        public void CrowsTellTheAge(float size, int days, int crows) => Assert.That(BirdCalculator.Crows(size, days), Is.EqualTo(crows));
        #endregion

        #region FarFlocksLookBigger - 70m 안에서는 제 크기고, 더 멀면 겉보기 크기가 그대로이게 부풀리다가 네 배에서 멈춤
        /// <param name="distance">파티까지 (m)</param>
        /// <param name="size">크기 (배)</param>
        [TestCase(30f, 1f)]
        [TestCase(70f, 1f)]
        [TestCase(105f, 1.5f)]
        [TestCase(280f, 4f)]
        [TestCase(440f, 4f)]
        public void FarFlocksLookBigger(float distance, float size) => Assert.That(BirdCalculator.FarSize(distance), Is.EqualTo(size).Within(0.001f));
        #endregion

        #region FlocksComeDownAsYouComeNear - 맴도는 떼는 60m 안에서 18m 위에 있고, 멀수록 같은 비율로 높아지다가 90m에서 멈춤
        /// <param name="distance">파티까지 (m)</param>
        /// <param name="height">높이 (m)</param>
        [TestCase(26f, 18f)]
        [TestCase(60f, 18f)]
        [TestCase(100f, 30f)]
        [TestCase(200f, 60f)]
        [TestCase(300f, 90f)]
        [TestCase(400f, 90f)]
        public void FlocksComeDownAsYouComeNear(float distance, float height) => Assert.That(BirdCalculator.CircleHeight(distance), Is.EqualTo(height).Within(0.001f));
        #endregion

        #region FlockFansOut - 놀란 떼는 반대쪽으로 부채꼴로 흩어지고, 새마다 빠르기가 다르고, 다 위로 떠오름
        [Test]
        public void FlockFansOut()
        {
            for (int i = 0; i < 12; i++)
            {
                Vector3 way = BirdCalculator.LeaveWay(Vector3.forward, i);
                Assert.That(Vector3.Angle(Vector3.forward, way), Is.LessThanOrEqualTo(55.01f));
                Assert.That(BirdCalculator.Pace(i), Is.InRange(0.7f, 1.3f));
                Vector3 point = BirdCalculator.LeavePoint(way, BirdCalculator.Pace(i), 3f);
                Assert.That(point.y, Is.GreaterThan(7f));
                Assert.That(point.z, Is.GreaterThan(9f));
                for (int j = 0; j < i; j++) Assert.That(Vector3.Angle(way, BirdCalculator.LeaveWay(Vector3.forward, j)), Is.GreaterThan(1f), $"{j}, {i}");
            }
        }
        #endregion

        #region CirclersKeepTheRing - 맴도는 새는 늘 그 반지름 안에 있고, 서로 겹치지 않고, 그 속도쯤으로 이어서 움직임
        [Test]
        public void CirclersKeepTheRing()
        {
            for (int i = 0; i < 9; i++)
                for (float time = 0f; time < 30f; time += 0.5f)
                {
                    Vector3 at = BirdCalculator.Orbit(i, time, 12f, 9f);
                    Assert.That(new Vector2(at.x, at.z).magnitude, Is.InRange(6.5f, 12.01f));
                    Assert.That(Mathf.Abs(at.y), Is.LessThan(3.6f));
                    Assert.That((BirdCalculator.Orbit(i, time + 0.05f, 12f, 9f) - at).magnitude / 0.05f, Is.InRange(6f, 12.4f));
                }
        }
        #endregion
    }
}
