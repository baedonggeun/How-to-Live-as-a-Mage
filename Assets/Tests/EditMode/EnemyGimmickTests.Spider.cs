using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    // 거대 거미: 나무 위에서 기다리기, 떨어져 감아서 굴로 끌고 가기, 길 막기, 흔들린 거미줄로 몰려가기, 감긴 거미줄 풀기(스스로·다른 사람·불), 바닥 거미줄
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>시험 굴의 가운데와 묶는 자리 (어귀는 가운데에서 +z로 10m, 거미가 올라갈 나무는 원점)</summary>
        static readonly Vector3 DenCenter = Vector3.back * 30f;
        static readonly Vector3 DenTie = Vector3.back * 34f;

        /// <summary>나무 위에서 기다리는 거미가 하는 일</summary>
        const string Perched = "제자리에서 기다리기 · 나무 위에서 기다리기";

        #region SpiderWaitsOnTheTree - 나무 밑에서 태어난 거미는 올라가 숨음(모험가가 못 알아챔). 파티가 5m 앞에 와도 안 내려오고, 무리를 안 깨우고, 싸우는 적에 안 셈
        [Test]
        public void SpiderWaitsOnTheTree()
        {
            EnemyController spider = PerchedSpider();
            Assert.That(spider.transform.position.y, Is.EqualTo(4.2f).Within(0.1f));
            Assert.That(_field.Nearest(FieldTeam.Enemy, Vector3.zero, 50f), Is.Null);
            // 굴에 있는 같은 무리의 거미
            EnemyController home = SpawnPortal("GiantSpider", DenCenter);
            _person.transform.position = Vector3.forward * 5f;
            Run(3f);
            Assert.That(spider.DebugDoing, Is.EqualTo(Perched));
            Assert.That(home.DebugDoing, Is.EqualTo("제자리에서 기다리기 · 기다리기"));
            Assert.That(_field.InCombat, Is.False);
        }
        #endregion

        #region SpiderDragsToTheDen - 맨 앞 사람이 밑을 지나면 떨어져 감고 끌고 감. 가만히 있으면 안 물고, 굴에 묶어 두면 1분에 체력의 10%를 잃음
        [Test]
        public void SpiderDragsToTheDen()
        {
            EnemyController spider = PerchedSpider();
            _person.transform.position = Vector3.right * 1.5f;
            RunUntil(spider, "끌고 가기 · 나무 위에서 떨어지기", 0.7f);
            RunUntil(spider, "끌고 가기 · 거미줄로 감기", 1f);
            Assert.That(_person.IsWebbed, Is.True);
            Assert.That(_person.Holder, Is.EqualTo(spider.Unit));
            RunUntil(spider, "끌고 가기 · 굴로 끌고 가기", 0.9f);
            Run(2f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            spider.transform.position = DenTie;
            _person.transform.position = _person.Seat.position;
            RunUntil(spider, "끌고 가기 · 묶어 두기", 0.2f);
            Run(1.2f);
            Assert.That(_person.Holder, Is.Null);
            Assert.That(_person.IsWebbed, Is.True);
            Assert.That(_person.IsHeld, Is.True);
            Run(60.5f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp * 0.9f).Within(0.1f));
        }
        #endregion

        #region OnlyTheFrontPersonIsTaken - 굴 어귀에 더 가까운 사람이 있으면 밑을 지나는 사람은 안 덮침. 그 사람이 맨 앞이 되면 바로 덮침
        [Test]
        public void OnlyTheFrontPersonIsTaken()
        {
            EnemyController spider = PerchedSpider();
            // 앞서 간 모험가
            FieldUnitController front = AddPerson(Vector3.back * 8f);
            _person.transform.position = Vector3.right;
            Run(2f);
            Assert.That(spider.DebugDoing, Is.EqualTo(Perched));
            front.transform.position = Vector3.forward * 6f;
            RunUntil(spider, "끌고 가기 · 웅크리기", Notice);
        }
        #endregion

        #region SteppingAsideMakesItMiss - 다 떨어져 갈 때 비키면 헛치고 1.2초 멈칫한 다음 그냥 쫓음
        [Test]
        public void SteppingAsideMakesItMiss()
        {
            EnemyController spider = PerchedSpider();
            _person.transform.position = Vector3.right;
            RunUntil(spider, "끌고 가기 · 나무 위에서 떨어지기", 0.7f);
            Run(0.3f);
            _person.transform.position = Vector3.right * 4f;
            RunUntil(spider, "끌고 가기 · 멈칫하기", 1f);
            Assert.That(_person.IsHeld, Is.False);
            Run(1f);
            Assert.That(spider.DebugDoing, Is.EqualTo("끌고 가기 · 멈칫하기"));
            Run(0.5f);
            Assert.That(spider.DebugDoing, Does.StartWith("기본 행동"));
        }
        #endregion

        #region WalkingUnderTheTreeIsCaught - 나무 밑을 걸어서 지나가면 옆으로 얼마나 비켜 지나가든 감김. 떨어질 때 멈춰 서도 감김
        /// <param name="lane">나무에서 옆으로 떨어진 거리 (m)</param>
        /// <param name="after">떨어지기 시작한 뒤의 빠르기 (m/s)</param>
        [TestCase(0f, 5.6f)]
        [TestCase(1f, 5.6f)]
        [TestCase(-2f, 5.6f)]
        [TestCase(1f, 0f)]
        [TestCase(-2f, 3f)]
        public void WalkingUnderTheTreeIsCaught(float lane, float after) => Assert.That(Cross(new Vector3(lane, 0f, 3.5f), Vector3.back * 5.6f, Vector3.back * after), Is.True);
        #endregion

        #region RunningUnderTheTreeIsMissed - 곧장 뛰어서 지나가거나, 걷다가 떨어질 때 옆으로 뛰면 헛침
        /// <param name="lane">나무에서 옆으로 떨어진 거리 (m)</param>
        /// <param name="before">떨어지기 전의 빠르기 (m/s)</param>
        /// <param name="sideways">떨어질 때 옆으로 뛰는지</param>
        [TestCase(0f, 8.2f, false)]
        [TestCase(1f, 8.2f, false)]
        [TestCase(-2f, 8.2f, false)]
        [TestCase(1f, 5.6f, true)]
        [TestCase(0f, 0.5f, true)]
        public void RunningUnderTheTreeIsMissed(float lane, float before, bool sideways) =>
            Assert.That(Cross(new Vector3(lane, 0f, 3.5f), Vector3.back * before, (sideways ? Vector3.right : Vector3.back) * 8.2f), Is.False);
        #endregion

        #region RunnerIsNotChasedThroughTheAir - 나무 곁을 가로질러 뛰는 사람은 하늘로 따라가지 않고, 뛰어내릴 때 있던 자리에 떨어짐
        [Test]
        public void RunnerIsNotChasedThroughTheAir()
        {
            Assert.That(Cross(new Vector3(-6f, 0f, 2.5f), Vector3.right * 8.2f, Vector3.right * 8.2f), Is.False);
            Assert.That(_person.transform.position.x, Is.LessThan(9f), "따라가면 12m쯤에서야 내려섬");
        }
        #endregion

        #region FallingSpiderDoesNotPush - 떨어지는 동안은 콜라이더를 꺼서 걷는 사람을 밀어내지 않고, 땅에 서면 다시 켬
        [Test]
        public void FallingSpiderDoesNotPush()
        {
            EnemyController spider = PerchedSpider();
            // 거미의 콜라이더
            Collider body = spider.GetComponent<Collider>();
            _person.transform.position = Vector3.right;
            RunUntil(spider, "끌고 가기 · 나무 위에서 떨어지기", 0.7f);
            Run(Frame);
            Assert.That(body.enabled, Is.False);
            RunUntil(spider, "끌고 가기 · 거미줄로 감기", 1f);
            Assert.That(body.enabled, Is.True);
        }
        #endregion

        #region Cross - 사람이 나무(가운데) 밑이나 곁을 지나감. 감기면 true, 거미가 헛치면 false
        /// <param name="from">걷기 시작하는 자리</param>
        /// <param name="before">거미가 떨어지기 전의 걸음 (m/s)</param>
        /// <param name="after">떨어지기 시작한 뒤의 걸음 (m/s)</param>
        bool Cross(Vector3 from, Vector3 before, Vector3 after)
        {
            EnemyController spider = PerchedSpider();
            _person.transform.position = from;
            for (float t = 0f; t < 6f; t += Frame)
            {
                _person.transform.position += (spider.DebugDoing.EndsWith("나무 위에서 떨어지기", StringComparison.Ordinal) ? after : before) * Frame;
                Run(Frame);
                if (_person.IsWebbed) return true;
                if (spider.DebugDoing.EndsWith("멈칫하기", StringComparison.Ordinal)) return false;
            }
            Assert.Fail("안 떨어짐: " + spider.DebugDoing);
            return false;
        }
        #endregion

        #region HitSpiderFallsFromTheTree - 나무 위의 거미가 맞으면 떨어져서 쫓음
        [Test]
        public void HitSpiderFallsFromTheTree()
        {
            EnemyController spider = PerchedSpider();
            _person.transform.position = Vector3.forward * 8f;
            Run(Notice);
            spider.Unit.TakeDamage(5f, _person);
            RunUntil(spider, "제자리에서 기다리기 · 떨어지기", Notice);
            RunUntil(spider, "기본 행동 · 쫓기", 2f);
            Assert.That(spider.transform.position.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(spider.Unit.Cover, Is.EqualTo(FieldCover.Open));
        }
        #endregion

        #region SpiderFallsFromABurntTree - 올라가 있던 나무가 타면 떨어지고, 다시 안 올라가고 땅에서 기다림
        [Test]
        public void SpiderFallsFromABurntTree()
        {
            EnemyController spider = PerchedSpider();
            foreach (TreeView tree in _extras.Select(extra => extra.GetComponent<TreeView>()))
                if (tree != null) tree.enabled = false;
            RunUntil(spider, "제자리에서 기다리기 · 떨어지기", Notice);
            RunUntil(spider, "제자리에서 기다리기 · 기다리기", 3f);
            Assert.That(spider.transform.position.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(spider.Unit.Cover, Is.EqualTo(FieldCover.Open));
        }
        #endregion

        #region StrugglingIsBitten - 끌려가다 스스로 풀거나 주문으로 때리면 멈춰 서서 한 번 물고(풀던 것이 끊김) 다시 끔
        [Test]
        public void StrugglingIsBitten()
        {
            EnemyController spider = HaulingSpider();
            _person.Cocoon.Struggle(true);
            RunUntil(spider, "끌고 가기 · 멈춰 서기", 0.2f);
            RunUntil(spider, "끌고 가기 · 물기", 0.6f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - spider.Monster.Damage));
            Assert.That(_person.Cocoon.IsStruggling, Is.False);
            RunUntil(spider, "끌고 가기 · 굴로 끌고 가기", 0.8f);
            Run(1f);
            Assert.That(spider.DebugDoing, Is.EqualTo("끌고 가기 · 굴로 끌고 가기"));
            spider.Unit.TakeDamage(1f, _person);
            RunUntil(spider, "끌고 가기 · 멈춰 서기", 0.2f);
        }
        #endregion

        #region SpiderLetsGoButTheWebStays - 크게 다치거나(체력 3분의 1 이하) 쓰러지면 놓지만, 놓인 사람은 감긴 채 그 자리에 남음
        [TestCase(0.7f)]
        [TestCase(1f)]
        public void SpiderLetsGoButTheWebStays(float hurt)
        {
            EnemyController spider = HaulingSpider();
            spider.Unit.TakeDamage(spider.Unit.MaxHp * hurt, null);
            Run(0.2f);
            Assert.That(_person.Holder, Is.Null);
            Assert.That(_person.IsWebbed, Is.True);
            // 놓인 자리
            Vector3 at = _person.transform.position;
            Run(1f);
            Assert.That(_person.transform.position, Is.EqualTo(at));
            if (hurt < 1f) Assert.That(spider.DebugDoing, Is.EqualTo("끌고 가기 · 멈칫하기"));
        }
        #endregion

        #region OthersGuardTheMouth - 하나가 끌고 가는 동안 다른 거미는 어귀에 서서 다가온 사람을 묾. 끌고 가던 거미가 쓰러지면 그만둠
        [Test]
        public void OthersGuardTheMouth()
        {
            EnemyController dragger = HaulingSpider();
            // 굴 안의 거미
            EnemyController guard = SpawnPortal("GiantSpider", DenCenter);
            RunUntil(guard, "길 막기 · 길에 서기", Notice);
            guard.transform.position = DenCenter + Vector3.forward * 10f;
            // 구하러 온 모험가
            FieldUnitController rescuer = AddPerson(guard.transform.position + Vector3.forward);
            RunUntil(guard, "길 막기 · 몸 들기", 0.4f);
            RunUntil(guard, "길 막기 · 물기", 0.6f);
            Assert.That(rescuer.Hp, Is.EqualTo(PersonHp - guard.Monster.Damage));
            Kill(dragger);
            Run(1.5f);
            Assert.That(guard.DebugDoing, Does.Not.StartWith("길 막기"));
        }
        #endregion

        #region OneDragsAtATime - 나무 위에 거미가 둘이어도 하나만 덮침
        [Test]
        public void OneDragsAtATime()
        {
            EnemyController first = PerchedSpider();
            // 같은 나무 위의 다른 거미, 그 밑에 온 둘
            EnemyController second = SpawnPortal("GiantSpider", Vector3.right);
            RunUntil(second, Perched, 3f);
            AddPerson(Vector3.left);
            _person.transform.position = Vector3.right;
            Run(1.5f);
            Assert.That(new[] { first, second }.Count(spider => spider.DebugDoing.StartsWith("끌고 가기", StringComparison.Ordinal)), Is.EqualTo(1));
        }
        #endregion

        #region ShakenWebCallsTheSpider - 굴 안의 거미줄이 흔들리면 멀리 있는 거미도, 굴 밖이면 15m 안의 거미만 (나무에서 내려와서) 몰려감
        [TestCase(-34f, true)]
        [TestCase(14f, true)]
        [TestCase(16f, false)]
        public void ShakenWebCallsTheSpider(float z, bool comes)
        {
            EnemyController spider = PerchedSpider();
            _field.ReportWebShaken(Vector3.forward * z);
            Run(Notice);
            Assert.That(spider.DebugDoing.StartsWith("몰려가기", StringComparison.Ordinal), Is.EqualTo(comes));
            Run(1.5f);
            Assert.That(spider.IsAloft, Is.EqualTo(!comes));
        }
        #endregion

        #region WebTakesFiveSecondsToTearOff - 가만히 있으면 안 풀리고 아무도 안 노림. 스스로 풀면 드러나고 5초에 풀림. 적에게 물리면 처음부터
        [Test]
        public void WebTakesFiveSecondsToTearOff()
        {
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.forward * 60f, 1);
            CocoonController cocoon = WrapPerson();
            Run(6f);
            Assert.That(_person.IsHeld, Is.True);
            Assert.That(_person.Cover, Is.EqualTo(FieldCover.Inside));
            cocoon.Struggle(true);
            Run(4f);
            Assert.That(_person.Cover, Is.EqualTo(FieldCover.Open));
            _person.TakeDamage(1f, wolf.Unit);
            Assert.That(cocoon.IsStruggling, Is.False);
            Run(Frame);
            cocoon.Struggle(true);
            Run(4.8f);
            Assert.That(_person.IsWebbed, Is.True);
            Run(0.3f);
            Assert.That(_person.IsWebbed, Is.False);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(_person.Cover, Is.EqualTo(FieldCover.Open));
        }
        #endregion

        #region HelperTearsOffTheWeb - 다른 사람이 5초에 풀어 줌. 그 사람이 움직이면 끊기고, 맞는 것으로는 안 끊김
        [Test]
        public void HelperTearsOffTheWeb()
        {
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.forward * 60f, 1);
            CocoonController cocoon = WrapPerson();
            // 풀어 주는 모험가
            FieldUnitController helper = AddPerson(Vector3.right * 1.5f);
            cocoon.Help(helper);
            Run(3f);
            helper.transform.position += Vector3.right * 0.8f;
            Run(3f);
            Assert.That(_person.IsWebbed, Is.True);
            cocoon.Help(helper);
            Run(3f);
            helper.TakeDamage(5f, wolf.Unit);
            _person.TakeDamage(5f, wolf.Unit);
            Run(2.2f);
            Assert.That(_person.IsWebbed, Is.False);
        }
        #endregion

        #region FireBurnsTheWeb - 불 주문이 2m 안에 떨어지면 감긴 거미줄이 바로 타고 화상을 입음. 멀거나 다른 원소면 그대로
        [TestCase(1.5f, SpellElement.Fire, true)]
        [TestCase(3f, SpellElement.Fire, false)]
        [TestCase(0.5f, SpellElement.Electric, false)]
        public void FireBurnsTheWeb(float distance, SpellElement element, bool freed)
        {
            WrapPerson();
            _field.ReportSpellLanded(Vector3.right * distance, element);
            Assert.That(_person.IsWebbed, Is.EqualTo(!freed));
            Assert.That(_person.IsHeld, Is.EqualTo(!freed));
            Assert.That(_person.HasStatus(FieldStatus.Burn), Is.EqualTo(freed));
        }
        #endregion

        #region FallingInTheWebTakesItOff - 감긴 채 쓰러지면 거미줄이 풀리고, 다시 감을 수 있음
        [Test]
        public void FallingInTheWebTakesItOff()
        {
            WrapPerson();
            _person.TakeDamage(float.MaxValue, null);
            Assert.That(_person.IsWebbed, Is.False);
            Assert.That(_person.IsHeld, Is.False);
            _person.Init(PersonHp);
            CocoonController cocoon = WrapPerson();
            Assert.That(_person.IsWebbed, Is.True);
            Assert.That(cocoon.SecondsLeft, Is.EqualTo(5));
        }
        #endregion

        #region FloorWebSlowsAndTells - 거미줄 안이면 0.6배로 느려지고, 들어설 때마다 한 번 흔들림. 불 주문에 타면 없어지고 흔들린 것으로 안 침
        [Test]
        public void FloorWebSlowsAndTells()
        {
            WebController web = SpawnWeb(0f);
            // 흔들린 수
            int shaken = 0;
            _field.WebShaken += _ => shaken++;
            Step(web, 1f);
            Assert.That(shaken, Is.EqualTo(1));
            Assert.That(_person.MoveScale, Is.EqualTo(0.6f).Within(0.001f));
            _person.transform.position = Vector3.right * 5f;
            Step(web, 0.5f);
            _person.transform.position = Vector3.zero;
            Step(web, 0.5f);
            Assert.That(shaken, Is.EqualTo(2));
            _field.ReportSpellLanded(Vector3.right, SpellElement.Fire);
            Assert.That(web.IsWoven, Is.False);
            Assert.That(shaken, Is.EqualTo(2));
        }
        #endregion

        #region FloorWebSometimesRoots - 거미줄에 들어섰을 때 발이 묶일 수 있음 (확률이 1이면 늘, 0이면 안 묶임)
        [TestCase(1f, true)]
        [TestCase(0f, false)]
        public void FloorWebSometimesRoots(float chance, bool rooted)
        {
            Step(SpawnWeb(chance), 0.5f);
            Assert.That(_person.HasStatus(FieldStatus.Root), Is.EqualTo(rooted));
        }
        #endregion

        #region HungWebIsTouchedAlongItsLength - 나무 사이에 세로로 건 거미줄(길이 7m)은 끝에서 끝까지 어디든 바짝 다가가면 건드린 것이고, 조금만 떨어지면 아님
        /// <param name="x">거미줄을 따라간 자리 (m)</param>
        /// <param name="z">거미줄에서 떨어진 거리 (m)</param>
        /// <param name="touched">건드린 것인지</param>
        [TestCase(0f, 0.6f, true)]
        [TestCase(3.4f, -0.6f, true)]
        [TestCase(0f, 1.2f, false)]
        [TestCase(4.6f, 0f, false)]
        public void HungWebIsTouchedAlongItsLength(float x, float z, bool touched)
        {
            WebController web = SpawnWeb(0f, 3.5f);
            // 흔들린 수
            int shaken = 0;
            _field.WebShaken += _ => shaken++;
            _person.transform.position = new Vector3(x, 0f, z);
            Step(web, 1f);
            Assert.That(shaken, Is.EqualTo(touched ? 1 : 0));
            Assert.That(_person.MoveScale, Is.EqualTo(touched ? 0.6f : 1f).Within(0.001f));
        }
        #endregion

        #region OnlyBitersKeepItTied - 둘레에 사람을 때리는 적이 있어야 묶인 사람이 가만히 버팀. 사슴은 안 셈. 거미가 사는 굴 안에서는 안 보여도 있는 것으로 침
        [Test]
        public void OnlyBitersKeepItTied()
        {
            PerchedSpider();
            Kill(_enemies[0]);
            SpawnPortal("Deer", DenTie + Vector3.right * 3f);
            Assert.That(_field.HasEnemyNear(DenTie), Is.False);
            _field.IsLivedIn = _ => true;
            Assert.That(_field.HasEnemyNear(DenTie), Is.True);
            Assert.That(_field.HasEnemyNear(Vector3.forward * 40f), Is.False);
            _field.IsLivedIn = _ => false;
            Spawn(Prefabs + "Wolf", Data + "Wolf", DenTie + Vector3.left * 5f, 2);
            Assert.That(_field.HasEnemyNear(DenTie), Is.True);
        }
        #endregion

        #region PerchedSpider - 굴과 원점의 나무를 만들고, 그 나무 위에서 기다리는 거미. 사람은 20m 앞에 서 있음
        EnemyController PerchedSpider()
        {
            AddFloor();
            _person.transform.position = Vector3.forward * 20f;
            // 굴, 어귀, 묶는 자리
            DenView den = new GameObject("Den").AddComponent<DenView>();
            _extras.Add(den.gameObject);
            den.transform.position = DenCenter;
            Transform mouth = new GameObject("Mouth").transform;
            mouth.SetParent(den.transform, false);
            mouth.localPosition = Vector3.forward * 10f;
            Transform tie = new GameObject("Tie").transform;
            tie.SetParent(den.transform, false);
            tie.position = DenTie;
            SerializedObject data = new(den);
            data.FindProperty("_mouth").objectReferenceValue = mouth;
            data.FindProperty("_ties").arraySize = 1;
            data.FindProperty("_ties").GetArrayElementAtIndex(0).objectReferenceValue = tie;
            data.ApplyModifiedPropertiesWithoutUndo();
            _field.RegisterDen(den);
            // 거미가 올라갈 나무
            TreeView tree = new GameObject("Tree").AddComponent<TreeView>();
            _extras.Add(tree.gameObject);
            _field.RegisterTree(tree);
            EnemyController spider = SpawnPortal("GiantSpider", Vector3.zero);
            RunUntil(spider, Perched, 3f);
            return spider;
        }
        #endregion

        #region HaulingSpider - 사람을 감아서 막 끌고 가기 시작한 거미
        EnemyController HaulingSpider()
        {
            EnemyController spider = PerchedSpider();
            _person.transform.position = Vector3.right;
            RunUntil(spider, "끌고 가기 · 굴로 끌고 가기", 3f);
            return spider;
        }
        #endregion

        #region WrapPerson - 사람을 거미줄로 감음 (잡은 몬스터 없이)
        CocoonController WrapPerson()
        {
            _person.Wrap(AssetDatabase.LoadAssetAtPath<CocoonController>("Assets/Prefabs/World/Cocoon.prefab"), _field);
            return _person.Cocoon;
        }
        #endregion

        #region SpawnWeb - 원점에 친 바닥 거미줄. 절반 길이를 주면 x축을 따라 세로로 건 것
        /// <param name="rootChance">발이 묶이는 확률</param>
        /// <param name="halfLength">세로로 건 거미줄의 절반 길이 (m)</param>
        /// <param name="tree">매단 나무 (없으면 null)</param>
        WebController SpawnWeb(float rootChance, float halfLength = 0f, GroveTreeController tree = null)
        {
            WebController web = Object.Instantiate(AssetDatabase.LoadAssetAtPath<WebController>("Assets/Prefabs/World/Web.prefab"));
            _extras.Add(web.gameObject);
            SerializedObject data = new(web);
            data.FindProperty("_rootChance").floatValue = rootChance;
            if (halfLength > 0f) data.FindProperty("_radius").floatValue = 0.3f;
            data.FindProperty("_halfLength").floatValue = halfLength;
            data.FindProperty("_tree").objectReferenceValue = tree;
            data.ApplyModifiedPropertiesWithoutUndo();
            web.Init(_field);
            return web;
        }
        #endregion

        #region Step - 바닥 거미줄을 그 시간만큼 돌림
        /// <param name="web">바닥 거미줄</param>
        /// <param name="seconds">시간 (초)</param>
        static void Step(WebController web, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Frame); i++) web.DebugStep(Frame);
        }
        #endregion
    }
}
