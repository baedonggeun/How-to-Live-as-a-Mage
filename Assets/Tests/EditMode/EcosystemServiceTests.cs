using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace Mage.Tests
{
    /// <summary>섬 생태계 확인: 기획 계산 모형이 뽑은 수와 날마다 자리마다 같은지, 잡은 만큼 줄고 우두머리를 잡으면 흩어지는지, 밀린 날을 한꺼번에 세도 같은지</summary>
    public sealed class EcosystemServiceTests
    {
        /// <summary>섬의 사는 자리</summary>
        const string MapPath = "Assets/Data/Ecosystem.asset";

        /// <summary>모형이 뽑은 수 (첫 줄 = 칸 이름. 그다음 = 씨앗|하는 일|날|그날까지 뽑은 난수 수|자리마다 수. 0일 줄은 차원문이 열린 후보)</summary>
        const string CountsPath = "Assets/Tests/EditMode/EcosystemCounts.txt";

        /// <summary>모형이 쓴 변이한 지역의 넓이 (후보 열둘, km²). 섬의 땅을 고쳐 다시 재도 모형과 견줄 수 있게 여기 적어 둠</summary>
        static readonly double[] ModelAreas = { .146, .137, .155, .347, .395, .352, .088, .085, .119, .413, .47, .486 };

        /// <summary>모형에서 변이한 지역 안에 든 자리 (후보 번호, 자리 id): 큰 늪의 슬라임과 비버 못</summary>
        static readonly (int, string)[] ModelMutated = { (9, "lair_020"), (11, "lair_043") };

        /// <summary>난수를 하나 뽑을 때마다 늘어나는 값</summary>
        const uint RandomStep = 0x6D2B79F5u;

        /// <summary>모형이 자리마다 수를 적은 종의 차례</summary>
        static readonly HerdKind[] Columns =
        {
            HerdKind.Rabbit, HerdKind.Deer, HerdKind.Goat, HerdKind.Boar, HerdKind.Beaver, HerdKind.Wolf, HerdKind.Leopard, HerdKind.Goblin, HerdKind.GoblinPost, HerdKind.Orc, HerdKind.Spider,
            HerdKind.Owlbear, HerdKind.Wyvern, HerdKind.Harpy, HerdKind.Bat, HerdKind.Slime,
        };

        #region MatchesTheModel - 같은 씨앗, 같은 사냥이면 150일 동안 날마다 자리마다 수와 난수를 뽑은 수가 모형과 같음
        /// <param name="run">씨앗|하는 일</param>
        [TestCase("1|none")]
        [TestCase("77|gob3")]
        [TestCase("77|raze")]
        [TestCase("5|boss")]
        [TestCase("5|hunt")]
        [TestCase("5|gate")]
        public void MatchesTheModel(string run) => Compare(File.ReadAllLines(CountsPath), run);
        #endregion

        #region CatchingUpMatchesDayByDay - 밀린 날을 한꺼번에 세나 하루씩 세나 같고, 이미 센 날은 다시 안 셈
        [Test]
        public void CatchingUpMatchesDayByDay()
        {
            // 한꺼번에 셀 섬과 하루씩 셀 섬
            EcosystemEntry late = new(), daily = new();
            new EcosystemService(late, Map(), 42).CountTo(60);
            for (int day = 1; day <= 60; day++)
            {
                // 씬을 오갈 때마다 새로 만드는 캡슐 (판 데이터가 있으면 씨앗은 안 씀)
                var island = new EcosystemService(daily, Map(), day == 1 ? 42u : (uint)day);
                island.CountTo(day);
                island.CountTo(day - 1);
            }
            Assert.That(daily.Day, Is.EqualTo(60));
            Assert.That(Counts(daily), Is.EqualTo(Counts(late)));
            Assert.That(daily.RandomState, Is.EqualTo(late.RandomState));
        }
        #endregion

        #region LookTellsTheWebs - 거미굴의 지금 모습에 거미줄을 친 만큼이 들어 있고, 날이 지나며 다 쳐진 굴이 생김
        [Test]
        public void LookTellsTheWebs()
        {
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), 42);
            // 가장 많이 친 만큼
            float most = 0f;
            for (int day = 1; day <= 40; day++)
            {
                island.CountTo(day);
                foreach (HabitatEntry den in data.Of(HerdKind.Spider))
                {
                    Assert.That(island.Look(den.Id).Web, Is.EqualTo((float)den.Web));
                    most = Math.Max(most, island.Look(den.Id).Web);
                }
            }
            Assert.That(most, Is.EqualTo(1f).Within(0.001f));
        }
        #endregion

        #region UnseenKillsAreTold - 안 보는 데서 잡힌 것은 살던 자리와 거기서 떨어진 거리로 사흘 동안 알려 줌. 눈앞에서 잡은 것과 거미가 먹은 것은 안 알려 줌
        [Test]
        public void UnseenKillsAreTold()
        {
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), 42);
            // 30일 동안 잡힌 수
            int total = 0;
            for (int day = 1; day <= 30; day++)
            {
                island.CountTo(day);
                foreach ((string id, UnityEngine.Vector3 offset, int fallen) in island.FindUnseen())
                {
                    Assert.That(island.Look(id).IsKnown, Is.True, id);
                    Assert.That(island.Look(id).Kind, Is.Not.EqualTo(HerdKind.Spider));
                    Assert.That(day - fallen, Is.InRange(0, 3));
                    Assert.That(Math.Abs(offset.x), Is.LessThan(150f));
                    Assert.That(Math.Abs(offset.z), Is.LessThan(81f));
                    if (fallen == day) total++;
                }
            }
            Assert.That(total, Is.InRange(60, 300));
            // 눈앞에서 잡은 사슴
            int before = island.FindUnseen().Count(), carcasses = data.Carcasses.Count;
            island.Kill(data.Of(HerdKind.Deer).First(site => site.Count > 0).Id);
            Assert.That(data.Carcasses, Has.Count.EqualTo(carcasses + 1));
            Assert.That(island.FindUnseen().Count(), Is.EqualTo(before));
        }
        #endregion

        #region BatsStayInWhileGoblinsLive - 박쥐 자리는 수정 동굴과 고블린 동굴 셋이고, 고블린이 사는 동굴에서는 저녁에 안 나오다가 비면 나옴
        [Test]
        public void BatsStayInWhileGoblinsLive()
        {
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), 42);
            island.CountTo(1);
            (string id, string cave)[] roosts = island.FindRoosts().Select(roost => (roost.Id, roost.Cave)).ToArray();
            Assert.That(roosts.Select(roost => roost.cave), Is.EqualTo(new[] { "crystal_cave" }.Concat(data.Of(HerdKind.Goblin).Select(cave => cave.Id))));
            Assert.That(island.BatsAt(roosts[0].id), Is.EqualTo(island.CountAt(roosts[0].id)).And.GreaterThan(0));
            // 첫날 박쥐가 든 고블린 동굴
            (string shared, string home) = roosts.Skip(1).First(roost => island.CountAt(roost.id) > 0);
            Assert.That(island.CountAt(home), Is.GreaterThan(0));
            Assert.That(island.BatsAt(shared), Is.Zero);
            for (int i = island.CountAt(home); i > 0; i--) island.Kill(home);
            Assert.That(island.BatsAt(shared), Is.EqualTo(island.CountAt(shared)).And.GreaterThan(0));
        }
        #endregion

        #region KillTakesOneAndRuinsTheLastCamp - 하나 잡으면 그 자리가 하나 줄고 시체가 남고, 마지막 하나를 잡은 야영지는 불탄 자리가 되고, 빈 자리나 모르는 자리는 아무 일 없음
        [Test]
        public void KillTakesOneAndRuinsTheLastCamp()
        {
            // 첫날 섬
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), 3);
            // 오크가 사는 야영지
            HabitatEntry camp = data.Of(HerdKind.Orc).First(site => site.Count > 0);
            int start = camp.Count;
            island.Kill(camp.Id);
            Assert.That(island.CountAt(camp.Id), Is.EqualTo(start - 1));
            Assert.That(data.Carcasses.Count, Is.EqualTo(1));
            Assert.That(camp.Ruined, Is.False);
            for (int i = 0; i < start + 3; i++) island.Kill(camp.Id);
            Assert.That(island.CountAt(camp.Id), Is.Zero);
            Assert.That(camp.Ruined, Is.True);
            Assert.That(data.Carcasses.Count, Is.EqualTo(start));
            island.Kill("nowhere");
            Assert.That(island.CountAt("nowhere"), Is.Zero);
        }
        #endregion

        #region ChiefOfATribeScattersHalf - 부족의 족장을 잡으면 절반이 흩어져 부족 아래로 떨어지고, 새 왕을 기다리지 않음
        [Test]
        public void ChiefOfATribeScattersHalf()
        {
            (_, EcosystemService island, HabitatEntry tribe) = Tribe();
            int before = tribe.Count;
            island.KillLeader(tribe.Id);
            Assert.That(tribe.Count, Is.EqualTo((int)Math.Floor(before / 2.0 + .5)));
            Assert.That(EcosystemService.StageOf(tribe.Count), Is.LessThan(EcosystemService.TribeStage));
            Assert.That(tribe.Kingless, Is.False);
        }
        #endregion

        #region ChiefStaysUntilKilled - 족장은 부족이 되면 서고, 고블린을 잡아 부족보다 작아져도 그대로 있음 (갔다 왔다고 사라지지 않게). 그때 잡아도 남은 절반이 흩어지고, 혼자 남은 족장을 잡으면 동굴이 빔
        [Test]
        public void ChiefStaysUntilKilled()
        {
            (EcosystemEntry data, EcosystemService island, HabitatEntry tribe) = Tribe();
            Assert.That(island.Look(tribe.Id).HasLeader, Is.True);
            Assert.That(data.Of(HerdKind.Goblin).Count(cave => island.Look(cave.Id).HasLeader), Is.EqualTo(1));
            while (tribe.Count > 7) island.Kill(tribe.Id);
            island.CountTo(data.Day + 1);
            Assert.That(tribe.Count, Is.InRange(7, 8));
            Assert.That(island.Look(tribe.Id).HasLeader, Is.True);
            Assert.That(island.Look(tribe.Id).Stage, Is.EqualTo(EcosystemService.TribeStage));
            int before = tribe.Count;
            island.KillLeader(tribe.Id);
            Assert.That(tribe.Count, Is.EqualTo((before + 1) / 2));
            Assert.That(island.Look(tribe.Id).HasLeader, Is.False);
            Assert.That(island.Look(tribe.Id).Stage, Is.Zero);
            tribe.HasChief = true;
            while (tribe.Count > 1) island.Kill(tribe.Id);
            island.KillLeader(tribe.Id);
            Assert.That(island.Look(tribe.Id).Count, Is.Zero);
            Assert.That(island.Look(tribe.Id).HasLeader, Is.False);
        }
        #endregion

        #region LostKingIsForgotten - 왕국의 왕을 잡으면 부족만큼 남아 새 왕을 기다리고, 그 부족을 더 잡아 줄이면 기다리지 않음 (비운 동굴에 이튿날 열여섯이 돌아오지 않음)
        [Test]
        public void LostKingIsForgotten()
        {
            (EcosystemEntry data, EcosystemService island, HabitatEntry cave) = Tribe();
            cave.Count = EcosystemService.KingdomCount;
            island.KillLeader(cave.Id);
            Assert.That(cave.Count, Is.EqualTo(EcosystemService.TribeCount));
            Assert.That(cave.Kingless, Is.True);
            Assert.That(island.Look(cave.Id).HasLeader, Is.False);
            island.CountTo(data.Day + 1);
            Assert.That(cave.Kingless, Is.True);
            Assert.That(island.Look(cave.Id).HasLeader, Is.False);
            while (cave.Count > 0) island.Kill(cave.Id);
            Assert.That(cave.Kingless, Is.False);
            island.CountTo(data.Day + 1);
            Assert.That(cave.Count, Is.LessThanOrEqualTo(5));
        }
        #endregion

        #region LookShowsRuins - 다 잡은 야영지는 불탄 자리로 보이고, 고블린 동굴은 비어도 안 탐
        [Test]
        public void LookShowsRuins()
        {
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), 3);
            HabitatEntry camp = data.Of(HerdKind.Orc).First(site => site.Count > 0);
            Assert.That(island.Look(camp.Id).IsRuined, Is.False);
            while (camp.Count > 0) island.Kill(camp.Id);
            Assert.That(island.Look(camp.Id).IsRuined, Is.True);
            HabitatEntry gate = data.Of(HerdKind.Goblin)[0];
            island.Empty(gate.Id);
            Assert.That(island.Look(gate.Id).IsRuined, Is.False);
        }
        #endregion

        #region Tribe - 부족이 설 때까지 센 섬과 그 동굴
        static (EcosystemEntry data, EcosystemService island, HabitatEntry tribe) Tribe()
        {
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), 3);
            HabitatEntry tribe = null;
            for (int day = 2; tribe == null && day < 60; day++)
            {
                island.CountTo(day);
                tribe = data.Of(HerdKind.Goblin).Find(cave => EcosystemService.StageOf(cave.Count) == EcosystemService.TribeStage);
            }
            Assert.That(tribe, Is.Not.Null);
            return (data, island, tribe);
        }
        #endregion

        #region HeldSitesStayAsTheyWere - 눈앞에 나와 있는 무리는 날이 지나도 그대로고, 의뢰가 잡으라는 무리는 저절로 안 줆. 나머지는 그대로 셈
        [Test]
        public void HeldSitesStayAsTheyWere()
        {
            // 첫날 섬 (늑대 자리 하나는 눈앞에, 나머지는 의뢰 대상)
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), 3);
            HabitatEntry[] packs = data.Of(HerdKind.Wolf).Where(site => site.Count > 0).ToArray();
            string seen = packs[0].Id;
            int start = packs[0].Count;
            Dictionary<string, int> wanted = packs.Skip(1).ToDictionary(site => site.Id, site => site.Count);
            island.IsOut = id => id == seen;
            island.IsWanted = wanted.ContainsKey;
            for (int day = 2; day <= 40; day++)
            {
                island.CountTo(day);
                Assert.That(island.CountAt(seen), Is.EqualTo(start), $"{day}일째 눈앞의 무리");
                foreach (string id in wanted.Keys.ToArray())
                {
                    Assert.That(island.CountAt(id), Is.GreaterThanOrEqualTo(wanted[id]), $"{day}일째 {id}");
                    wanted[id] = island.CountAt(id);
                }
            }
            Assert.That(data.Of(HerdKind.Goblin).Max(cave => cave.Count), Is.GreaterThan(6));
            island.IsOut = island.IsWanted = _ => false;
            island.Kill(seen);
            Assert.That(island.CountAt(seen), Is.EqualTo(start - 1));
        }
        #endregion

        #region LandOpensWithTheTribe - 차지한 땅: 부족이면 본거지 둘레 500m가 고블린의 땅이고 (1지역에서만), 부족이 아니면 아무 데도 아님. 오크는 부락부터 야영지 둘레 500m, 군락이면 700m (2지역에서만)
        [Test]
        public void LandOpensWithTheTribe()
        {
            (EcosystemEntry data, EcosystemService island, HabitatEntry tribe) = Tribe();
            Assert.That(island.IsLandOf(tribe.Id, 1, 490f), Is.True);
            Assert.That(new[] { island.IsLandOf(tribe.Id, 1, 510f), island.IsLandOf(tribe.Id, 2, 100f), island.IsLandOf(data.Of(HerdKind.Deer)[0].Id, 1, 0f), island.IsLandOf("nowhere", 1, 0f) }, Is.All.False);
            tribe.Count = EcosystemService.TribeCount - 1;
            Assert.That(island.IsLandOf(tribe.Id, 1, 100f), Is.False);
            // 오크 야영지
            HabitatEntry camp = data.Of(HerdKind.Orc)[0];
            camp.Count = 6;
            data.OrcStage = 0;
            Assert.That(island.IsLandOf(camp.Id, 2, 100f), Is.False);
            data.OrcStage = 1;
            Assert.That(island.IsLandOf(camp.Id, 2, 490f), Is.True);
            Assert.That(new[] { island.IsLandOf(camp.Id, 2, 600f), island.IsLandOf(camp.Id, 1, 100f) }, Is.All.False);
            data.OrcStage = 2;
            Assert.That(island.IsLandOf(camp.Id, 2, 690f), Is.True);
        }
        #endregion

        #region SeenHuntsFollowTheDailyDiet - 눈앞에서도 하루 셈에서 먹는 종만 잡음: 숨을 만큼만 남은 무리, 많이 모인 고블린, 의뢰 자리는 못 잡고, 오크는 부락이 되면 사냥을 안 함
        [Test]
        public void SeenHuntsFollowTheDailyDiet()
        {
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), 3);
            // 종마다 사는 자리 하나 (넉넉히 사는 것으로 맞춤)
            string Home(HerdKind kind, int count)
            {
                HabitatEntry site = data.Of(kind)[0];
                site.Count = count;
                return site.Id;
            }
            string wolf = Home(HerdKind.Wolf, 6), bear = Home(HerdKind.Owlbear, 2), orc = Home(HerdKind.Orc, 6), goblin = Home(HerdKind.Goblin, 8);
            string deer = Home(HerdKind.Deer, 8), rabbit = Home(HerdKind.Rabbit, 8), leopard = Home(HerdKind.Leopard, 1);
            Assert.That(new[] { island.CanHunt(wolf, deer), island.CanHunt(wolf, rabbit), island.CanHunt(bear, goblin), island.CanHunt(goblin, rabbit), island.CanHunt(orc, deer) }, Is.All.True);
            Assert.That(new[] { island.CanHunt(wolf, goblin), island.CanHunt(wolf, bear), island.CanHunt(goblin, deer), island.CanHunt(deer, rabbit), island.CanHunt(leopard, deer), island.CanHunt(wolf, "nowhere") }, Is.All.False);
            data.OrcStage = 1;
            Assert.That(island.CanHunt(orc, deer), Is.False);
            Home(HerdKind.Goblin, 16);
            Assert.That(island.CanHunt(bear, goblin), Is.False);
            Home(HerdKind.Deer, 3);
            Assert.That(island.CanHunt(wolf, deer), Is.False);
            Home(HerdKind.Deer, 4);
            Assert.That(island.CanHunt(wolf, deer), Is.True);
            foreach (string wanted in new[] { wolf, deer })
            {
                island.IsWanted = id => id == wanted;
                Assert.That(island.CanHunt(wolf, deer), Is.False);
            }
        }
        #endregion

        #region SeenHuntsArePaidForByTheDay - 눈앞에서 하나 잡으면 수가 하나 줄고 그만큼 먹은 것으로 쳐서 더는 못 잡고, 하루가 지나 배가 고파지면 다시 잡음 (눈앞에 있어도). 안 먹는 종이면 수만 줄어듦
        [Test]
        public void SeenHuntsArePaidForByTheDay()
        {
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), 3);
            // 늑대 무리와 거기서 가장 가까운 사슴 떼
            HabitatEntry wolves = data.Of(HerdKind.Wolf).First(site => site.Count > 0);
            HabitatEntry deer = data.Of(HerdKind.Deer).First(site => site.Count > 5);
            wolves.Debt = 0;
            // 시작한 수
            int start = deer.Count;
            island.Slay(deer.Id, wolves.Id);
            Assert.That(deer.Count, Is.EqualTo(start - 1));
            Assert.That(wolves.Debt, Is.EqualTo(-1.0));
            Assert.That(data.Carcasses.Count, Is.EqualTo(1));
            Assert.That(island.CanHunt(wolves.Id, deer.Id), Is.False);
            island.IsOut = id => id == wolves.Id || id == deer.Id;
            island.CountTo(data.Day + 1);
            Assert.That(island.CountAt(deer.Id), Is.EqualTo(start - 1));
            Assert.That(island.CanHunt(wolves.Id, deer.Id), Is.True);
            HabitatEntry cave = data.Of(HerdKind.Goblin)[0];
            double debt = data.Of(HerdKind.Wolf).First(site => site.Id == wolves.Id).Debt;
            int goblins = cave.Count;
            island.Slay(cave.Id, wolves.Id);
            Assert.That(cave.Count, Is.EqualTo(goblins - 1));
            Assert.That(data.Of(HerdKind.Wolf).First(site => site.Id == wolves.Id).Debt, Is.EqualTo(debt));
        }
        #endregion

        #region PortalsOpenAtOneOfThreeSites - 차원문마다 후보 셋 가운데 하나에 열리고, 씨앗이 다르면 자리도 다름
        [Test]
        public void PortalsOpenAtOneOfThreeSites()
        {
            // 차원문 이름, 씨앗마다 열린 자리
            string[] portals = { "crystal_cave", "volcano", "sky_island", "sunken_temple" };
            string[] opened = Enumerable.Range(1, 30).Select(seed => new EcosystemService(new EcosystemEntry(), Map(), (uint)seed)).Select(island => string.Concat(portals.Select(island.OpenedSite))).ToArray();
            Assert.That(opened.SelectMany(sites => sites).Distinct().OrderBy(site => site), Is.EqualTo("012"));
            Assert.That(opened.Distinct().Count(), Is.GreaterThan(10));
        }
        #endregion

        #region Compare - 한 판을 모형과 날마다 견줌
        /// <param name="lines">모형이 뽑은 수</param>
        /// <param name="run">씨앗|하는 일</param>
        public static void Compare(string[] lines, string run)
        {
            // 칸 이름, 이 판의 줄
            string[] names = lines[0].Split('|')[1].Split(',');
            string[][] days = lines.Where(line => line.StartsWith(run + "|", StringComparison.Ordinal)).Select(line => line.Split('|')).ToArray();
            Assert.That(days.Length, Is.GreaterThan(100));
            // 씨앗, 판 데이터, 섬
            uint seed = uint.Parse(run.Split('|')[0], CultureInfo.InvariantCulture);
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), seed);
            Assert.That(string.Join(",", data.OpenCandidates), Is.EqualTo(days[0][4]), "열린 차원문");
            // 퀸이 산 날
            int queenDays = 0;
            foreach (string[] line in days.Skip(1))
            {
                // 며칠째
                int day = int.Parse(line[2], CultureInfo.InvariantCulture);
                island.CountTo(day);
                if (day > 1) Act(run.Split('|')[1], island, data, day, ref queenDays);
                // 다른 칸
                string[] expected = line[4].Split(',');
                int[] counts = Counts(data);
                Assert.That(counts.Length, Is.EqualTo(names.Length));
                string wrong = string.Join(", ", names.Select((name, i) => (name, i)).Where(column => counts[column.i].ToString(CultureInfo.InvariantCulture) != expected[column.i]).Select(column => $"{column.name} {counts[column.i]} (모형 {expected[column.i]})"));
                Assert.That(wrong, Is.Empty, $"{day}일째");
                Assert.That(data.RandomState, Is.EqualTo(unchecked(seed + uint.Parse(line[3], CultureInfo.InvariantCulture) * RandomStep)), $"{day}일째까지 난수를 뽑은 수");
            }
        }
        #endregion

        #region Counts - 모형의 칸 차례대로 자리마다 수
        /// <param name="data">생태계 판 데이터</param>
        static int[] Counts(EcosystemEntry data)
        {
            // 퀸의 늪
            HabitatEntry swamp = data.Of(HerdKind.Swarm)[0];
            return Columns.SelectMany(kind => data.Of(kind)).Select(site => site.Count).Append(swamp.Count).Append(swamp.HasQueen ? 1 : 0)
                .Concat(new[] { HerdKind.CrystalWorm, HerdKind.Salamander, HerdKind.Mutant, HerdKind.Dryad, HerdKind.Treant }.SelectMany(kind => data.Of(kind)).Select(site => site.Count)).ToArray();
        }
        #endregion

        #region Act - 그날을 센 다음 파티가 하는 일 (모형과 같게)
        /// <param name="what">하는 일</param>
        /// <param name="island">섬</param>
        /// <param name="data">생태계 판 데이터</param>
        /// <param name="day">며칠째</param>
        /// <param name="queenDays">퀸이 산 날</param>
        static void Act(string what, EcosystemService island, EcosystemEntry data, int day, ref int queenDays)
        {
            // 깊은 동굴 가운데 큰 쪽
            HabitatEntry cave = data.Of(HerdKind.Goblin).Skip(1).OrderByDescending(site => site.Count).First();
            switch (what)
            {
                case "gob3" when day % 7 == 0:
                    for (int i = 0; i < 3 && cave.Count > 3; i++) island.Kill(cave.Id);
                    break;
                case "raze" when day >= 60 && day % 7 == 0:
                    foreach (HabitatEntry site in new[] { Nearest(data, HerdKind.GoblinPost), Nearest(data, HerdKind.Orc) })
                        while (site is { Count: > 0 }) island.Kill(site.Id);
                    break;
                case "boss":
                    if (cave.Count >= EcosystemService.KingdomCount) island.KillLeader(cave.Id);
                    queenDays = data.Of(HerdKind.Swarm)[0].HasQueen ? queenDays + 1 : 0;
                    if (queenDays < 10) break;
                    island.KillLeader(data.Of(HerdKind.Swarm)[0].Id);
                    queenDays = 0;
                    break;
                case "hunt":
                    foreach (HerdKind kind in new[] { HerdKind.Rabbit, HerdKind.Deer, HerdKind.Boar, HerdKind.Wolf })
                        if (Nearest(data, kind) is { } herd) island.Kill(herd.Id);
                    break;
                case "gate" when day == 7:
                    island.Empty(data.Of(HerdKind.Goblin)[0].Id);
                    break;
            }
        }
        #endregion

        #region Nearest - 정문 앞(120m)에서 가장 가까운, 누가 사는 자리 (없으면 null)
        /// <param name="data">생태계 판 데이터</param>
        /// <param name="kind">종</param>
        static HabitatEntry Nearest(EcosystemEntry data, HerdKind kind) =>
            data.Of(kind).Where(site => site.Count > 0).OrderBy(site => site.Site.East * site.Site.East + (site.Site.North - .12) * (site.Site.North - .12)).FirstOrDefault();
        #endregion

        #region PortalBeastsKeepTheirNumbers - 차원문 둘레에는 첫날부터 정한 수가 살고, 날이 지나도 그보다 안 늘고, 잡아서 비워도 두 달 안에 다시 다 참
        [Test]
        public void PortalBeastsKeepTheirNumbers()
        {
            var data = new EcosystemEntry();
            var island = new EcosystemService(data, Map(), 42);
            // 크리스탈 웜, 샐러맨더, 차원문 넷의 변이 짐승. 정한 수
            HabitatEntry[] beasts = new[] { HerdKind.CrystalWorm, HerdKind.Salamander, HerdKind.Mutant }.SelectMany(kind => data.Of(kind)).ToArray();
            int[] rooms = { 3, 3, 2, 4, 4, 4 };
            island.CountTo(1);
            Assert.That(beasts.Select(site => site.Count), Is.EqualTo(rooms));
            for (int day = 2; day <= 150; day++)
            {
                island.CountTo(day);
                for (int i = 0; i < beasts.Length; i++) Assert.That(beasts[i].Count, Is.LessThanOrEqualTo(rooms[i]), $"{day}일째 {beasts[i].Id}");
            }
            foreach (HabitatEntry site in beasts)
                while (site.Count > 0) island.Kill(site.Id);
            // 다시 다 찬 적이 있는 곳
            var full = new HashSet<HabitatEntry>();
            for (int day = 151; day <= 210; day++)
            {
                island.CountTo(day);
                full.UnionWith(beasts.Where((site, i) => site.Count == rooms[i]));
            }
            Assert.That(full, Is.EquivalentTo(beasts));
        }
        #endregion

        #region Map - 섬의 사는 자리 데이터 (변이한 지역은 모형이 쓴 값으로)
        static EcosystemSO Map()
        {
            // 에셋이 안 바뀌게 떠 온 것
            EcosystemSO map = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<EcosystemSO>(MapPath));
            map.SetAreas(ModelAreas, (candidate, site) => ModelMutated.Contains((candidate, site.Id)));
            return map;
        }
        #endregion
    }
}
