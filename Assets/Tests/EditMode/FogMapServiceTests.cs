using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>안개 지도 시험: 걸으면 둘레가 밝혀지고 남는지, 바다는 진행도에 안 세는지, 던전에서는 안 밝히는지</summary>
    public sealed class FogMapServiceTests
    {
        /// <summary>시험 지역: 가로 네 구획, 세로 한 구획</summary>
        static readonly Rect Area = new(0f, 0f, FogMapService.BlockSize * 4f, FogMapService.BlockSize);

        /// <summary>첫 구획의 가운데</summary>
        static readonly Vector3 FirstBlock = new(FogMapService.BlockSize / 2f, 0f, FogMapService.BlockSize / 2f);

        #region StandingInBlockCountsIt - 구획 가운데에 서면 그 구획을 셈
        [Test]
        public void StandingInBlockCountsIt()
        {
            // 안개 지도
            var fog = new FogMapService(Area, new ForestFogEntry(), null);
            fog.Reveal(FirstBlock);
            Assert.That(fog.Progress, Is.EqualTo(0.25f).Within(0.001f));
        }
        #endregion

        #region SeaBlocksAreNotCounted - 바다만 있는 구획은 진행도에서 뺌
        [Test]
        public void SeaBlocksAreNotCounted()
        {
            // 땅이 서쪽 두 구획뿐인 안개 지도
            var fog = new FogMapService(Area, new ForestFogEntry(), at => at.x < FogMapService.BlockSize * 2f);
            fog.Reveal(FirstBlock);
            Assert.That(fog.Progress, Is.EqualTo(0.5f).Within(0.001f));
        }
        #endregion

        #region OpenedHoldsOnlyNewCells - 새로 밝힌 칸만 쌓이고, 다시 들어오면 비지만 진행도는 남음
        [Test]
        public void OpenedHoldsOnlyNewCells()
        {
            // 판 데이터와 안개 지도
            var data = new ForestFogEntry();
            var fog = new FogMapService(Area, data, null);
            fog.Reveal(FirstBlock);
            // 처음 밝힌 칸 수
            int opened = fog.Opened.Count;
            fog.Reveal(FirstBlock);
            Assert.That(opened, Is.GreaterThan(0));
            Assert.That(fog.Opened.Count, Is.EqualTo(opened));
            // 다시 들어온 안개 지도 (밝힌 칸은 판 데이터에 남음)
            var again = new FogMapService(Area, data, null);
            Assert.That(again.Opened.Count, Is.EqualTo(0));
            Assert.That(again.Progress, Is.EqualTo(fog.Progress));
        }
        #endregion

        #region DungeonRevealsNothing - 던전 안에서는 안 밝힘
        [Test]
        public void DungeonRevealsNothing()
        {
            // 안개 지도
            var fog = new FogMapService(Area, new ForestFogEntry(), null);
            fog.Reveal(FirstBlock + Vector3.down * 60f);
            Assert.That(fog.Opened.Count, Is.EqualTo(0));
        }
        #endregion
    }
}
