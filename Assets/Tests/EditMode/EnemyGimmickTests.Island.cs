using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 섬에서만 하는 기믹: 오크 사냥꾼의 야영지 부르기와 발자국 쫓기, 하피의 물건 가져가기, 굴 옆에서 안 우는 늑대
    public sealed partial class EnemyGimmickTests
    {
        #region HunterCallsTheCampOnce - 사냥꾼 둘 가운데 먼저 창을 던진 하나가 1초 숨을 들이쉬었다가 외쳐서 야영지의 조를 다 부름. 그 싸움에서는 더 안 부름
        [Test]
        public void HunterCallsTheCampOnce()
        {
            List<EnemyController> hunters = SpawnHunters(100f, true);
            // 야영지를 부른 것
            var alarms = new List<(EnemyController caller, bool all)>();
            _field.Alarmed += (caller, all) => alarms.Add((caller, all));
            EnemyController caller = RunUntilRally(4f);
            Assert.That(caller.DebugDoing, Is.EqualTo("야영지 부르기 · 숨 들이쉬기"));
            Assert.That(caller.GetComponent<ShootGimmick>().Shots, Is.EqualTo(1));
            Run(0.8f);
            Assert.That(alarms, Is.Empty);
            RunUntil(caller, "야영지 부르기 · 크게 외치기", 0.4f);
            Assert.That(alarms, Is.EqualTo(new[] { (caller, true) }));
            RunUntil(caller, "쏘기 · 겨누기", 3.5f);
            Run(12f);
            Assert.That(alarms.Count, Is.EqualTo(1));
            Assert.That(hunters.Sum(hunter => hunter.GetComponent<ShootGimmick>().Shots), Is.GreaterThan(6));
        }
        #endregion

        #region SilencedHunterCallsNobody - 숨을 들이쉬는 사이에 쓰러뜨리면 아무도 못 들음. 남은 사냥꾼도 그 싸움에서는 안 부름
        [Test]
        public void SilencedHunterCallsNobody()
        {
            SpawnHunters(100f, true);
            bool called = false;
            _field.Alarmed += (_, _) => called = true;
            EnemyController caller = RunUntilRally(4f);
            Run(0.5f);
            Kill(caller);
            Run(10f);
            Assert.That(called, Is.False);
        }
        #endregion

        #region CalledCampDoesNotCallAgain - 야영지의 다른 조가 벌써 와서 싸우고 있으면 더 안 부름
        [Test]
        public void CalledCampDoesNotCallAgain()
        {
            Vector3 camp = Vector3.forward * 112f;
            SpawnWildHunter(new Vector3(-3f, 0f, 12f), camp);
            SpawnWildHunter(new Vector3(3f, 0f, 12f), camp, 2);
            for (int i = 0; i < 40; i++)
            {
                Run(0.2f);
                Assert.That(Doings(), Has.None.StartsWith("야영지 부르기"));
            }
        }
        #endregion

        #region SomeHuntersNeverCall - 야영지가 200m보다 멀거나, 사는 곳이 없는 사냥꾼(시험용 평지)은 안 부르고 창만 던짐
        /// <param name="distance">야영지까지 거리 (m)</param>
        /// <param name="isWild">전초기지 밖 무리인지</param>
        [TestCase(260f, true)]
        [TestCase(100f, false)]
        public void SomeHuntersNeverCall(float distance, bool isWild)
        {
            List<EnemyController> hunters = SpawnHunters(distance, isWild);
            for (int i = 0; i < 60; i++)
            {
                Run(0.2f);
                Assert.That(Doings(), Has.None.StartsWith("야영지 부르기"));
            }
            Assert.That(hunters.Sum(hunter => hunter.GetComponent<ShootGimmick>().Shots), Is.GreaterThan(6));
        }
        #endregion

        #region HunterFollowsThePrints - 파티를 못 본 사냥꾼이 가까이 난 발자국 가운데 가장 새것으로 가서 2초 살피고, 조가 따라가게 알림. 2분 동안은 조가 다시 안 살핌
        [Test]
        public void HunterFollowsThePrints()
        {
            WalkPerson(Vector3.forward * WalkSpeed, 4f);
            // 마지막 발자국 언저리
            Vector3 last = _person.transform.position;
            _person.transform.position = Nowhere;
            Assert.That(_field.FindPrint(last, 12f, out Vector3 print), Is.True);
            Assert.That(Vector3.Distance(print, last), Is.LessThan(5f));
            // 같은 조의 사냥꾼 둘
            List<EnemyController> hunters = new[] { 0f, 3f }.Select(x => SpawnWildHunter(print + new Vector3(8f + x, 0f, 0f), Den)).ToList();
            var trails = new List<EnemyController>();
            _field.TrailFound += trails.Add;
            RunUntil(hunters[0], "발자국 쫓기 · 발자국으로 가기", Notice);
            Run(Notice);
            Assert.That(hunters[1].DebugDoing, Does.StartWith("기본 행동"));
            hunters[0].transform.position = print + Vector3.right * 0.5f;
            RunUntil(hunters[0], "발자국 쫓기 · 발자국 살피기", Frame);
            Run(1.8f);
            Assert.That(trails, Is.Empty);
            Run(0.3f);
            Assert.That(trails, Is.EqualTo(new[] { hunters[0] }));
            Run(100f);
            Assert.That(Doings(), Is.All.StartsWith("기본 행동"));
            Run(30f);
            Assert.That(trails.Count + Doings().Count(doing => doing.StartsWith("발자국 쫓기", System.StringComparison.Ordinal)), Is.GreaterThan(1));
        }
        #endregion

        #region PrintsDoNotMoveEveryone - 발자국을 안 살피는 사냥꾼: 사는 곳이 없는 것, 모닥불 곁에서 쉬는 것, 시킨 일이 있는 것
        [Test]
        public void PrintsDoNotMoveEveryone()
        {
            WalkPerson(Vector3.forward * WalkSpeed, 2f);
            Vector3 last = _person.transform.position;
            _person.transform.position = Nowhere;
            SpawnOrc("OrcHunter", last);
            EnemyController resting = SpawnWildHunter(last + Vector3.right * 2f, last + Vector3.right * 2f);
            Settle(resting, resting.transform.position, HerdKind.Orc, DayPart.Night, false, 1);
            EnemyController eating = SpawnWildHunter(last + Vector3.right * 4f, Den);
            eating.Eat(eating.transform.position + Vector3.forward);
            Run(2f);
            Assert.That(Doings(), Has.None.StartsWith("발자국 쫓기"));
        }
        #endregion

        #region WolvesDoNotHowlByTheDen - 사람이 새끼가 있는 굴에서 25m 안에 있으면 안 울고 바로 틈을 봄. 멀면 전처럼 울기부터
        /// <param name="distance">사람에게서 굴까지 (m)</param>
        /// <param name="doing">알아채고 하는 일</param>
        [TestCase(20f, "둘러싸기 · 틈 보기")]
        [TestCase(30f, "둘러싸기 · 울기")]
        public void WolvesDoNotHowlByTheDen(float distance, string doing)
        {
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.forward * 10f, 1);
            // 낮에 굴에서 하는 일
            HauntEntry haunt = Haunt(HerdKind.Wolf, DayPart.Day);
            wolf.Settle(Vector3.back * distance, wolf.transform.position, wolf.transform.position, haunt, haunt.Pace);
            Run(Notice);
            Assert.That(wolf.DebugDoing, Is.EqualTo(doing));
        }
        #endregion

        #region HarpyTakesGoldToTheNest - 떨어진 금화를 보면 내려가 움켜쥐고 둥지로 날아가 내려놓음. 둥지에 모아 둔 것은 다시 안 집음
        [Test]
        public void HarpyTakesGoldToTheNest()
        {
            // 둥지, 떨어진 금화
            Vector3 nest = Vector3.forward * 80f;
            EnemyController harpy = SpawnFlyingHarpy(nest);
            Transform pile = AddPoint(nest + Vector3.right * 45f);
            // 내려놓은 곳과 금화
            var drops = new List<(Vector3 at, int gold)>();
            _field.LootDropped += (at, gold) => drops.Add((at, gold));
            _field.SetLoot(pile, 100);
            RunUntil(harpy, "물건 가져가기 · 가지러 가기", 8f);
            RunUntil(harpy, "물건 가져가기 · 둥지로 날아가기", 10f);
            Assert.That(harpy.CarriedGold, Is.EqualTo(100));
            Assert.That(_field.Loot == null, Is.True);
            Assert.That(harpy.IsBusy, Is.True);
            RunUntil(harpy, "물건 가져가기 · 내려놓기", 12f);
            RunUntil(harpy, "맴돌기 · 맴돌기", 6f);
            Assert.That(drops.Count, Is.EqualTo(1));
            Assert.That(drops[0].gold, Is.EqualTo(100));
            Assert.That(Vector3.Distance(drops[0].at, nest), Is.LessThan(1.5f));
            Assert.That(harpy.CarriedGold, Is.Zero);
            pile.position = drops[0].at;
            _field.SetLoot(pile, 100);
            Run(20f);
            Assert.That(harpy.DebugDoing, Is.EqualTo("맴돌기 · 맴돌기"));
        }
        #endregion

        #region FlyersHurryToTheParty - 나는 종은 파티를 찾아갈 때 서두르는 만큼 빨리 날고, 느긋한 때에도 제 속도로 낢
        /// <param name="pace">빠르기 (제 속도 대비)</param>
        /// <param name="expected">나는 속도 (m/s)</param>
        [TestCase(0.5f, 6f)]
        [TestCase(1.25f, 7.5f)]
        public void FlyersHurryToTheParty(float pace, float expected)
        {
            EnemyController harpy = SpawnFlyingHarpy(Vector3.forward * 80f);
            // 갈 곳
            Vector3 goal = harpy.transform.position + Vector3.right * 200f;
            harpy.Settle(harpy.Lair, goal, goal, null, pace);
            Run(1f);
            Vector3 from = harpy.transform.position;
            Run(10f);
            Assert.That(harpy.FlatDistance(from), Is.EqualTo(expected * 10f).Within(1f));
        }
        #endregion

        #region CarriedGoldStaysBehind - 몬스터가 금화를 들고 있을 때 파티가 나가면 그 자리에 떨어진 것으로 남음. 방금 죽어서 남긴 금화가 있으면 그것만 남음
        /// <param name="dropped">방금 죽어서 남긴 금화</param>
        /// <param name="expected">다음에 들어왔을 때 놓일 금화</param>
        [TestCase(0, 100)]
        [TestCase(40, 40)]
        public void CarriedGoldStaysBehind(int dropped, int expected)
        {
            var data = new LootEntry();
            var loot = new FieldLootHandler(data, _field, AssetDatabase.LoadAssetAtPath<InteractPointView>("Assets/Prefabs/World/GoldPile.prefab"));
            EnemyController harpy = SpawnFlyingHarpy(Vector3.forward * 80f);
            _field.SetLoot(AddPoint(Vector3.forward * 60f), 100);
            harpy.PickLoot();
            // 들고 있는 하피 바로 아래 땅
            Vector3 under = Vector3.ProjectOnPlane(harpy.transform.position, Vector3.up);
            data.Gold = dropped;
            loot.Leave();
            if (_field.Loot != null) _extras.Add(_field.Loot.gameObject);
            Assert.That(data.Gold, Is.EqualTo(expected));
            if (dropped == 0) Assert.That(Vector3.Distance(data.Position, under), Is.LessThan(0.05f));
        }
        #endregion

        #region ShotHarpyDropsTheGold - 금화를 쥐고 날다가 쓰러지면 바로 아래 땅에 떨어뜨림. 사람을 알아채면 쥔 채로 싸움
        [Test]
        public void ShotHarpyDropsTheGold()
        {
            Vector3 nest = Vector3.forward * 80f;
            EnemyController harpy = SpawnFlyingHarpy(nest);
            var drops = new List<(Vector3 at, int gold)>();
            _field.LootDropped += (at, gold) => drops.Add((at, gold));
            _field.SetLoot(AddPoint(nest + Vector3.right * 45f), 70);
            RunUntil(harpy, "물건 가져가기 · 둥지로 날아가기", 18f);
            Run(1.5f);
            Assert.That(harpy.transform.position.y, Is.GreaterThan(4f));
            _person.transform.position = Vector3.ProjectOnPlane(harpy.transform.position, Vector3.up) + Vector3.back * 12f;
            Run(Notice);
            Assert.That(harpy.DebugDoing, Does.Not.StartWith("물건 가져가기"));
            Assert.That(harpy.CarriedGold, Is.EqualTo(70));
            Assert.That(drops, Is.Empty);
            // 쓰러진 자리의 땅
            Vector3 under = Vector3.ProjectOnPlane(harpy.transform.position, Vector3.up);
            Kill(harpy);
            Assert.That(drops.Count, Is.EqualTo(1));
            Assert.That(drops[0].gold, Is.EqualTo(70));
            Assert.That(Vector3.Distance(drops[0].at, under), Is.LessThan(0.05f));
        }
        #endregion

        #region HarpyTakesTheCorpseToTheNest - 시킨 시체를 발밑에 매달고 둥지로 날아가 내려놓음. 시체는 둥지의 땅에 누움
        [Test]
        public void HarpyTakesTheCorpseToTheNest()
        {
            Vector3 nest = Vector3.forward * 80f;
            EnemyController harpy = SpawnFlyingHarpy(nest);
            EnemyController rabbit = Spawn(Prefabs + "Rabbit", Data + "Rabbit", nest + Vector3.right * 50f, 2);
            Kill(rabbit);
            Run(1f);
            harpy.Haul(rabbit);
            RunUntil(harpy, "물건 가져가기 · 둥지로 날아가기", 12f);
            Run(2f);
            Assert.That(rabbit.IsAloft, Is.True);
            Assert.That(rabbit.transform.position.y, Is.GreaterThan(4f));
            Assert.That(Vector3.Distance(rabbit.transform.position, harpy.transform.position), Is.LessThan(1.2f));
            RunUntil(harpy, "맴돌기 · 맴돌기", 16f);
            Run(0.5f);
            Assert.That(rabbit.IsAloft, Is.False);
            Assert.That(rabbit.transform.position.y, Is.EqualTo(0f).Within(0.05f));
            Assert.That(rabbit.FlatDistance(nest), Is.LessThan(1.5f));
            Assert.That(harpy.Errand, Is.EqualTo(WildErrand.None));
        }
        #endregion

        #region HarpyLetsGoWhenItSeesThePerson - 시체를 나르다가 사람을 알아채면 놓쳐서 바로 아래 땅에 떨어지고 싸움
        [Test]
        public void HarpyLetsGoWhenItSeesThePerson()
        {
            Vector3 nest = Vector3.forward * 80f;
            EnemyController harpy = SpawnFlyingHarpy(nest);
            EnemyController rabbit = Spawn(Prefabs + "Rabbit", Data + "Rabbit", nest + Vector3.right * 50f, 2);
            Kill(rabbit);
            harpy.Haul(rabbit);
            RunUntil(harpy, "물건 가져가기 · 둥지로 날아가기", 12f);
            Run(2f);
            // 놓친 자리의 땅
            Vector3 under = Vector3.ProjectOnPlane(rabbit.transform.position, Vector3.up);
            _person.transform.position = under + Vector3.back * 12f;
            Run(2.5f);
            Assert.That(harpy.DebugDoing, Does.Not.StartWith("물건 가져가기"));
            Assert.That(harpy.Noticed, Is.EqualTo(_person));
            Assert.That(rabbit.IsAloft, Is.False);
            Assert.That(Vector3.Distance(rabbit.transform.position, under), Is.LessThan(2.5f));
        }
        #endregion

        #region OnlyWildHarpiesHoard - 사는 곳이 없는 하피(시험용 평지)는 금화를 봐도 안 집음
        [Test]
        public void OnlyWildHarpiesHoard()
        {
            AddFloor();
            _person.transform.position = Nowhere;
            EnemyController harpy = Spawn(Prefabs + "Harpy", Data + "Harpy", Vector3.zero, 1);
            RunUntil(harpy, "맴돌기 · 맴돌기", 5f);
            _field.SetLoot(AddPoint(Vector3.right * 15f), 100);
            Run(10f);
            Assert.That(harpy.DebugDoing, Is.EqualTo("맴돌기 · 맴돌기"));
        }
        #endregion

        #region IslandGimmicksAllocateNothingPerFrame - 외치고, 발자국을 살피고, 시체를 나르는 동안 새로 할당하는 메모리가 없음
        [Test]
        public void IslandGimmicksAllocateNothingPerFrame()
        {
            Vector3 nest = Vector3.forward * 80f;
            EnemyController harpy = SpawnFlyingHarpy(nest);
            EnemyController rabbit = Spawn(Prefabs + "Rabbit", Data + "Rabbit", nest + Vector3.right * 50f, 2);
            Kill(rabbit);
            // 한 번 나른 다음 다시 나르는 동안을 잼 (처음 부르는 함수가 처음 한 번 할당하는 것은 안 셈)
            harpy.Haul(rabbit);
            RunUntil(harpy, "물건 가져가기 · 내려놓기", 25f);
            RunUntil(harpy, "맴돌기 · 맴돌기", 6f);
            rabbit.transform.position = nest + Vector3.right * 50f;
            harpy.Haul(rabbit);
            RunUntil(harpy, "물건 가져가기 · 가지러 가기", 1f);
            Assert.That(() => Run(12f), Is.Not.AllocatingGCMemory());
            Kill(harpy);
            _person.transform.position = Vector3.zero;
            // 야영지를 부르는 사냥꾼만 남기고 멀리 보냄 (창을 던지면 창이 새로 생김)
            List<EnemyController> hunters = SpawnHunters(100f, true);
            EnemyController caller = RunUntilRally(4f);
            hunters.Single(hunter => hunter != caller).transform.position = Nowhere;
            Run(Notice);
            Assert.That(() => Run(1.6f), Is.Not.AllocatingGCMemory());
            Assert.That(caller.DebugDoing, Is.EqualTo("야영지 부르기 · 크게 외치기"));
        }
        #endregion

        #region SpawnHunters - 사람 앞에 같은 조의 사냥꾼 둘
        /// <param name="distance">야영지까지 거리 (m)</param>
        /// <param name="isWild">전초기지 밖 무리인지</param>
        List<EnemyController> SpawnHunters(float distance, bool isWild) =>
            new[] { -3f, 3f }.Select(x => isWild ? SpawnWildHunter(new Vector3(x, 0f, 12f), Vector3.forward * (12f + distance)) : SpawnOrc("OrcHunter", new Vector3(x, 0f, 12f))).ToList();
        #endregion

        #region SpawnWildHunter - 낮에 사냥 나온 오크 사냥꾼
        /// <param name="at">놓을 자리</param>
        /// <param name="camp">야영지</param>
        /// <param name="pack">조 번호</param>
        EnemyController SpawnWildHunter(Vector3 at, Vector3 camp, int pack = 1)
        {
            EnemyController hunter = Spawn(Prefabs + "OrcHunter", Data + "OrcHunter", at, pack);
            // 거기서 하는 일
            HauntEntry haunt = Haunt(HerdKind.Orc, DayPart.Day, false, 1);
            hunter.Settle(camp, at, at, haunt, haunt.Pace);
            return hunter;
        }
        #endregion

        #region RunUntilRally - 어느 사냥꾼이 야영지를 부르기 시작할 때까지 돌림. 부르는 사냥꾼
        /// <param name="limit">최대 시간 (초)</param>
        EnemyController RunUntilRally(float limit)
        {
            for (float time = 0f; time < limit; time += Frame)
            {
                Run(Frame);
                foreach (EnemyController enemy in _enemies)
                    if (enemy.Unit.IsAlive && enemy.DebugDoing.StartsWith("야영지 부르기", System.StringComparison.Ordinal)) return enemy;
            }
            Assert.Fail($"{limit}초 안에 야영지를 안 부름 ({string.Join(", ", Doings())})");
            return null;
        }
        #endregion

        #region SpawnFlyingHarpy - 낮에 둥지에서 30m 옆 위를 맴도는 하피 (사람은 먼 곳)
        /// <param name="nest">둥지</param>
        EnemyController SpawnFlyingHarpy(Vector3 nest)
        {
            AddFloor();
            _person.transform.position = Nowhere;
            EnemyController harpy = Spawn(Prefabs + "Harpy", Data + "Harpy", nest, 1);
            Settle(harpy, nest + Vector3.right * 30f, HerdKind.Harpy, DayPart.Day);
            RunUntil(harpy, "맴돌기 · 맴돌기", 5f);
            Run(4f);
            return harpy;
        }
        #endregion

        #region AddPoint - 빈 지점 하나를 놓음 (떨어진 금화 자리)
        /// <param name="at">자리</param>
        Transform AddPoint(Vector3 at)
        {
            var point = new GameObject("Point");
            _extras.Add(point);
            point.transform.position = at;
            return point.transform;
        }
        #endregion
    }
}
