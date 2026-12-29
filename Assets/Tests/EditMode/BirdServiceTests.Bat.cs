using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    // 박쥐: 저녁에 동굴 어귀에서 하나씩 나오고, 밤에는 넓게 날아다니고, 새벽에 동굴로 들어감. 맞은 것만 떨어지고 생태계에 알림
    public sealed partial class BirdServiceTests
    {
        /// <summary>동굴에 사는 박쥐 수</summary>
        int _bats;

        #region TheyPourOutInTheEvening - 낮에는 없고, 저녁이 되면 어귀에서 하나씩 나와 그 앞 하늘에 떼로 돎
        [Test]
        public void TheyPourOutInTheEvening()
        {
            OpenBats(150f, 14);
            Wait(3f);
            Assert.That(Birds("Bat"), Is.Empty);
            _part = DayPart.Evening;
            Wait(1f);
            Assert.That(Birds("Bat"), Has.Count.EqualTo(4));
            Assert.That(Birds("Bat").All(bat => HerdCalculator.FlatDistance(bat.transform.position, At) < 15f), Is.True);
            Wait(20f);
            Assert.That(Birds("Bat"), Has.Count.EqualTo(14));
            Assert.That(Birds("Bat").All(bat => bat.transform.position.y > 16f && HerdCalculator.FlatDistance(bat.transform.position, At + Vector3.forward * 16f) < 18f), Is.True);
        }
        #endregion

        #region TheyFlyWideAtNight - 밤에 오면 벌써 다 나와 넓게 흩어져 날고 있음
        [Test]
        public void TheyFlyWideAtNight()
        {
            _part = DayPart.Night;
            OpenBats(150f, 14);
            Assert.That(Birds("Bat"), Has.Count.EqualTo(14));
            Wait(5f);
            Assert.That(Birds("Bat").Average(bat => HerdCalculator.FlatDistance(bat.transform.position, At + Vector3.forward * 140f)), Is.InRange(80f, 142f));
            Assert.That(Birds("Bat").All(bat => bat.transform.position.y > 15f), Is.True);
        }
        #endregion

        #region OnlyFarBatsAreEnlarged - 밤에 넓게 흩어진 박쥐는 저마다 파티에게서 떨어진 만큼만 부풀어서, 동굴이 멀어도 머리 위를 지나는 것은 제 크기임
        [Test]
        public void OnlyFarBatsAreEnlarged()
        {
            _part = DayPart.Night;
            OpenBats(-240f, 14);
            Wait(5f);
            foreach (BirdController bat in Birds("Bat"))
                Assert.That(bat.transform.localScale.x, Is.EqualTo(BirdCalculator.FarSize(HerdCalculator.FlatDistance(bat.transform.position, _person.transform.position))).Within(0.1f));
            Assert.That(Birds("Bat").Min(bat => bat.transform.localScale.x), Is.EqualTo(1f));
            Assert.That(Birds("Bat").Max(bat => bat.transform.localScale.x), Is.GreaterThan(2f));
        }
        #endregion

        #region TheyGoHomeAtDawn - 새벽이면 다 동굴로 날아가 들어가고, 낮에 오면 없음
        [Test]
        public void TheyGoHomeAtDawn()
        {
            _part = DayPart.Night;
            OpenBats(150f, 14);
            _part = DayPart.Dawn;
            Wait(1f);
            Assert.That(Birds("Bat"), Is.Not.Empty);
            Wait(22f);
            Assert.That(Birds("Bat"), Is.Empty);
            _part = DayPart.Night;
            Move(500f);
            Move(150f);
            Assert.That(Birds("Bat"), Has.Count.EqualTo(14));
            _part = DayPart.Day;
            _birds.Open(_person.transform.position);
            Assert.That(Birds("Bat"), Is.Empty);
        }
        #endregion

        #region TheyFlyOverTheCliff - 동굴 옆에 60m 절벽이 있어도 밤에 그 위로 넘어 다니고, 새벽에 넘어서 돌아옴
        [Test]
        public void TheyFlyOverTheCliff()
        {
            Cliff(new Vector3(130f, 60f, 300f), At + new Vector3(140f, 0f, 140f));
            _part = DayPart.Night;
            OpenBats(150f, 14);
            Assert.That(CountInRock(60f), Is.Zero);
            _part = DayPart.Dawn;
            Assert.That(CountInRock(25f), Is.Zero);
            Assert.That(Birds("Bat"), Is.Empty);
        }
        #endregion

        #region ShotBatIsTold - 맞은 박쥐는 그 동굴의 자리로 한 번 알려지고 떨어지며, 남은 박쥐는 그대로 날고, 없어진 만큼 다시 안 나옴
        [Test]
        public void ShotBatIsTold()
        {
            // 알려진 자리
            var told = new List<string>();
            _part = DayPart.Night;
            OpenBats(150f, 14);
            _birds.BatDowned += id =>
            {
                told.Add(id);
                _bats--;
            };
            foreach (BirdController bat in Birds("Bat").Take(3).ToArray()) bat.Unit.TakeDamage(1f, _person);
            Assert.That(told, Is.EqualTo(new[] { "bat_cave", "bat_cave", "bat_cave" }));
            Wait(5f);
            Assert.That(Birds("Bat"), Has.Count.EqualTo(11));
            Assert.That(Birds("Bat").All(bat => bat.transform.position.y > 15f), Is.True);
            Assert.That(Meats(), Has.Count.EqualTo(3));
        }
        #endregion

        #region OpenBats - 가운데에 박쥐가 사는 동굴을 두고 파티가 들어옴
        /// <param name="distance">어귀에서 떨어진 거리 (m)</param>
        /// <param name="bats">사는 박쥐 수</param>
        void OpenBats(float distance, int bats)
        {
            _bats = bats;
            Open(1000f);
            // 동굴 어귀
            Transform mouth = Make("Mouth").transform;
            mouth.position = At;
            _birds.BatsAt = _ => _bats;
            _birds.SetRoosts(new[] { new RoostSpec("bat_cave", mouth) });
            Move(distance);
        }
        #endregion
    }
}
