using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>기믹 셈 확인: 등 뒤 부채꼴(120도), 둘레의 각도와 자리, 무리가 나눠 맡는 자리</summary>
    public sealed class GimmickCalculatorTests
    {
        #region BackIsWithin120 - +z를 보는 사람의 등 뒤 120도: 가운데에서 60도까지는 등 뒤, 옆과 앞은 아님. 높이는 안 봄
        /// <param name="fromBack">등 뒤 가운데에서 벗어난 각도 (도)</param>
        /// <param name="expected">등 뒤인지</param>
        [TestCase(0f, true)]
        [TestCase(59f, true)]
        [TestCase(-59f, true)]
        [TestCase(61f, false)]
        [TestCase(90f, false)]
        [TestCase(180f, false)]
        public void BackIsWithin120(float fromBack, bool expected)
        {
            // 사람과, 등 뒤에서 그만큼 벗어난 5m 자리 (조금 높음)
            Vector3 person = new(3f, 1f, -2f);
            Vector3 point = GimmickCalculator.OnRing(person, 180f + fromBack, 5f) + Vector3.up * 2f;
            Assert.That(GimmickCalculator.IsWithin(person, Vector3.back, point, 120f), Is.EqualTo(expected));
        }
        #endregion

        #region SamePlaceIsNotWithin - 겹쳐 선 자리나 방향이 없으면 부채꼴 안이 아님
        [Test]
        public void SamePlaceIsNotWithin()
        {
            Assert.That(GimmickCalculator.IsWithin(Vector3.one, Vector3.forward, Vector3.one, 120f), Is.False);
            Assert.That(GimmickCalculator.IsWithin(Vector3.zero, Vector3.up, Vector3.forward, 120f), Is.False);
        }
        #endregion

        #region RingRoundTrip - 둘레 자리의 각도를 다시 재면 같은 각도, 거리는 반지름
        /// <param name="angle">각도 (도)</param>
        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(-135f)]
        public void RingRoundTrip(float angle)
        {
            // 가운데에서 둘레 자리까지
            Vector3 to = GimmickCalculator.OnRing(new Vector3(4f, 0f, 7f), angle, 8f) - new Vector3(4f, 0f, 7f);
            Assert.That(to.magnitude, Is.EqualTo(8f).Within(0.001f));
            Assert.That(Mathf.DeltaAngle(GimmickCalculator.AngleOf(to), angle), Is.EqualTo(0f).Within(0.01f));
        }
        #endregion

        #region RingSlotsAreEven - 넷이면 90도씩 나누고, 하나도 없으면(0) 시작 각도
        [Test]
        public void RingSlotsAreEven()
        {
            Assert.That(GimmickCalculator.RingSlot(10f, 0, 4), Is.EqualTo(10f).Within(0.001f));
            Assert.That(GimmickCalculator.RingSlot(10f, 3, 4), Is.EqualTo(280f).Within(0.001f));
            Assert.That(GimmickCalculator.RingSlot(10f, 0, 0), Is.EqualTo(10f).Within(0.001f));
        }
        #endregion
    }
}
