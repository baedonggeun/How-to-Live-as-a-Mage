using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    // 새 떼 예고: 몬스터가 다가온 쪽에서 앉아 있던 떼가, 없으면 작은 새 떼가 날아오름. 밤과 새가 없는 땅에서는 안 날아오름
    public sealed partial class BirdServiceTests
    {
        #region SittingFlockTells - 다가온 곳 가까이 앉아 있던 떼가 날아오르고, 작은 새는 안 나옴
        [Test]
        public void SittingFlockTells()
        {
            Open(70f, Spot("Quail", 10), Spot("Crane", 3, 200f));
            _birds.Warn(At + Vector3.right * 25f);
            Wait(2f);
            Assert.That(Birds("Quail").Count(IsSeated), Is.Zero);
            Assert.That(Birds("SmallBird"), Is.Empty);
        }
        #endregion

        #region SmallBirdsTell - 가까이 앉아 있는 떼가 없으면 작은 새 떼가 거기서 날아올라 파티 쪽으로 가고, 맞히면 떨어짐
        [Test]
        public void SmallBirdsTell()
        {
            Open(70f, Spot("Crane", 3, 200f));
            _birds.Warn(At);
            Wait(1.5f);
            Assert.That(Birds("SmallBird"), Has.Count.EqualTo(12));
            Assert.That(Birds("SmallBird").All(bird => bird.transform.position.z < At.z && bird.transform.position.y > 4f), Is.True);
            Birds("SmallBird")[0].Unit.TakeDamage(1f, _person);
            Wait(GoneSeconds);
            Assert.That(Birds("SmallBird"), Is.Empty);
            Assert.That(Meats(), Has.Count.EqualTo(1));
            Assert.That(_data.Caught, Is.Empty);
        }
        #endregion

        #region NoBirdsNoWarning - 밤이거나, 새가 앉는 자리가 하나도 없는 땅이면 아무것도 안 날아오름
        /// <param name="part">때</param>
        /// <param name="land">다가온 곳의 땅 번호 (앉는 자리는 1번 땅)</param>
        /// <param name="count">날아오르는 수</param>
        [TestCase(DayPart.Day, 1, 12)]
        [TestCase(DayPart.Dawn, 1, 12)]
        [TestCase(DayPart.Night, 1, 0)]
        [TestCase(DayPart.Day, 7, 0)]
        public void NoBirdsNoWarning(DayPart part, int land, int count)
        {
            _part = part;
            Open(70f, Spot("Crane", 3, 200f));
            _birds.LandAt = at => at.x > 100f ? 1 : land;
            _birds.Warn(At);
            Assert.That(Birds("SmallBird"), Has.Count.EqualTo(count));
        }
        #endregion
    }
}
