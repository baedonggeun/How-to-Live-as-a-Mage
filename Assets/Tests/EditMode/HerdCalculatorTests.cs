using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>무리 계산 확인: 종마다 어떤 수든 몬스터로 다 나뉘고, 단계마다 새 역할이 나오고, 조마다 고르게 섞이고, 조마다 일을 고르게 맡고, 서는 자리가 안 겹치고, 나타나는 거리가 몸집에 맞고, 섬 씬의 자리와 생태계의 자리가 맞는지</summary>
    public sealed class HerdCalculatorTests
    {
        /// <summary>섬 씬</summary>
        const string IslandPath = "Assets/Scenes/Island.unity";

        /// <summary>무리 데이터 폴더</summary>
        const string HerdFolder = "Assets/Data/Herds";

        /// <summary>몸 높이의 몇 배 거리에서 나타나는지 (화면에서 4픽셀쯤)</summary>
        const float SightPerHeight = 220f;

        /// <summary>크기 1일 때 몸 높이 (m)</summary>
        const float BodyHeight = 1.6f;

        #region Herds - 무리 데이터 전부
        static HerdSO[] Herds() => AssetDatabase.FindAssets("t:HerdSO", new[] { HerdFolder }).Select(guid => AssetDatabase.LoadAssetAtPath<HerdSO>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
        #endregion

        #region Herd - 그 종의 무리 데이터
        /// <param name="kind">종</param>
        static HerdSO Herd(HerdKind kind) => AssetDatabase.LoadAssetAtPath<HerdSO>($"{HerdFolder}/{kind}.asset");
        #endregion

        #region Names - 그 무리를 이루는 몬스터 이름과 수 ('Goblin 6 GoblinSoldier 2'. 이름 차례)
        /// <param name="kind">종</param>
        /// <param name="count">사는 수</param>
        /// <param name="stage">단계</param>
        /// <param name="hasLeader">우두머리가 있는지</param>
        static string Names(HerdKind kind, int count, int stage, bool hasLeader = false)
        {
            var members = new List<HerdRoleEntry>();
            HerdCalculator.Compose(Herd(kind).Roles, new HabitatSpec(kind, count, stage, hasLeader), members);
            return string.Join(" ", members.GroupBy(role => role.Monster.name).OrderBy(group => group.Key, System.StringComparer.Ordinal).Select(group => $"{group.Key} {group.Count()}"));
        }
        #endregion

        #region EveryCountIsFilled - 종마다 0에서 60까지 어떤 수, 어떤 단계든 몬스터로 나눈 것을 더하면 그 수. 우두머리는 있을 때만 하나
        [TestCaseSource(nameof(Herds))]
        public void EveryCountIsFilled(HerdSO herd)
        {
            var members = new List<HerdRoleEntry>();
            // 우두머리를 둔 종인지
            bool led = herd.Roles.Any(role => role.IsLeader);
            foreach (bool hasLeader in new[] { false, true })
                for (int stage = 0; stage <= 3; stage++)
                    for (int count = 0; count <= 60; count++)
                    {
                        HerdCalculator.Compose(herd.Roles, new HabitatSpec(herd.Kind, count, stage, hasLeader), members);
                        Assert.That(members.Count, Is.EqualTo(count));
                        Assert.That(members.Count(role => role.IsLeader), Is.EqualTo(led && hasLeader && count > 0 ? 1 : 0));
                    }
        }
        #endregion

        #region RolesComeWithStages - 고블린은 큰 무리부터 전투병과 사수, 부족부터 홉고블린과 주술사와 족장이 나오고, 오크는 부락부터 광전사, 군락부터 멧돼지 기수와 주술사가 나옴. 퀸은 태어난 늪에만
        [Test]
        public void RolesComeWithStages()
        {
            Assert.That(Names(HerdKind.Goblin, 8, 0), Is.EqualTo("Goblin 8"));
            Assert.That(Names(HerdKind.Goblin, 9, 1), Is.EqualTo("Goblin 6 GoblinArcher 1 GoblinSoldier 2"));
            Assert.That(Names(HerdKind.Goblin, 16, 2, true), Is.EqualTo("Goblin 6 GoblinArcher 3 GoblinChief 1 GoblinShaman 1 GoblinSoldier 4 Hobgoblin 1"));
            Assert.That(Names(HerdKind.Goblin, 40, 3, true), Is.EqualTo("Goblin 14 GoblinArcher 8 GoblinChief 1 GoblinShaman 3 GoblinSoldier 10 Hobgoblin 4"));
            Assert.That(Names(HerdKind.Goblin, 16, 2), Does.Not.Contain("GoblinChief"));
            Assert.That(Names(HerdKind.GoblinPost, 5, 0), Is.EqualTo("Goblin 2 GoblinArcher 1 GoblinSoldier 2"));
            Assert.That(Names(HerdKind.Orc, 5, 0), Is.EqualTo("OrcHunter 1 OrcWarrior 4"));
            Assert.That(Names(HerdKind.Orc, 8, 1), Is.EqualTo("OrcBerserker 2 OrcHunter 2 OrcWarrior 4"));
            Assert.That(Names(HerdKind.Orc, 8, 2), Is.EqualTo("OrcBerserker 2 OrcBoarRider 1 OrcHunter 2 OrcShaman 1 OrcWarrior 2"));
            Assert.That(Names(HerdKind.Swarm, 24, 0), Is.EqualTo("Slime 24"));
            Assert.That(Names(HerdKind.Swarm, 24, 0, true), Is.EqualTo("Slime 23 SlimeQueen 1"));
        }
        #endregion

        #region PacksAreMixed - 고블린 1~40마리와 오크 1~8마리: 족장의 조는 족장과 고블린 넷까지, 나머지 조는 넷까지에 수가 고르고 센 역할이 한 조에 몰리지 않음. 조마다 모이는 자리가 다 있음
        [Test]
        public void PacksAreMixed()
        {
            foreach ((HerdKind kind, int most) in new[] { (HerdKind.Goblin, 40), (HerdKind.Orc, 8) })
            {
                HerdSO herd = Herd(kind);
                var members = new List<HerdRoleEntry>();
                var slots = new List<HerdSlotSpec>();
                for (int count = 1; count <= most; count++)
                    for (int stage = 0; stage <= 3; stage++)
                    {
                        HerdCalculator.Compose(herd.Roles, new HabitatSpec(kind, count, stage, stage >= 2), members);
                        HerdCalculator.Arrange(members, herd.PackSize, herd.LeastPacks, slots);
                        Assert.That(slots.Select(slot => slot.Role), Is.EquivalentTo(members));
                        Assert.That(slots.Select(slot => slot.Pack), Is.Ordered);
                        // 조마다 든 것
                        HerdRoleEntry[][] packs = slots.GroupBy(slot => slot.Pack).Select(group => group.Select(slot => slot.Role).ToArray()).ToArray();
                        Assert.That(packs.Length, Is.LessThanOrEqualTo(herd.PackSpots.Count));
                        if (packs[0][0].IsLeader)
                        {
                            Assert.That(packs[0].Skip(1).All(role => role.IsRest), Is.True);
                            Assert.That(packs[0].Length, Is.LessThanOrEqualTo(1 + herd.PackSize));
                            packs = packs.Skip(1).ToArray();
                        }
                        if (packs.Length == 0) continue;
                        Assert.That(packs.Max(pack => pack.Length), Is.LessThanOrEqualTo(herd.PackSize));
                        Assert.That(packs.Max(pack => pack.Length) - packs.Min(pack => pack.Length), Is.LessThanOrEqualTo(1));
                        foreach (HerdRoleEntry role in herd.Roles.Where(role => !role.IsRest && !role.IsLeader))
                            Assert.That(packs.Max(pack => pack.Count(member => member == role)) - packs.Min(pack => pack.Count(member => member == role)), Is.LessThanOrEqualTo(1), $"{kind} {count} {role.Monster.name}");
                    }
            }
        }
        #endregion

        #region DutiesAreShared - 고블린과 오크: 수가 적어도 둘씩 조가 나뉘고, 우두머리의 조는 맡은 일이 없고, 나머지는 일을 고르게 맡고, 홉고블린이 든 조가 정찰을, 사냥꾼이 든 조가 사냥을 맡음
        [Test]
        public void DutiesAreShared()
        {
            foreach ((HerdKind kind, int most) in new[] { (HerdKind.Goblin, 40), (HerdKind.Orc, 8) })
            {
                HerdSO herd = Herd(kind);
                var members = new List<HerdRoleEntry>();
                var slots = new List<HerdSlotSpec>();
                var shares = new List<DutyEntry>();
                for (int count = 1; count <= most; count++)
                    for (int stage = 0; stage <= 3; stage++)
                    {
                        HerdCalculator.Compose(herd.Roles, new HabitatSpec(kind, count, stage, stage >= 2), members);
                        HerdCalculator.Arrange(members, herd.PackSize, herd.LeastPacks, slots);
                        HerdCalculator.Assign(slots, herd.Duties, shares);
                        // 조의 수, 우두머리의 조가 있는지
                        int packs = slots[^1].Pack + 1;
                        bool led = slots[0].Role.IsLeader;
                        Assert.That(shares.Count, Is.EqualTo(packs));
                        if (!led && count >= herd.LeastPacks * 2) Assert.That(packs, Is.GreaterThanOrEqualTo(herd.LeastPacks), $"{kind} {count}");
                        if (led) Assert.That(shares[0], Is.Null);
                        Assert.That(shares.Skip(led ? 1 : 0), Has.None.Null);
                        // 일마다 맡은 조의 수 (우두머리의 조는 첫째 일)
                        int[] taken = herd.Duties.Select(duty => shares.Count(share => share == duty) + (led && duty == herd.Duties[0] ? 1 : 0)).ToArray();
                        Assert.That(taken.Max() - taken.Min(), Is.LessThanOrEqualTo(1), $"{kind} {count} {stage}");
                        foreach (DutyEntry duty in herd.Duties.Where(duty => duty.Lead != null))
                        {
                            // 조마다 이끄는 몬스터의 수
                            int[] leads = Enumerable.Range(0, packs).Select(pack => slots.Count(slot => slot.Pack == pack && slot.Role.Monster == duty.Lead)).ToArray();
                            int[] mine = Enumerable.Range(0, packs).Where(pack => shares[pack] == duty).Select(pack => leads[pack]).ToArray();
                            int[] others = Enumerable.Range(led ? 1 : 0, packs - (led ? 1 : 0)).Where(pack => shares[pack] != duty).Select(pack => leads[pack]).ToArray();
                            if (mine.Length > 0 && others.Length > 0) Assert.That(mine.Min(), Is.GreaterThanOrEqualTo(others.Max()), $"{kind} {count} {stage}");
                        }
                    }
            }
        }
        #endregion

        #region SwarmStandsApart - 늪의 슬라임은 저마다 따로고 퀸이 맨 앞 (가운데에 섬)
        [Test]
        public void SwarmStandsApart()
        {
            var members = new List<HerdRoleEntry>();
            var slots = new List<HerdSlotSpec>();
            HerdCalculator.Compose(Herd(HerdKind.Swarm).Roles, new HabitatSpec(HerdKind.Swarm, 30, 0, true), members);
            HerdCalculator.Arrange(members, Herd(HerdKind.Swarm).PackSize, 0, slots);
            Assert.That(slots[0].Role.IsLeader, Is.True);
            Assert.That(slots.Select(slot => slot.Pack), Is.EqualTo(Enumerable.Range(0, 30)));
        }
        #endregion

        #region EveryRoleHasABody - 종마다 몬스터 데이터가 있고, 우두머리는 맨 앞에 적혀 있고, 프리팹이 크기에 맞는 거리에서 나타남 (120~500m, 나는 것은 800m까지)
        [TestCaseSource(nameof(Herds))]
        public void EveryRoleHasABody(HerdSO herd)
        {
            Assert.That(herd.Roles.Count(role => role.IsRest), Is.EqualTo(1));
            Assert.That(herd.Roles.Skip(1).Any(role => role.IsLeader), Is.False);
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
