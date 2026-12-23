using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>땅 지도 시험: 칸 하나가 땅·지역·바닥을 답하는지, 바다와 지도 밖</summary>
    public sealed class LandMapServiceTests
    {
        /// <summary>시험용 땅 지도 데이터</summary>
        LandMapSO _map;

        #region SetUp - 가로 3칸 세로 2칸 지도 (한 칸 4m, 남서쪽 끝 -4, 8). 남쪽 줄: 땅 0 단단함, 땅 1 진흙, 바다. 북쪽 줄: 땅 2 용암, 땅 1 단단함, 땅 0 얕은 물
        [SetUp]
        public void SetUp()
        {
            // 칸마다 한 글자 (땅 번호 + 바닥 × 16)
            var cells = new string(new[]
            {
                (char)0, (char)(1 + (int)GroundKind.Mud * 16), (char)(LandMapService.Sea + (int)GroundKind.DeepWater * 16),
                (char)(2 + (int)GroundKind.Lava * 16), (char)1, (char)((int)GroundKind.ShallowWater * 16),
            });
            _map = ScriptableObject.CreateInstance<LandMapSO>();
            _map.Fill(new TextAsset(cells), 4f, new Rect(-4f, 8f, 12f, 8f), new[] { 1, 2, 3 }, 2, new[] { "가", "나", "다" });
        }
        #endregion

        #region TearDown - 데이터를 지움
        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_map);
        #endregion

        #region CellAnswersLandRegionGround - 자리의 땅·지역·바닥·산인지를 답함
        [Test]
        public void CellAnswersLandRegionGround()
        {
            // 시험할 지도
            var land = new LandMapService(_map);
            Assert.That(land.LandAt(new Vector3(-2f, 50f, 10f)), Is.EqualTo(0));
            Assert.That(land.RegionAt(new Vector3(2f, 0f, 10f)), Is.EqualTo(2));
            Assert.That(land.GroundAt(new Vector3(2f, 0f, 10f)), Is.EqualTo(GroundKind.Mud));
            Assert.That(land.GroundAt(new Vector3(-2f, 0f, 14f)), Is.EqualTo(GroundKind.Lava));
            Assert.That(land.GroundAt(new Vector3(6f, 0f, 14f)), Is.EqualTo(GroundKind.ShallowWater));
            Assert.That(land.IsMountain(new Vector3(-2f, 0f, 14f)), Is.True);
            Assert.That(land.IsMountain(new Vector3(2f, 0f, 14f)), Is.False);
        }
        #endregion

        #region SeaAndOutsideAreDeepWater - 바다와 지도 밖은 땅이 아니고 깊은 물
        [Test]
        public void SeaAndOutsideAreDeepWater()
        {
            // 시험할 지도
            var land = new LandMapService(_map);
            foreach (Vector3 at in new[] { new Vector3(6f, 0f, 10f), new Vector3(-5f, 0f, 10f), new Vector3(2f, 0f, 17f) })
            {
                Assert.That(land.IsLand(at), Is.False);
                Assert.That(land.RegionAt(at), Is.EqualTo(0));
                Assert.That(land.GroundAt(at), Is.EqualTo(GroundKind.DeepWater));
            }
        }
        #endregion
    }
}
