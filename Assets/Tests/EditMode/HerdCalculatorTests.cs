using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>무리 계산 확인: 종마다 어떤 수든 몬스터로 다 나뉘고, 서는 자리가 안 겹치고, 나타나는 거리가 몸집에 맞고, 섬 씬의 자리와 생태계의 자리가 맞는지</summary>
    public sealed class HerdCalculatorTests
    {
        /// <summary>섬 씬</summary>
        const string IslandPath = "Assets/Scenes/Island/Island.unity";

        /// <summary>무리 데이터 폴더</summary>
        const string HerdFolder = "Assets/Data/Herds";

        /// <summary>몸 높이의 몇 배 거리에서 나타나는지 (화면에서 4픽셀쯤)</summary>
        const float SightPerHeight = 220f;

        /// <summary>크기 1일 때 몸 높이 (m)</summary>
        const float BodyHeight = 1.6f;

        #region Herds - 무리 데이터 전부
        static HerdSO[] Herds() => AssetDatabase.FindAssets("t:HerdSO", new[] { HerdFolder }).Select(guid => AssetDatabase.LoadAssetAtPath<HerdSO>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
        #endregion

        #region EveryCountIsFilled - 종마다 0에서 60까지 어떤 수든 몬스터로 나눈 것을 더하면 그 수
        [TestCaseSource(nameof(Herds))]
        public void EveryCountIsFilled(HerdSO herd)
        {
            var members = new List<HerdRoleEntry>();
            for (int count = 0; count <= 60; count++)
            {
                HerdCalculator.Compose(herd.Roles, count, members);
                Assert.That(members.Count, Is.EqualTo(count));
            }
        }
        #endregion

        #region EveryRoleHasABody - 종마다 몬스터 데이터가 있고, 프리팹이 크기에 맞는 거리에서 나타남 (120~500m, 나는 것은 800m까지)
        [TestCaseSource(nameof(Herds))]
        public void EveryRoleHasABody(HerdSO herd)
        {
            Assert.That(herd.Roles.Count(role => role.IsRest), Is.EqualTo(1));
            foreach (HerdRoleEntry role in herd.Roles)
            {
                Assert.That(role.Monster, Is.Not.Null);
                // 안 보이는 가장 가까운 거리
                float least = Mathf.Clamp(role.Monster.Size * BodyHeight * SightPerHeight, 120f, 500f);
                Assert.That(role.Sight, Is.InRange(least - 5f, 800f), role.Monster.name);
            }
        }
        #endregion

        #region SpotsDoNotOverlap - 마흔이 서도 서로 떨어진 거리가 정한 거리의 0.8배는 됨. 첫째는 가운데
        [Test]
        public void SpotsDoNotOverlap()
        {
            Vector3[] spots = Enumerable.Range(0, 40).Select(i => HerdCalculator.Spot(i, 2.5f, 30f)).ToArray();
            Assert.That(spots[0], Is.EqualTo(Vector3.zero));
            for (int i = 0; i < spots.Length; i++)
                for (int j = 0; j < i; j++) Assert.That(Vector3.Distance(spots[i], spots[j]), Is.GreaterThan(2f));
            Assert.That(spots.Max(spot => spot.magnitude), Is.LessThan(16f));
        }
        #endregion

        #region CliffIsNotASpot - 비탈의 땅은 되고, 벼랑 아래나 옆으로 많이 밀린 땅은 안 됨
        [Test]
        public void CliffIsNotASpot()
        {
            Vector3 wanted = Vector3.forward * 5f;
            Assert.That(HerdCalculator.Fits(Vector3.zero, wanted, wanted + Vector3.down * 3f), Is.True);
            Assert.That(HerdCalculator.Fits(Vector3.zero, wanted, wanted + Vector3.down * 8f), Is.False);
            Assert.That(HerdCalculator.Fits(Vector3.zero, wanted, wanted + Vector3.right * 2f), Is.True);
            Assert.That(HerdCalculator.Fits(Vector3.zero, wanted, wanted + Vector3.right * 4f), Is.False);
        }
        #endregion

        #region IslandHasEveryHome - 섬 씬의 자리는 다 생태계가 아는 자리이고 그 종의 무리 데이터가 있음. 생태계의 자리 가운데 섬에 없는 것은 나중에 놓을 거미굴 둘과 드라이어드 숲뿐
        [Test]
        public void IslandHasEveryHome()
        {
            // 생태계, 섬 씬 글에 적힌 자리 id
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, AssetDatabase.LoadAssetAtPath<EcosystemSO>("Assets/Data/Ecosystem.asset"), 1);
            HashSet<HerdKind> kinds = Herds().Select(herd => herd.Kind).ToHashSet();
            string[] placed = SceneIds();
            Assert.That(placed, Is.Unique);
            Assert.That(placed.Where(id => !island.Look(id).IsKnown), Is.Empty, "생태계가 모르는 자리");
            Assert.That(placed.Where(id => !kinds.Contains(island.Look(id).Kind)), Is.Empty, "무리 데이터가 없는 자리");
            string[] known = System.Enum.GetValues(typeof(HerdKind)).Cast<HerdKind>().SelectMany(kind => data.Of(kind)).Select(site => site.Id).Where(id => id.Length > 0).ToArray();
            Assert.That(known.Except(placed).OrderBy(id => id), Is.EqualTo(new[] { "grove", "grove_treant", "lair_004", "lair_007" }));
        }
        #endregion

        #region SceneIds - 섬 씬 파일에 적힌 바깥 자리 id (던전 자리는 뺌. 씬을 안 열고 글로 읽음)
        static string[] SceneIds()
        {
            // SpawnPointView 스크립트의 guid, 씬 파일의 조각들
            string guid = AssetDatabase.AssetPathToGUID("Assets/Scripts/Field/SpawnPointView.cs");
            string[] blocks = System.IO.File.ReadAllText(IslandPath).Split("--- !u!");
            return blocks.Where(block => block.Contains(guid)).Select(block => block.Split('\n').First(line => line.StartsWith("  _id: ")).Substring(7).Trim())
                .Where(id => !id.StartsWith("dgoblin")).ToArray();
        }
        #endregion
    }
}
