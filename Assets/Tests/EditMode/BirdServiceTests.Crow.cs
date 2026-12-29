using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    // 까마귀: 밑에 있는 것이 정한 수만큼 맴돌고, 다가가면 흩어졌다가 멀어지면 다시 모이고, 밑에 아무것도 없으면 떠남
    public sealed partial class BirdServiceTests
    {
        /// <summary>까마귀가 모일 곳</summary>
        readonly List<CarrionSpec> _carrion = new();

        #region CrowsCircleAboveIt - 멀리서부터 정한 수가 그 위 하늘을 맴돌고, 하루가 지나 늘면 더 모임. 멀면 부풀어 있되 나타나는 거리에서는 작음. 토끼만 한 시체(0마리)에는 없음
        [Test]
        public void CrowsCircleAboveIt()
        {
            OpenCrows(435f, new CarrionSpec(At, 3), new CarrionSpec(At + Vector3.right * 200f, 0));
            Wait(5f);
            Assert.That(Birds("Crow"), Has.Count.EqualTo(3));
            Assert.That(Birds("Crow").All(IsCircling), Is.True);
            Assert.That(Birds("Crow").All(one => one.transform.localScale.x < 3f), Is.True);
            _carrion[0] = new CarrionSpec(At, 6);
            Walk(300f);
            Wait(20f);
            Assert.That(Birds("Crow"), Has.Count.EqualTo(6));
            Assert.That(Birds("Crow").All(IsCircling), Is.True);
            Assert.That(Birds("Crow").All(one => one.transform.localScale.x > 3f), Is.True);
            Walk(50f);
            Assert.That(Birds("Crow").All(one => one.transform.localScale == Vector3.one), Is.True);
        }
        #endregion

        #region CrowsScatterAndGather - 25m 안으로 가면 흩어지고, 그 곁에서는 안 돌아오고, 80m 넘게 멀어지면 먼 데서 날아와 다시 맴돎
        [Test]
        public void CrowsScatterAndGather()
        {
            OpenCrows(100f, new CarrionSpec(At, 9));
            Walk(26f);
            Wait(1f);
            Assert.That(Birds("Crow").Count(IsCircling), Is.EqualTo(9));
            Walk(24f);
            Wait(GoneSeconds);
            Assert.That(Birds("Crow"), Is.Empty);
            Walk(75f);
            Wait(5f);
            Assert.That(Birds("Crow"), Is.Empty);
            Walk(85f);
            Assert.That(Birds("Crow"), Has.Count.EqualTo(9));
            Assert.That(Birds("Crow").All(one => HerdCalculator.FlatDistance(one.transform.position, At) > 100f), Is.True);
            Wait(20f);
            Assert.That(Birds("Crow").Count(IsCircling), Is.EqualTo(9));
        }
        #endregion

        #region NothingBelowNoCrows - 밑에 있던 것이 없어지면 떠나고, 밤에는 없다가 새벽에 돌아옴
        [Test]
        public void NothingBelowNoCrows()
        {
            OpenCrows(200f, new CarrionSpec(At, 6));
            _part = DayPart.Night;
            Wait(GoneSeconds);
            Assert.That(Birds("Crow"), Is.Empty);
            _part = DayPart.Dawn;
            Wait(1f);
            Assert.That(Birds("Crow"), Has.Count.EqualTo(6));
            _carrion.Clear();
            Wait(GoneSeconds);
            Assert.That(Birds("Crow"), Is.Empty);
        }
        #endregion

        #region OneFlockPerPlace - 40m 안에 있는 것끼리는 가장 많이 모일 것 위에 한 떼만 있고, 그것이 없어지면 남은 것의 수로 줄어듦. 멀면 따로 모임
        [Test]
        public void OneFlockPerPlace()
        {
            OpenCrows(200f, new CarrionSpec(At + Vector3.right * 30f, 3), new CarrionSpec(At, 9), new CarrionSpec(At + Vector3.left * 100f, 6));
            Wait(10f);
            Assert.That(Birds("Crow").Count(IsCircling), Is.EqualTo(9));
            Assert.That(Birds("Crow"), Has.Count.EqualTo(15));
            _carrion.RemoveAt(1);
            Wait(GoneSeconds + 5f);
            Assert.That(Birds("Crow"), Has.Count.EqualTo(9));
            Assert.That(Birds("Crow").Count(one => HerdCalculator.FlatDistance(one.transform.position, At + Vector3.right * 30f) < 18f), Is.EqualTo(3));
        }
        #endregion

        #region ShotCrowIsNotReplaced - 하나를 맞히면 다 흩어지고, 다시 모일 때 그만큼 적음. 떨어진 까마귀도 고기가 됨
        [Test]
        public void ShotCrowIsNotReplaced()
        {
            OpenCrows(100f, new CarrionSpec(At, 6));
            Birds("Crow")[0].Unit.TakeDamage(1f, _person);
            Wait(5f);
            Assert.That(Birds("Crow").Count(IsCircling), Is.Zero);
            Assert.That(Meats(), Has.Count.EqualTo(1));
            Walk(70f);
            Walk(90f);
            Wait(20f);
            Assert.That(Birds("Crow").Count(IsCircling), Is.EqualTo(5));
        }
        #endregion

        #region CrowsComeOverTheCliff - 멀리서 날아올 때 사이에 있는 70m 절벽을 넘어서 옴
        [Test]
        public void CrowsComeOverTheCliff()
        {
            foreach (float turn in new[] { 0f, 90f, 180f, 270f })
            {
                // 그쪽을 막는 절벽
                Quaternion side = Quaternion.Euler(0f, turn, 0f);
                Cliff(new Vector3(160f, 70f, 30f), At + side * Vector3.forward * 90f).rotation = side;
            }
            Physics.SyncTransforms();
            OpenCrows(20f, new CarrionSpec(At, 9));
            Walk(170f);
            Assert.That(Birds("Crow"), Has.Count.EqualTo(9));
            Assert.That(CountInRock(20f), Is.Zero);
            Assert.That(Birds("Crow").Count(IsCircling), Is.EqualTo(9));
        }
        #endregion

        #region OpenCrows - 까마귀가 모일 곳을 두고 파티가 들어옴
        /// <param name="distance">가운데에서 떨어진 거리 (m)</param>
        /// <param name="carrion">모일 곳</param>
        void OpenCrows(float distance, params CarrionSpec[] carrion)
        {
            _carrion.Clear();
            _carrion.AddRange(carrion);
            Open(1000f);
            _birds.FindCarrion = into => into.AddRange(_carrion);
            Move(distance);
        }
        #endregion

        #region IsCircling - 앉는 자리 위 하늘을 맴도는지 (파티까지의 거리에 맞는 높이에서)
        /// <param name="bird">볼 새</param>
        bool IsCircling(BirdController bird)
        {
            // 맴돌 높이 (m)
            float height = BirdCalculator.CircleHeight(HerdCalculator.FlatDistance(_person.transform.position, At));
            return Mathf.Abs(bird.transform.position.y - height) < 6f && HerdCalculator.FlatDistance(bird.transform.position, At) < 18f;
        }
        #endregion
    }
}
