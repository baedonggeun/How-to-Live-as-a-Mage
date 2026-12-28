using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>섬에 놓인 새 자리 확인 (묶음 프리팹과 섬 씬 글을 읽음): 땅마다 그 땅의 새가 네댓 곳, 골짜기·벼랑길·화산에는 없음, 산양 절벽 셋에 둥지. 새 데이터와 프리팹의 칸이 다 채워져 있음</summary>
    public sealed class IslandBirdTests
    {
        /// <summary>바닷가로 치는 바다까지의 거리 (m)</summary>
        const float BeachReach = 30f;

        /// <summary>땅마다 있어야 하는 새</summary>
        static readonly Dictionary<string, string> Homes = new()
        {
            ["서쪽 숲"] = "Pheasant", ["가운데 숲"] = "Pheasant", ["동쪽 숲"] = "Pheasant", ["드라이어드 숲"] = "Pheasant",
            ["언덕 들"] = "Quail", ["온천 기슭"] = "Crane", ["갈대 늪"] = "Crane", ["큰 늪"] = "Crane",
        };

        /// <summary>땅 지도</summary>
        LandMapService _land;

        /// <summary>섬의 새 자리</summary>
        BirdsView _birds;

        #region SetUp - 땅 지도와 묶음 프리팹을 읽음
        [SetUp]
        public void SetUp()
        {
            _land = new LandMapService(AssetDatabase.LoadAssetAtPath<LandMapSO>("Assets/Scenes/Island/LandMap.asset"));
            _birds = AssetDatabase.LoadAssetAtPath<BirdsView>("Assets/Scenes/Island/BirdSites.prefab");
        }
        #endregion

        #region EveryLandHasItsBird - 땅마다 그 땅의 새가 네댓 곳 있고, 다른 땅에는 없음. 갈매기는 다 바닷가에 있음
        [Test]
        public void EveryLandHasItsBird()
        {
            foreach ((string land, string bird) in Homes)
                Assert.That(_birds.Spots.Count(spot => LandOf(spot) == land && spot.Bird.name == bird), Is.InRange(4, 5), land);
            foreach (BirdSpotView spot in _birds.Spots.Where(spot => spot.Bird.name != "Seagull"))
                Assert.That(Homes.TryGetValue(LandOf(spot), out string bird) ? bird : null, Is.EqualTo(spot.Bird.name), LandOf(spot));
            // 갈매기 자리
            BirdSpotView[] beach = _birds.Spots.Where(spot => spot.Bird.name == "Seagull").ToArray();
            Assert.That(beach, Has.Length.InRange(4, 5));
            foreach (BirdSpotView spot in beach)
                Assert.That(Enumerable.Range(0, 16).Any(i => !_land.IsLand(GimmickCalculator.OnRing(spot.transform.position, i * 22.5f, BeachReach))), Is.True, spot.transform.position.ToString());
        }
        #endregion

        #region FlocksAreAsManyAsWritten - 한 떼의 수: 갈매기 5쯤, 꿩 1~3, 메추라기 10쯤, 학 2~4
        /// <param name="bird">새</param>
        /// <param name="low">가장 적은 수</param>
        /// <param name="high">가장 많은 수</param>
        [TestCase("Seagull", 4, 6)]
        [TestCase("Pheasant", 1, 3)]
        [TestCase("Quail", 9, 11)]
        [TestCase("Crane", 2, 4)]
        public void FlocksAreAsManyAsWritten(string bird, int low, int high) =>
            Assert.That(_birds.Spots.Where(spot => spot.Bird.name == bird).All(spot => spot.Count >= low && spot.Count <= high), Is.True);
        #endregion

        #region EveryCliffHasANest - 하늘섬 산에 둥지 셋, 둥지마다 한두 마리
        [Test]
        public void EveryCliffHasANest()
        {
            Assert.That(_birds.Nests.Count, Is.EqualTo(3));
            foreach (EagleNestView nest in _birds.Nests)
            {
                Assert.That(LandOf(nest), Is.EqualTo("하늘섬 산"));
                Assert.That(nest.Seats.Count, Is.InRange(1, 2));
                Assert.That(nest.Seats, Has.None.Null);
            }
        }
        #endregion

        #region EveryBirdIsWhole - 새마다 이름과 몸이 있고, 몸의 칸이 다 채워져 있음. 떠돌아다니는 새와 독수리도 이어져 있음
        [Test]
        public void EveryBirdIsWhole()
        {
            Assert.That(new Object[] { _birds.Eagle, _birds.Eagle.Monster, _birds.Eagle.Prefab, _birds.Crow, _birds.Bat, _birds.Small }, Has.None.Null);
            foreach (BirdSO bird in _birds.Spots.Select(spot => spot.Bird).Append(_birds.Crow).Append(_birds.Bat).Append(_birds.Small).Distinct())
            {
                Assert.That(HasText(bird, "_name"), Is.True, bird.name);
                var fields = new SerializedObject(bird.Prefab);
                foreach (string field in new[] { "_unit", "_collider", "_visual", "_left", "_right", "_meat" })
                    Assert.That(fields.FindProperty(field).objectReferenceValue, Is.Not.Null, $"{bird.name} {field}");
                Assert.That(HasText(bird.Prefab.Meat, "_label"), Is.True, bird.name);
            }
            // 독수리 몸에 꺼진 채 붙어 있는 고기 지점
            InteractPointView meat = _birds.Eagle.Prefab.GetComponentInChildren<InteractPointView>(true);
            Assert.That(meat.Id, Is.EqualTo("bird_meat"));
            Assert.That(meat.gameObject.activeSelf, Is.False);
            Assert.That(HasText(meat, "_label"), Is.True);
        }
        #endregion

        #region HasText - 다국어 글 칸이 표의 글을 가리키는지
        /// <param name="target">볼 것</param>
        /// <param name="field">칸 이름</param>
        static bool HasText(Object target, string field) => new SerializedObject(target).FindProperty(field + ".m_TableEntryReference.m_KeyId").longValue != 0;
        #endregion

        #region IslandSceneHasThem - 섬 씬의 현장 화면에 새 자리가 이어져 있음 (씬을 안 열고 글로 읽음)
        [Test]
        public void IslandSceneHasThem()
        {
            string line = File.ReadLines("Assets/Scenes/Island.unity").First(text => text.StartsWith("  _birds: "));
            Assert.That(line, Does.Not.Contain("fileID: 0}"));
        }
        #endregion

        #region LandOf - 그것이 놓인 땅의 도면 이름
        /// <param name="place">볼 것</param>
        string LandOf(Component place) => _land.DebugNameAt(place.transform.position);
        #endregion
    }
}
