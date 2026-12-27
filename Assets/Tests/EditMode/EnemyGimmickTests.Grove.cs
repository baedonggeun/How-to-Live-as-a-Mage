using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    // 드라이어드 숲 (시험용 평지에 놓인 그 숲으로): 해치기 전에는 안 덤빔, 숲 닫기와 가시덤불, 트렌트 깨어나기·내리치기·나무로 돌아가기, 드라이어드가 나무에 숨어 쏘고 옮기고 떨어지기
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>숲의 몬스터가 하는 일</summary>
        const string Dwelling = "나무에 숨어 쏘기 · 깃들어 있기";
        const string Aiming = "나무에 숨어 쏘기 · 겨누기";
        const string Moving = "나무에 숨어 쏘기 · 다른 나무로 옮기기";
        const string Closing = "숲 닫기 · 두 팔 들기";
        const string Patrolling = "숲 지키기 · 숲 둘레 돌기";

        /// <summary>숲 밖 멀리</summary>
        static readonly Vector3 FarAway = Vector3.right * 40f;

        /// <summary>시험용 평지에 놓인 그 숲 (가운데가 원점. 안 만들었으면 null)</summary>
        GroveController _grove;

        #region GroveLeavesPassersAlone - 아무도 안 해친 숲: 트렌트 바로 옆을 지나가도, 꽃이 핀 나무 밑에 서 있어도 안 덤비고, 모험가도 그 둘을 상대하지 않음
        [Test]
        public void GroveLeavesPassersAlone()
        {
            MakeGrove();
            EnemyController treant = SpawnPortal("Treant", Vector3.forward * 9.8f);
            EnemyController dryad = DwellingDryad();
            _person.transform.position = Vector3.forward * 8f;
            Run(3f);
            _person.transform.position = Blooming().transform.position + Vector3.right;
            Run(3f);
            Assert.That(treant.DebugDoing, Is.EqualTo(Patrolling));
            Assert.That(dryad.DebugDoing, Is.EqualTo(Dwelling));
            Assert.That(_field.InCombat, Is.False);
            Assert.That(_field.Nearest(FieldTeam.Enemy, Vector3.zero, 50f), Is.Null);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region OnlyFireOnATreeHarmsTheGrove - 나무에 불 주문이 맞아야 타고 싸움이 시작됨. 다른 원소거나 나무에서 멀면 아무 일 없음
        /// <param name="gap">나무 줄기에서 떨어진 거리 (m)</param>
        /// <param name="element">주문 원소</param>
        /// <param name="burns">타는지</param>
        [TestCase(1.2f, SpellElement.Fire, true)]
        [TestCase(1.8f, SpellElement.Fire, false)]
        [TestCase(0.5f, SpellElement.Electric, false)]
        public void OnlyFireOnATreeHarmsTheGrove(float gap, SpellElement element, bool burns)
        {
            MakeGrove();
            EnemyController treant = SpawnPortal("Treant", Vector3.forward * 9.8f);
            Run(Notice);
            // 맞힐 나무
            GroveTreeController tree = Trees()[0];
            _field.ReportSpellLanded(tree.transform.position + tree.transform.position.normalized * gap, element);
            Run(Notice);
            Assert.That(tree.IsBurnt, Is.EqualTo(burns));
            Assert.That(_grove.IsHarmed, Is.EqualTo(burns));
            Assert.That(treant.DebugDoing, Is.EqualTo(burns ? "기본 행동 · 쫓기" : Patrolling));
            Assert.That(_field.InCombat, Is.EqualTo(burns));
        }
        #endregion

        #region HittingATreantHarmsTheGrove - 트렌트를 때려도 숲을 해친 것이 되어 숲 전체가 덤빔
        [Test]
        public void HittingATreantHarmsTheGrove()
        {
            MakeGrove();
            EnemyController treant = SpawnPortal("Treant", Vector3.forward * 9.8f);
            EnemyController dryad = DwellingDryad();
            treant.Unit.TakeDamage(1f, _person);
            Assert.That(_grove.IsHarmed, Is.True);
            RunUntil(dryad, Closing, 1.5f);
            Assert.That(treant.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
        }
        #endregion

        #region LaterBurntTreesWakeTreants - 첫 나무가 타면 싸움만 시작되고, 싸우는 동안 한 그루가 더 탈 때마다 가까운 나무 하나가 트렌트로 깨서 덤빔
        [Test]
        public void LaterBurntTreesWakeTreants()
        {
            MakeGrove();
            Burn(Trees()[0]);
            Assert.That(_enemies, Is.Empty);
            Burn(Trees()[1]);
            Burn(Trees()[2]);
            Assert.That(_enemies.Count, Is.EqualTo(2));
            // 자리를 비운 나무
            List<GroveTreeController> gone = Trees().Where(tree => !tree.gameObject.activeSelf).ToList();
            Assert.That(gone.Select(tree => tree.transform.position), Is.EquivalentTo(_enemies.Select(treant => treant.transform.position)));
            Run(Notice);
            Assert.That(Doings(), Is.All.EqualTo("기본 행동 · 쫓기"));
        }
        #endregion

        #region BurningAHungWebHarmsTheGrove - 나무에 건 거미줄이 타면 매단 나무도 타고 숲을 해친 것이 됨. 비에 끊기는 것으로는 아무 일 없음
        [Test]
        public void BurningAHungWebHarmsTheGrove()
        {
            MakeGrove();
            // 매단 나무, 거기서 숲 가운데 쪽으로 건 거미줄
            GroveTreeController tree = Trees().Single(tree => tree.name == "Edge 1");
            WebController web = SpawnWeb(0f, 3.5f, tree);
            web.transform.position = tree.transform.position * 0.7f;
            web.Cut();
            Assert.That(tree.IsStanding, Is.True);
            Assert.That(_grove.IsHarmed, Is.False);
            web.Weave();
            _field.ReportSpellLanded(web.transform.position + web.transform.right * 3f + Vector3.forward, SpellElement.Fire);
            Assert.That(web.IsWoven, Is.False);
            Assert.That(tree.IsStanding, Is.False);
            Assert.That(Trees().Count(other => !other.IsStanding), Is.EqualTo(1));
            Assert.That(_grove.IsHarmed, Is.True);
        }
        #endregion

        #region HungWebCatchesFireNearby - 던진 불 주문이 걸린 거미줄에 조금 못 미쳐 떨어져도 탐. 더 멀면 그대로
        /// <param name="gap">거미줄에서 떨어진 거리 (m)</param>
        /// <param name="burnt">타는지</param>
        [TestCase(1.7f, true)]
        [TestCase(2.4f, false)]
        public void HungWebCatchesFireNearby(float gap, bool burnt)
        {
            WebController web = SpawnWeb(0f, 3.5f);
            _field.ReportSpellLanded(web.transform.position + web.transform.right * 3f + web.transform.forward * gap, SpellElement.Fire);
            Assert.That(web.IsWoven, Is.EqualTo(!burnt));
        }
        #endregion

        #region WebsBurnWithTheirTree - 나무가 타면 거기 건 거미줄이 다 같이 탐. 다른 나무에 건 것은 그대로
        [Test]
        public void WebsBurnWithTheirTree()
        {
            MakeGrove();
            // 한 나무에 건 둘과 다른 나무에 건 하나
            GroveTreeController tree = Trees().Single(tree => tree.name == "Edge 1");
            WebController[] webs = { SpawnWeb(0f, 3.5f, tree), SpawnWeb(0f, 3.5f, tree), SpawnWeb(0f, 3.5f, Trees().Single(tree => tree.name == "Edge 7")) };
            tree.Burn();
            Assert.That(webs.Select(web => web.IsWoven), Is.EqualTo(new[] { false, false, true }));
        }
        #endregion

        #region UnguardedTreesWakeTreantsAtOnce - 지키는 몬스터가 안 사는 곳(숲의 거미굴)이면 첫 나무가 탈 때부터 트렌트가 깸. 숲이 아닌 곳이면 몇 그루가 타도 타기만 함
        /// <param name="inGrove">숲인지 (트렌트가 깨는 곳)</param>
        /// <param name="awake">두 그루가 탄 다음 깬 트렌트 수</param>
        [TestCase(true, 2)]
        [TestCase(false, 0)]
        public void UnguardedTreesWakeTreantsAtOnce(bool inGrove, int awake)
        {
            MakeGrove();
            SerializedObject data = new(_grove);
            data.FindProperty("_unguarded").boolValue = true;
            if (!inGrove) data.FindProperty("_treantPrefab").objectReferenceValue = null;
            data.ApplyModifiedPropertiesWithoutUndo();
            Burn(Trees()[0]);
            Assert.That(_enemies.Count, Is.EqualTo(awake / 2));
            Burn(Trees()[1]);
            Assert.That(_enemies.Count, Is.EqualTo(awake));
            Assert.That(Trees().Count(tree => !tree.IsStanding), Is.EqualTo(2 + awake));
        }
        #endregion

        #region TreantSlamHitsEveryoneAround - 트렌트: 1초 팔을 들었다가 둘레 사람을 다 때림(30). 그사이 물러난 사람은 안 맞고, 2.5초 동안 못 움직임
        [Test]
        public void TreantSlamHitsEveryoneAround()
        {
            EnemyController treant = SpawnPortal("Treant", Vector3.zero);
            _person.transform.position = Vector3.forward * 2f;
            // 등 뒤에 선 모험가, 옆에 있다가 물러나는 모험가
            FieldUnitController behind = AddPerson(Vector3.back * 2f);
            FieldUnitController leaving = AddPerson(Vector3.left * 2f);
            treant.Unit.TakeDamage(1f, _person);
            RunUntil(treant, "후려치기 · 치켜들기", Notice);
            Run(0.5f);
            leaving.transform.position = Vector3.left * 4.5f;
            Run(0.4f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            RunUntil(treant, "후려치기 · 후딜", 0.5f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - 30f));
            Assert.That(behind.Hp, Is.EqualTo(PersonHp - 30f));
            Assert.That(leaving.Hp, Is.EqualTo(PersonHp));
            Run(2.3f);
            Assert.That(treant.DebugDoing, Is.EqualTo("후려치기 · 후딜"));
            RunUntil(treant, "후려치기 · 치켜들기", 0.6f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - 30f));
        }
        #endregion

        #region LeavingTheGroveEndsTheFight - 숲을 벗어난 지 5초면 싸움이 끝남: 덤불이 지고, 숲에 살던 트렌트는 다시 돌고, 나무에서 깬 트렌트는 나무로 돌아감. 탄 나무는 그대로
        [Test]
        public void LeavingTheGroveEndsTheFight()
        {
            MakeGrove();
            EnemyController treant = SpawnPortal("Treant", Vector3.forward * 9.8f);
            EnemyController dryad = DwellingDryad();
            Burn(Trees()[0]);
            Burn(Trees()[1]);
            EnemyController woken = _enemies[2];
            RunUntil(dryad, Closing, 1.5f);
            Run(2.5f);
            Assert.That(Brambles().All(bramble => bramble.IsUp), Is.True);
            _person.transform.position = FarAway;
            Run(4.5f);
            Assert.That(_grove.IsHarmed, Is.True);
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            Run(2f);
            Assert.That(_grove.IsHarmed, Is.False);
            Assert.That(_field.InCombat, Is.False);
            Assert.That(treant.DebugDoing, Is.EqualTo(Patrolling));
            Assert.That(_field.DebugEnemies, Is.SupersetOf(new[] { treant, dryad }));
            Assert.That(_field.DebugEnemies, Has.No.Member(woken));
            Assert.That(Trees().All(tree => tree.gameObject.activeSelf), Is.True);
            Assert.That(Trees().Count(tree => tree.IsBurnt), Is.EqualTo(2));
            Assert.That(Brambles().Any(bramble => bramble.gameObject.activeSelf), Is.False);
        }
        #endregion

        #region FallenDwellersEndTheFight - 숲을 지키는 몬스터가 다 쓰러지면 사람이 안에 있어도 덤불이 짐
        [Test]
        public void FallenDwellersEndTheFight()
        {
            MakeGrove();
            EnemyController dryad = DwellingDryad();
            Burn(Trees()[0]);
            RunUntil(dryad, Aiming, 6f);
            Assert.That(Brambles().All(bramble => bramble.IsUp), Is.True);
            Kill(dryad);
            Run(1.2f);
            Assert.That(_grove.IsHarmed, Is.False);
            Assert.That(Brambles().Any(bramble => bramble.gameObject.activeSelf), Is.False);
        }
        #endregion

        #region DryadClosesTheGroveOnce - 드라이어드: 나무에서 내려와(이때는 맞음) 1초 팔을 들고 나무 사이마다 덤불을 솟게 함. 덤불이 뚫려도 이번 싸움에서는 다시 안 닫음
        [Test]
        public void DryadClosesTheGroveOnce()
        {
            MakeGrove();
            EnemyController dryad = DwellingDryad();
            Burn(Trees()[0]);
            RunUntil(dryad, Closing, 1.5f);
            Assert.That(dryad.transform.position.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(_field.Nearest(FieldTeam.Enemy, Vector3.zero, 50f), Is.EqualTo(dryad.Unit));
            Assert.That(_grove.IsClosed, Is.False);
            Run(1.2f);
            Assert.That(_grove.IsClosed, Is.True);
            Run(1f);
            // 길을 막는 덤불 수
            Assert.That(Brambles().Count(bramble => bramble.GetComponent<Collider>().enabled && bramble.GetComponent<NavMeshObstacle>().enabled), Is.EqualTo(12));
            _field.ReportSpellLanded(Brambles()[3].transform.position, SpellElement.Fire);
            Run(8f);
            Assert.That(Brambles().Select(bramble => bramble.IsUp), Is.EqualTo(Enumerable.Range(0, 12).Select(i => i != 3)));
        }
        #endregion

        #region DryadClosesOnlyWithSomeoneInside - 숲 밖에서 나무를 태우면 안 닫고 나무에 숨은 채로 싸우다가, 누가 안으로 들어오면 그때 닫음 (밖에 있는데 닫으면 트렌트만 갇힘)
        [Test]
        public void DryadClosesOnlyWithSomeoneInside()
        {
            MakeGrove();
            EnemyController dryad = DwellingDryad();
            _person.transform.position = Vector3.back * 16f;
            Burn(Trees()[0]);
            Run(4f);
            Assert.That(_grove.IsHarmed, Is.True);
            Assert.That(_grove.IsClosed, Is.False);
            Assert.That(dryad.Unit.Cover, Is.EqualTo(FieldCover.Inside));
            _person.transform.position = Vector3.back * 10f;
            RunUntil(dryad, Closing, 1f);
            Run(1.2f);
            Assert.That(_grove.IsClosed, Is.True);
        }
        #endregion

        #region BrambleWearsDown - 가시덤불: 불 주문이면 한 번에, 다른 주문이면 세 번에 뚫림. 1m 넘게 빗나가면 그대로
        /// <param name="element">주문 원소</param>
        /// <param name="gap">덤불 옆면에서 떨어진 거리 (m)</param>
        /// <param name="hits">뚫릴 때까지 맞는 수 (안 뚫리면 0)</param>
        [TestCase(SpellElement.Fire, 0.8f, 1)]
        [TestCase(SpellElement.Water, 0.8f, 3)]
        [TestCase(SpellElement.None, 0f, 3)]
        [TestCase(SpellElement.Fire, 1.2f, 0)]
        public void BrambleWearsDown(SpellElement element, float gap, int hits)
        {
            MakeGrove();
            BrambleController bramble = RaisedBramble();
            // 덤불 옆면에서 그만큼 떨어진 곳 (숲 안쪽)
            Vector3 at = bramble.transform.position + bramble.transform.right * 2f - bramble.transform.forward * (0.6f + gap);
            for (int i = 1; i <= 4; i++)
            {
                _field.ReportSpellLanded(at, element);
                Assert.That(bramble.IsUp, Is.EqualTo(hits == 0 || i < hits), $"{i}번째");
            }
            Assert.That(bramble.GetComponent<Collider>().enabled, Is.EqualTo(hits == 0));
        }
        #endregion

        #region RisingBramblePushesPeopleOut - 덤불이 솟는 자리에 선 사람은 서 있는 쪽으로 밀려나고, 비켜 있는 사람은 그대로
        [Test]
        public void RisingBramblePushesPeopleOut()
        {
            MakeGrove();
            BrambleController bramble = Brambles()[0];
            // 덤불 자리의 조금 바깥쪽에 선 사람과, 안쪽으로 비켜 선 모험가
            _person.transform.position = bramble.transform.position + bramble.transform.right * 2f + bramble.transform.forward * 0.2f;
            FieldUnitController aside = AddPerson(bramble.transform.position - bramble.transform.forward * 1.5f);
            Vector3 pushed = Vector3.zero;
            _person.Pushed += offset => pushed += offset;
            aside.Pushed += _ => Assert.Fail("비켜 있는 사람이 밀림");
            _grove.Close();
            Run(0.5f);
            Assert.That(pushed, Is.EqualTo(Vector3.zero));
            Run(0.4f);
            Assert.That(Vector3.Dot(pushed, bramble.transform.forward), Is.EqualTo(0.9f).Within(0.05f));
            Assert.That(bramble.DistanceTo(_person.transform.position + pushed), Is.GreaterThan(_person.Radius));
            Assert.That(bramble.GetComponent<Collider>().enabled, Is.True);
        }
        #endregion

        #region DryadShootsThenMoves - 드라이어드: 나무에 숨어 0.7초 겨누고(꽃이 부풂) 가시를 하나 쏜 다음 1초 숨을 고르고 다른 나무로 옮김
        [Test]
        public void DryadShootsThenMoves()
        {
            EnemyController dryad = FightingDryad();
            RunUntil(dryad, Aiming, 8f);
            // 쏘는 나무
            GroveTreeController tree = Blooming();
            Assert.That(dryad.Unit.Cover, Is.EqualTo(FieldCover.Inside));
            Assert.That(Vector3.Distance(dryad.transform.position, tree.transform.position + Vector3.up * 2.2f), Is.LessThan(0.05f));
            Run(0.6f);
            Assert.That(Shots(), Is.Empty);
            Run(0.15f);
            Assert.That(Shots().Length, Is.EqualTo(1));
            Run(0.8f);
            Assert.That(dryad.DebugDoing, Is.EqualTo("나무에 숨어 쏘기 · 숨 고르기"));
            RunUntil(dryad, Moving, 0.4f);
            Assert.That(tree.IsBlooming, Is.False);
            Assert.That(tree.IsFree, Is.True);
            RunUntil(dryad, Aiming, 4f);
            Assert.That(Blooming(), Is.Not.EqualTo(tree));
        }
        #endregion

        #region ThornsHitWhoStandsStill - 가시(12)는 가만히 선 사람은 거의 맞고, 걷거나 뛰는 사람은 안 맞음
        /// <param name="speed">옆으로 움직이는 빠르기 (m/s)</param>
        /// <param name="least">20발 가운데 맞는 수 (적어도)</param>
        /// <param name="most">20발 가운데 맞는 수 (많아도)</param>
        [TestCase(0f, 16, 20)]
        [TestCase(WalkSpeed, 0, 1)]
        [TestCase(8.2f, 0, 0)]
        public void ThornsHitWhoStandsStill(float speed, int least, int most)
        {
            AddBody(_person);
            EnemyController dryad = FightingDryad();
            for (int i = 0; i < 20; i++)
            {
                RunUntil(dryad, Aiming, 8f);
                RunUntil(dryad, "나무에 숨어 쏘기 · 숨 고르기", 1f);
                Assert.That(Shots().Length, Is.EqualTo(1));
                // 나무에서 본 옆쪽
                Vector3 side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(_person.transform.position - dryad.transform.position, Vector3.up)).normalized;
                Fly(side * speed);
                ClearShots();
                _person.transform.position = Vector3.zero;
            }
            Assert.That(Mathf.RoundToInt((PersonHp - _person.Hp) / 12f), Is.InRange(least, most));
        }
        #endregion

        #region SpellOnTheBloomingTreeDropsTheDryad - 꽃이 핀 나무를 주문으로 맞히면(원소는 상관없음) 드라이어드가 떨어져 5초 동안 누워 있음 (줄기를 보며 떨어져서 줄기 바깥쪽으로 누움). 칼도 주문도 맞는 몸이 됨
        /// <param name="element">주문 원소</param>
        [TestCase(SpellElement.Electric)]
        [TestCase(SpellElement.None)]
        [TestCase(SpellElement.Fire)]
        public void SpellOnTheBloomingTreeDropsTheDryad(SpellElement element)
        {
            EnemyController dryad = FightingDryad();
            RunUntil(dryad, Aiming, 8f);
            GroveTreeController tree = Blooming();
            _field.ReportSpellLanded(tree.transform.position + Vector3.right, element);
            RunUntil(dryad, "경직 · 떨어지기", 0.1f);
            Assert.That(tree.IsBlooming, Is.False);
            Assert.That(tree.IsBurnt, Is.EqualTo(element == SpellElement.Fire));
            Assert.That(_field.Nearest(FieldTeam.Enemy, tree.transform.position, 3f), Is.EqualTo(dryad.Unit));
            RunUntil(dryad, "경직 · 누워 있기", 1f);
            Assert.That(dryad.transform.position.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(Vector3.Angle(dryad.transform.forward, tree.transform.position - dryad.transform.position), Is.LessThan(5f));
            Run(4.8f);
            Assert.That(dryad.DebugDoing, Is.EqualTo("경직 · 누워 있기"));
            RunUntil(dryad, Aiming, 8f);
            Assert.That(dryad.Unit.Cover, Is.EqualTo(FieldCover.Inside));
        }
        #endregion

        #region DryadHealsWhileHidden - 나무에 숨은 동안 1초에 체력의 2%씩 아묾. 땅에 있으면 안 아묾
        [Test]
        public void DryadHealsWhileHidden()
        {
            MakeGrove();
            EnemyController dryad = DwellingDryad();
            dryad.Unit.TakeDamage(60f, null);
            Run(10f);
            Assert.That(dryad.Unit.Hp, Is.EqualTo(84f).Within(0.2f));
            Run(20f);
            Assert.That(dryad.Unit.Hp, Is.EqualTo(dryad.Unit.MaxHp));
            _field.ReportSpellLanded(Blooming().transform.position, SpellElement.Electric);
            RunUntil(dryad, "경직 · 누워 있기", 1f);
            dryad.Unit.TakeDamage(60f, null);
            Run(4f);
            Assert.That(dryad.Unit.Hp, Is.EqualTo(60f).Within(0.01f));
        }
        #endregion

        #region DryadGoesHomeAfterTheFight - 겨누다가든 다른 나무로 옮기다가든 싸움이 끝나면 처음 깃들어 있던 나무로 돌아가 다시 가만히 있음
        /// <param name="doing">싸움이 끝날 때 하던 일</param>
        [TestCase(Aiming)]
        [TestCase(Moving)]
        public void DryadGoesHomeAfterTheFight(string doing)
        {
            EnemyController dryad = FightingDryad();
            GroveTreeController home = Trees().Single(tree => tree.name == "Middle 1");
            RunUntil(dryad, Aiming, 8f);
            while (Blooming() == home)
            {
                RunUntil(dryad, Moving, 3f);
                RunUntil(dryad, Aiming, 4f);
            }
            RunUntil(dryad, doing, 4f);
            _person.transform.position = FarAway;
            _grove.Regrow();
            RunUntil(dryad, Dwelling, 8f);
            Assert.That(Blooming(), Is.EqualTo(home));
            Assert.That(_field.InCombat, Is.False);
            Run(3f);
            Assert.That(dryad.DebugDoing, Is.EqualTo(Dwelling));
        }
        #endregion

        #region WithoutTreesTheDryadFightsBareHanded - 숨을 나무가 하나도 없으면 땅에서 그냥 덤빔(8)
        [Test]
        public void WithoutTreesTheDryadFightsBareHanded()
        {
            EnemyController dryad = FightingDryad();
            foreach (GroveTreeController tree in Trees()) Burn(tree);
            Assert.That(Trees().Any(tree => tree.IsStanding), Is.False);
            // 깨어난 트렌트는 빼고 봄
            foreach (EnemyController treant in _enemies.Where(enemy => enemy != dryad).ToList())
            {
                Assert.That(treant.name, Does.StartWith("Treant"));
                Kill(treant);
            }
            RunUntil(dryad, "기본 행동 · 쫓기", 12f);
            Assert.That(dryad.transform.position.y, Is.EqualTo(0f).Within(0.01f));
            _person.transform.position = dryad.transform.position + Vector3.forward;
            Run(0.5f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - 8f));
        }
        #endregion

        #region RegrowPutsTheGroveBack - 되돌리면 탄 나무와 자리를 비운 나무가 다 서고 싸움이 끝남. 깨어난 트렌트는 쓰러진 것까지 없어짐
        [Test]
        public void RegrowPutsTheGroveBack()
        {
            EnemyController dryad = FightingDryad();
            Burn(Trees()[1]);
            Burn(Trees()[2]);
            Kill(_enemies[1]);
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            _grove.Regrow();
            Assert.That(Trees().All(tree => tree.IsStanding), Is.True);
            Assert.That(_grove.IsHarmed, Is.False);
            Assert.That(_field.DebugEnemies, Is.EquivalentTo(new[] { dryad }));
            RunUntil(dryad, Dwelling, 8f);
        }
        #endregion

        #region GroveAllocatesNothingPerFrame - 숲을 돌고, 내리치고, 나무를 옮겨 다니는 동안 새로 할당하는 메모리가 없음 (가시가 나가는 프레임은 뺌)
        [Test]
        public void GroveAllocatesNothingPerFrame()
        {
            MakeGrove();
            EnemyController treant = SpawnPortal("Treant", Vector3.forward * 2f);
            // 사람의 사방을 가린 벽 (드라이어드가 못 쏘고 옮겨 다니기만 함)
            for (int i = 0; i < 4; i++)
            {
                Quaternion side = Quaternion.Euler(0f, 90f * i, 0f);
                Transform wall = AddRock(side * Vector3.forward);
                wall.rotation = side;
                wall.localScale = new Vector3(2.4f, 3f, 0.2f);
            }
            Physics.SyncTransforms();
            DwellingDryad();
            Run(3f);
            Assert.That(() => Run(3f), Is.Not.AllocatingGCMemory());
            treant.Unit.TakeDamage(1f, _person);
            Run(12f);
            Assert.That(() => Run(12f), Is.Not.AllocatingGCMemory());
            Assert.That(treant.DebugDoing, Does.StartWith("후려치기"));
            Assert.That(Shots(), Is.Empty);
        }
        #endregion

        #region MakeGrove - 바닥과, 시험용 평지에 놓인 그 숲을 원점에 놓음 (무리 번호 1). 깨어난 트렌트도 같이 돌림
        void MakeGrove()
        {
            AddFloor();
            _grove = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/TestGround.prefab").transform.Find("Grove").gameObject, Vector3.zero, Quaternion.identity).GetComponent<GroveController>();
            _extras.Add(_grove.gameObject);
            _grove.Init(_field, 1);
            _field.RegisterGrove(_grove);
            _field.EnemyRegistered += enemy =>
            {
                if (enemy.transform.parent == _grove.transform) _enemies.Add(enemy);
            };
            Physics.SyncTransforms();
        }
        #endregion

        #region FightingDryad - 숲 한가운데에 선 사람이 바깥쪽 나무 하나를 태워서 싸우기 시작한 드라이어드 (사는 나무는 Middle 1)
        EnemyController FightingDryad()
        {
            MakeGrove();
            EnemyController dryad = DwellingDryad();
            Burn(Trees().Single(tree => tree.name == "Edge 1"));
            RunUntil(dryad, Closing, 1.5f);
            return dryad;
        }
        #endregion

        #region DwellingDryad - 숲 안쪽 나무(Middle 1)에 깃들어 가만히 있는 드라이어드
        EnemyController DwellingDryad()
        {
            EnemyController dryad = SpawnPortal("Dryad", Trees().Single(tree => tree.name == "Middle 1").transform.position);
            RunUntil(dryad, Dwelling, 2f);
            return dryad;
        }
        #endregion

        #region RaisedBramble - 숲을 닫아서 다 솟은 가시덤불 하나
        BrambleController RaisedBramble()
        {
            _grove.Close();
            Run(1f);
            return Brambles()[0];
        }
        #endregion

        #region Burn - 그 나무에 불 주문을 떨어뜨림
        /// <param name="tree">태울 나무</param>
        void Burn(GroveTreeController tree) => _field.ReportSpellLanded(tree.transform.position, SpellElement.Fire);
        #endregion

        #region Trees - 숲의 나무 (자리를 비운 것도)
        GroveTreeController[] Trees() => _grove.GetComponentsInChildren<GroveTreeController>(true);
        #endregion

        #region Brambles - 숲의 가시덤불 (안 솟은 것도)
        BrambleController[] Brambles() => _grove.GetComponentsInChildren<BrambleController>(true);
        #endregion

        #region Blooming - 꽃이 핀 나무 (하나뿐이어야 함)
        GroveTreeController Blooming() => Trees().Single(tree => tree.IsBlooming);
        #endregion
    }
}
