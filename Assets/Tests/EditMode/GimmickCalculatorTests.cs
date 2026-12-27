using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>기믹 셈 확인: 등 뒤 부채꼴(120도), 둘레의 각도와 자리, 무리가 나눠 맡는 자리, 사람을 돌아서 가는 길, 수를 견줘 고르는 꾀, 걷는 사람에게 뛰어서 닿는 때</summary>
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

        #region GoesAroundTheParty - 곧게 가면 스치는 데서는 둘레를 따라 돌아가고, 스치지 않으면 곧게 감. 다 돌 때까지 한 번도 반지름 안으로 안 들어감
        [Test]
        public void GoesAroundTheParty()
        {
            // 피할 사람, 그 뒤쪽에서 떠나 앞쪽으로 가려는 곳
            Vector3 person = new(5f, 0f, 5f);
            Vector3 goal = person + Vector3.forward * 34f;
            Vector3 at = person + new Vector3(3f, 0f, -30f);
            Assert.That(GimmickCalculator.Around(person + new Vector3(30f, 0f, 0f), goal, person, 22f), Is.EqualTo(goal));
            Assert.That(GimmickCalculator.Around(goal + Vector3.forward, goal + Vector3.forward * 9f, person, 22f), Is.EqualTo(goal + Vector3.forward * 9f));
            // 걸은 수, 가장 가까웠던 거리
            int steps = 0;
            float nearest = float.MaxValue;
            while (at != goal && steps++ < 400)
            {
                at = Vector3.MoveTowards(at, GimmickCalculator.Around(at, goal, person, 22f), 0.5f);
                nearest = Mathf.Min(nearest, Vector3.Distance(at, person));
            }
            Assert.That(at, Is.EqualTo(goal));
            Assert.That(nearest, Is.GreaterThan(21.5f));
        }
        #endregion

        #region SchemeFollowsTheOdds - 파티보다 적으면 뒤를 밟고, 비슷하면 숨고, 훨씬 많으면 습격함
        /// <param name="pack">무리 수</param>
        /// <param name="people">파티 수</param>
        /// <param name="expected">고를 꾀</param>
        [TestCase(1, 5, WildScheme.Tail)]
        [TestCase(3, 5, WildScheme.Tail)]
        [TestCase(4, 5, WildScheme.Ambush)]
        [TestCase(7, 5, WildScheme.Ambush)]
        [TestCase(8, 5, WildScheme.Raid)]
        [TestCase(1, 1, WildScheme.Ambush)]
        [TestCase(2, 1, WildScheme.Raid)]
        [TestCase(1, 2, WildScheme.Tail)]
        public void SchemeFollowsTheOdds(int pack, int people, WildScheme expected) => Assert.That(GimmickCalculator.PickScheme(pack, people), Is.EqualTo(expected));
        #endregion

        #region MeetsTheWalker - 닿는다고 한 때에 그 사람까지 거리가 뛴 거리 + 닿는 거리와 같음 (서 있음·멀어짐·옆으로 감·다가옴). 높이는 안 봄
        /// <param name="walkX">걷는 속도의 옆 (m/s)</param>
        /// <param name="walkZ">걷는 속도의 앞 (m/s, +면 멀어짐)</param>
        /// <param name="expected">닿는 때 (초. 앞뒤로만 걸을 때, 아니면 0)</param>
        [TestCase(0f, 0f, 3f / 14f)]
        [TestCase(0f, 7f, 3f / 7f)]
        [TestCase(0f, -7f, 3f / 21f)]
        [TestCase(5.6f, 0f, 0f)]
        [TestCase(-4f, 4f, 0f)]
        public void MeetsTheWalker(float walkX, float walkZ, float expected)
        {
            // 4m 앞의 사람(조금 높음)과 걷는 속도, 초속 14m로 뛰어 1m 안이면 닿음
            Vector3 to = new(0f, 2f, 4f);
            Vector3 walk = new(walkX, 0f, walkZ);
            float seconds = GimmickCalculator.MeetSeconds(to, walk, 14f, 1f);
            // 그때 그 사람까지 (평면)
            Vector3 then = Vector3.ProjectOnPlane(to + walk * seconds, Vector3.up);
            Assert.That(seconds, Is.GreaterThan(0f));
            Assert.That(then.magnitude, Is.EqualTo(14f * seconds + 1f).Within(0.001f));
            if (expected > 0f) Assert.That(seconds, Is.EqualTo(expected).Within(0.001f));
        }
        #endregion

        #region MeetsAtOnceOrNever - 이미 닿아 있으면 0초, 뛰는 쪽이 더 빠르지 않으면(얼어서 못 뛰는 것 포함) 못 닿음
        [Test]
        public void MeetsAtOnceOrNever()
        {
            Assert.That(GimmickCalculator.MeetSeconds(Vector3.forward * 0.9f, Vector3.forward * 5f, 14f, 1f), Is.EqualTo(0f));
            Assert.That(GimmickCalculator.MeetSeconds(Vector3.forward * 4f, Vector3.forward * 14f, 14f, 1f), Is.EqualTo(float.PositiveInfinity));
            Assert.That(GimmickCalculator.MeetSeconds(Vector3.forward * 4f, Vector3.zero, 0f, 1f), Is.EqualTo(float.PositiveInfinity));
            Assert.That(GimmickCalculator.MeetSeconds(Vector3.forward * 4f, Vector3.forward * 5f, 3f, 0f), Is.EqualTo(float.PositiveInfinity));
            Assert.That(GimmickCalculator.MeetSeconds(Vector3.forward * 40f, new Vector3(5f, 0f, -1f), 3f, 0f), Is.EqualTo(float.PositiveInfinity));
            Assert.That(GimmickCalculator.MeetSeconds(Vector3.forward * 20f, Vector3.back * 5f, 5f, 0f), Is.EqualTo(2f).Within(0.001f));
            Assert.That(GimmickCalculator.MeetSeconds(Vector3.forward * 17f, Vector3.back * 5f, 3f, 1f), Is.EqualTo(2f).Within(0.001f));
        }
        #endregion
    }
}
