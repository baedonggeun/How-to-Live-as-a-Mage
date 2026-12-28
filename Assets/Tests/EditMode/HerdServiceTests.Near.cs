using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    // 밖에 알려 주는 것과 받는 것: 찾아오는 무리가 가까이 왔다는 알림 (새 떼 예고), 안 보는 데서 잡힌 것의 시체 (까마귀가 모임)
    public sealed partial class HerdServiceTests
    {
        #region NearingIsToldOncePerVisit - 찾아오는 무리가 70m 안으로 오면 있는 곳을 한 번만 알림. 물러났다 다시 와도 안 알림
        [Test]
        public void NearingIsToldOncePerVisit() => OnPlain(() =>
        {
            // 알려진 곳
            var told = new List<Vector3>();
            Surround(50);
            _herds.Neared += told.Add;
            string first = NextVisitor(90f);
            for (int i = 0; i < 400 && Of(first).Count == 0; i++) Rest(Beat);
            Bring(first, Vector3.forward * 80f);
            Rest(1f);
            Assert.That(told, Is.Empty);
            Bring(first, Vector3.forward * 60f);
            Rest(1f);
            Assert.That(told, Has.Count.EqualTo(1));
            Assert.That(Vector3.Distance(told[0], Vector3.forward * 60f), Is.LessThan(3f));
            Bring(first, Vector3.forward * 90f);
            Rest(1f);
            Bring(first, Vector3.forward * 50f);
            Rest(1f);
            Assert.That(told, Has.Count.EqualTo(1));
        });
        #endregion

        #region QuietNeighboursAreNotTold - 찾아오는 것이 아니면 가까이 있어도 안 알림
        [Test]
        public void QuietNeighboursAreNotTold() => OnPlain(() =>
        {
            int told = 0;
            Station(DayPart.Day, 1, ("near", HerdKind.Wolf, 4, Vector3.forward * 60f));
            _herds.Neared += _ => told++;
            Rest(5f);
            Assert.That(Of("near"), Is.Not.Empty);
            Assert.That(told, Is.Zero);
        });
        #endregion

        #region UnseenKillsLieOnTheIsland - 안 보는 데서 잡힌 것은 그 종의 시체로 살던 자리에서 그만큼 떨어진 데 누움. 같은 날 것을 또 받아도 안 늘고, 섬에 안 나타나는 종(박쥐)은 안 누움
        [Test]
        public void UnseenKillsLieOnTheIsland() => OnPlain(() =>
        {
            _day = 5;
            _herds.Open(Vector3.zero);
            // 잡힌 것
            var kills = new List<(string, Vector3, int)> { ("wolf", new Vector3(30f, 0f, -40f), 4), ("bat_cave", Vector3.zero, 4), ("rabbit", new Vector3(10f, 0f, 20f), 5) };
            _herds.LayCorpses(kills);
            _herds.LayCorpses(kills);
            Assert.That(_herds.Corpses.Select(corpse => (corpse.Role.Monster.name, corpse.Day)), Is.EqualTo(new[] { ("Wolf", 4), ("Rabbit", 5) }));
            Assert.That(HerdCalculator.FlatDistance(_herds.Corpses[0].At, new Vector3(30f, 0f, 960f)), Is.LessThan(2f));
            Assert.That(HerdCalculator.FlatDistance(_herds.Corpses[1].At, new Vector3(-990f, 0f, 20f)), Is.LessThan(2f));
            kills.Add(("rabbit", Vector3.zero, 6));
            _herds.LayCorpses(kills);
            Assert.That(_herds.Corpses, Has.Count.EqualTo(3));
        });
        #endregion

        #region NothingFallsBeforeTheirEyes - 파티 눈앞이면 시체가 갑자기 안 생기고, 나중에도 안 생김
        [Test]
        public void NothingFallsBeforeTheirEyes() => OnPlain(() =>
        {
            _herds.Open(Vector3.forward * 900f);
            (string, Vector3, int)[] kills = { ("wolf", Vector3.zero, 1) };
            _herds.LayCorpses(kills);
            _herds.Open(Vector3.zero);
            _herds.LayCorpses(kills);
            Assert.That(_herds.Corpses, Is.Empty);
        });
        #endregion
    }
}
