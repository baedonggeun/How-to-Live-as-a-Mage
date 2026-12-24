using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 슬라임 퀸: 떨어져 나오기(체력 3/4·1/2·1/4), 불러 합치기(20초마다 셋까지, 지난 칸 위로는 못 되찾음), 삼킨 채로 싸우기(불과 얼음에는 뱉음), 뛰어올라 덮치기(그림자 진 자리). 불리면 퀸에게 가는 슬라임
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>퀸의 최대 체력</summary>
        const float QueenHp = 3000f;

        /// <summary>기본 슬라임의 최대 체력 (합치면 되찾는 체력)</summary>
        const float SlimeHp = 90f;

        /// <summary>퀸이 슬라임을 부르는 간격 (초)</summary>
        const float CallSeconds = 20f;

        /// <summary>퀸이 덮쳐서 주는 피해</summary>
        const float LeapDamage = 34f;

        /// <summary>그림자가 진 다음 덮치기까지 넉넉한 시간 (초. 움츠리기 1초 + 뛰기 0.8초 + 땅에 닿는 몇 프레임)</summary>
        const float LeapWait = 2.1f;

        /// <summary>퀸이 떠는 단계</summary>
        const string Shivering = "불러 합치기 · 부르르 떨기";

        /// <summary>퀸이 부른 슬라임을 기다리는 단계</summary>
        const string Gathering = "불러 합치기 · 불러들이기";

        /// <summary>슬라임이 퀸에게 가는 단계</summary>
        const string Joining = "퀸에게 가기 · 걷기";

        /// <summary>퀸이 그림자를 드리우고 움츠리는 단계</summary>
        const string Crouching = "뛰어올라 덮치기 · 움츠리기";

        /// <summary>퀸이 떠 있는 단계</summary>
        const string Leaping = "뛰어올라 덮치기 · 덮치기";

        /// <summary>퀸이 덮친 다음 퍼져 있는 단계</summary>
        const string LyingFlat = "뛰어올라 덮치기 · 납작하게 퍼지기";

        /// <summary>몸의 지금 쫓는 속도 (EditMode에서는 걷지 않아서 몸에 물음)</summary>
        static readonly PropertyInfo ChaseSpeed = typeof(EnemyController).GetProperty("Speed", BindingFlags.Instance | BindingFlags.NonPublic);

        #region QueenShedsAtEachQuarter - 체력이 3/4·1/2·1/4이 될 때마다 한 번, 0.6초 출렁인 다음 기본 슬라임 셋이 고르게 떨어져 나오고(같은 무리, 현장에 등록) 작아짐. 그다음에는 더 안 나옴
        [Test]
        public void QueenShedsAtEachQuarter()
        {
            _person.transform.position = Vector3.back * 60f;
            EnemyController queen = SpawnQueen(Vector3.zero);
            // 등록된 적의 수
            int registered = _field.DebugEnemies.Count;
            for (int quarter = 1; quarter <= 3; quarter++)
            {
                queen.Unit.TakeDamage(QueenHp * 0.25f - 1f, null);
                Run(Notice);
                Assert.That(queen.DebugDoing, Does.StartWith("기본 행동"));
                queen.Unit.TakeDamage(1f, null);
                RunUntil(queen, "떨어져 나오기 · 출렁이기", Notice);
                Run(0.5f);
                Assert.That(TakePieces(), Is.Empty);
                // 떨어져 나오기 바로 전의 몸 반지름
                float radius = queen.Unit.Radius;
                RunUntil(queen, "떨어져 나오기 · 작아지기", 0.15f);
                List<EnemyController> pieces = TakePieces();
                Assert.That(pieces.Count, Is.EqualTo(3));
                Assert.That(_field.DebugEnemies.Count, Is.EqualTo(registered + 3 * quarter));
                Assert.That(pieces.Select(piece => piece.Monster), Is.All.EqualTo(AssetDatabase.LoadAssetAtPath<MonsterSO>(Data + "Slime.asset")));
                Assert.That(pieces.Select(piece => piece.Pack), Is.All.EqualTo(queen.Pack));
                foreach (EnemyController piece in pieces) Assert.That(queen.FlatDistance(piece.transform.position), Is.EqualTo(radius + 1.2f).Within(0.01f));
                Assert.That(Vector3.Angle(pieces[0].transform.position, pieces[1].transform.position), Is.EqualTo(120f).Within(0.5f));
                Run(0.6f);
                Assert.That(queen.Unit.Radius, Is.EqualTo(1.5f * (1f - 0.15f * quarter)).Within(0.001f));
                Assert.That(queen.Unit.AimPoint.y, Is.EqualTo(1.8f * (1f - 0.15f * quarter)).Within(0.02f));
            }
            Run(3f);
            queen.Unit.TakeDamage(QueenHp * 0.2f, null);
            Run(2f);
            Assert.That(TakePieces(), Is.Empty);
        }
        #endregion

        #region QueenGetsFaster - 떨어뜨릴 때마다 쫓는 속도가 처음(3)의 1/5씩 빨라짐
        [Test]
        public void QueenGetsFaster()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 40f);
            for (int quarter = 0; quarter <= 3; quarter++)
            {
                if (quarter > 0) queen.Unit.TakeDamage(QueenHp * 0.25f - 1f, null);
                Run(2f);
                Assert.That((float)ChaseSpeed.GetValue(queen), Is.EqualTo(3f * (1f + 0.2f * quarter)).Within(0.001f));
                queen.Unit.TakeDamage(1f, null);
            }
        }
        #endregion

        #region OneBlowThroughTwoQuarters - 한 번에 두 칸을 지나면 이어서 두 번 떨어뜨림 (여섯)
        [Test]
        public void OneBlowThroughTwoQuarters()
        {
            _person.transform.position = Vector3.back * 60f;
            EnemyController queen = SpawnQueen(Vector3.zero);
            queen.Unit.TakeDamage(QueenHp * 0.55f, null);
            Run(3f);
            Assert.That(TakePieces().Count, Is.EqualTo(6));
            Assert.That(queen.Unit.Radius, Is.EqualTo(1.5f * 0.7f).Within(0.001f));
            Assert.That(queen.DebugDoing, Does.StartWith("기본 행동"));
        }
        #endregion

        #region FallenQueenShedsNothing - 출렁이는 동안 쓰러지면 아무것도 안 나옴
        [Test]
        public void FallenQueenShedsNothing()
        {
            _person.transform.position = Vector3.back * 60f;
            EnemyController queen = SpawnQueen(Vector3.zero);
            queen.Unit.TakeDamage(QueenHp * 0.25f, null);
            RunUntil(queen, "떨어져 나오기 · 출렁이기", Notice);
            Kill(queen);
            Run(2f);
            Assert.That(TakePieces(), Is.Empty);
        }
        #endregion

        #region CutQueenDoesNotSplit - 칼에 베여도 안 나뉘고 아무것도 안 떨어져 나옴
        [Test]
        public void CutQueenDoesNotSplit()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 5f);
            Run(Notice);
            for (int i = 0; i < 10; i++)
            {
                queen.Unit.TakeCut(20f, _person);
                Run(0.2f);
                Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            }
            Assert.That(TakePieces(), Is.Empty);
            Assert.That(queen.Unit.Cover, Is.EqualTo(FieldCover.Open));
        }
        #endregion

        #region QueenCallsThreeAndAbsorbs - 싸운 지 20초가 되면 1초 떨고 가까운 슬라임 셋을 부름. 닿은 것은 없어지며(쓰러진 것이 아님) 남은 체력만큼 되찾고, 다 합치면 끝. 다음은 20초 뒤
        [Test]
        public void QueenCallsThreeAndAbsorbs()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 5f);
            // 8~11m 떨어져 깔린 슬라임 넷 (저마다 다른 무리), 쓰러졌다고 알린 수
            List<EnemyController> slimes = Enumerable.Range(0, 4).Select(i => SlimeNear(queen, i * 90f, 8f + i)).ToList();
            int fell = 0;
            foreach (EnemyController slime in slimes) slime.Died += _ => fell++;
            Run(Notice);
            queen.Unit.TakeDamage(500f, null);
            Run(CallSeconds - 0.5f);
            Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            RunUntil(queen, Shivering, 1f);
            Run(0.9f);
            Assert.That(slimes.Select(slime => slime.DebugDoing), Is.All.EqualTo("숨어 있기 · 깔려 있기"));
            RunUntil(queen, Gathering, 0.15f);
            Run(Frame * 2f);
            Assert.That(slimes.Select(slime => slime.DebugDoing), Is.EqualTo(new[] { Joining, Joining, Joining, "숨어 있기 · 깔려 있기" }));
            Assert.That(slimes[0].Unit.Cover, Is.EqualTo(FieldCover.Open));
            slimes[0].transform.position = queen.transform.position + Vector3.right * 2.6f;
            Run(Frame);
            Assert.That(queen.Unit.Hp, Is.EqualTo(QueenHp - 500f));
            slimes[1].Unit.TakeDamage(40f, null);
            Absorb(queen, slimes[0]);
            Assert.That(queen.Unit.Hp, Is.EqualTo(QueenHp - 500f + SlimeHp));
            Absorb(queen, slimes[1]);
            Assert.That(queen.Unit.Hp, Is.EqualTo(QueenHp - 500f + SlimeHp * 2f - 40f));
            Assert.That(queen.DebugDoing, Is.EqualTo(Gathering));
            Absorb(queen, slimes[2]);
            Assert.That(queen.Unit.Hp, Is.EqualTo(QueenHp - 500f + SlimeHp * 3f - 40f));
            Assert.That((_field.DebugEnemies.Count, fell), Is.EqualTo((2, 0)));
            Run(Frame);
            Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            Run(CallSeconds - 3f);
            Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            RunUntil(queen, Shivering, 3f);
        }
        #endregion

        #region HealStopsAtThePassedQuarter - 합쳐도 이미 지난 칸(3/4) 위로는 체력을 못 되찾고, 되찾을 것이 없으면 안 부름
        [Test]
        public void HealStopsAtThePassedQuarter()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 5f);
            EnemyController slime = SlimeNear(queen, 90f, 8f);
            SlimeNear(queen, 270f, 9f);
            Run(Notice);
            queen.Unit.TakeDamage(QueenHp * 0.25f + 20f, null);
            Run(2f);
            // 떨어져 나온 것은 멀리 치워 둠
            foreach (EnemyController piece in TakePieces()) piece.transform.position = Vector3.right * 90f;
            RunUntil(queen, Gathering, CallSeconds + 2f);
            Absorb(queen, slime);
            Assert.That(queen.Unit.Hp, Is.EqualTo(QueenHp * 0.75f));
            Run(CallSeconds * 1.5f);
            Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            queen.Unit.TakeDamage(1f, null);
            RunUntil(queen, Shivering, Notice);
        }
        #endregion

        #region UnhurtQueenCallsNobody - 다치지 않았으면 슬라임이 둘레에 있어도 안 부름
        [Test]
        public void UnhurtQueenCallsNobody()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 5f);
            SlimeNear(queen, 90f, 8f);
            Run(CallSeconds + 5f);
            Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
        }
        #endregion

        #region WhoCannotMerge - 타거나 얼었거나 사람을 가둔 슬라임, 베여서 나뉜 작은 슬라임, 너무 먼 슬라임(22m 밖)은 안 부름. 그런 것뿐이면 떨지도 않음
        /// <param name="who">둘레에 있는 것</param>
        [TestCase("불에 탐")]
        [TestCase("얼어 있음")]
        [TestCase("사람을 가둠")]
        [TestCase("베여서 나뉨")]
        [TestCase("너무 멂")]
        public void WhoCannotMerge(string who)
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 5f);
            // 둘레의 슬라임
            EnemyController slime = SlimeNear(queen, 90f, who == "너무 멂" ? 24f : 12f);
            switch (who)
            {
                case "불에 탐": slime.Unit.ApplyStatus(FieldStatus.Burn, null); break;
                case "얼어 있음": slime.Unit.ApplyStatus(FieldStatus.Freeze, null); break;
                case "사람을 가둠":
                    FieldUnitController friend = AddPerson(slime.transform.position + Vector3.right);
                    RunUntil(slime, "삼키기 · 몸속에 가두기", 2f);
                    Assert.That(friend.IsHeld, Is.True);
                    break;
                case "베여서 나뉨":
                    slime.Unit.TakeCut(1f, null);
                    RunUntil(slime, "둘로 나뉘기 · 갈라진 채로 있기", 1f);
                    Assert.That(TakePieces().Count, Is.EqualTo(2));
                    break;
            }
            queen.Unit.TakeDamage(500f, null);
            for (int i = 0; i < 25; i++)
            {
                Run(1f);
                Assert.That(queen.DebugDoing, Does.Not.StartWith("불러 합치기"));
            }
            Assert.That(queen.Unit.Hp, Is.EqualTo(QueenHp - 500f));
        }
        #endregion

        #region StoppedOnTheWay - 퀸에게 가던 슬라임이 타거나 얼거나 베이거나 쓰러지면 더 안 가고, 올 것이 없어진 퀸은 바로 하던 싸움으로 돌아감 (체력은 그대로)
        /// <param name="how">가는 길에 당한 일</param>
        [TestCase("불")]
        [TestCase("얼음")]
        [TestCase("칼")]
        [TestCase("쓰러짐")]
        public void StoppedOnTheWay(string how)
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 5f);
            EnemyController slime = CalledSlime(queen);
            switch (how)
            {
                case "불": slime.Unit.TakeSpell(5f, FieldStatus.Burn, SpellElement.Fire, _person); break;
                case "얼음": slime.Unit.TakeSpell(5f, FieldStatus.Freeze, SpellElement.None, _person); break;
                case "칼": slime.Unit.TakeCut(5f, _person); break;
                default: Kill(slime); break;
            }
            // 칼에 베인 것은 다음 프레임부터 나뉨
            if (how == "칼") Run(Frame);
            slime.transform.position = queen.transform.position + Vector3.right * 2f;
            Run(Frame * 3f);
            Assert.That(slime.DebugDoing, Is.Not.EqualTo(Joining));
            Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            Assert.That(queen.Unit.Hp, Is.EqualTo(QueenHp - 500f));
            Assert.That(_field.DebugEnemies, Has.Member(slime));
        }
        #endregion

        #region CalledSlimeGoesBack - 퀸이 쓰러지거나 6초가 지나면 가던 슬라임은 하던 대로 돌아감 (깔려 있던 것은 그 자리에 다시 깔리고, 싸우던 것은 다시 쫓음)
        /// <param name="falls">퀸이 쓰러지는지 (아니면 6초를 기다림)</param>
        /// <param name="fighting">불리기 전에 싸우고 있었는지</param>
        [TestCase(true, false)]
        [TestCase(true, true)]
        [TestCase(false, false)]
        [TestCase(false, true)]
        public void CalledSlimeGoesBack(bool falls, bool fighting)
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 5f);
            EnemyController slime = CalledSlime(queen, fighting);
            Assert.That(slime.Target, Is.Null);
            if (falls)
            {
                Kill(queen);
                Run(Notice);
            }
            else
            {
                Run(5.7f);
                Assert.That((queen.DebugDoing, slime.DebugDoing), Is.EqualTo((Gathering, Joining)));
                Run(0.6f);
                Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            }
            Assert.That(slime.DebugDoing, Is.EqualTo(fighting ? "기본 행동 · 쫓기" : "숨어 있기 · 깔려 있기"));
            Assert.That(slime.Unit.IsAlive, Is.True);
        }
        #endregion

        #region QueenFightsOnWithSomeoneInside - 사람을 삼킨 채로 멀리 있는 다른 사람을 덮치고(삼켜진 사람은 안 맞음), 가까운 사람을 때리고, 슬라임을 부름. 둘째 사람은 안 삼킴
        [Test]
        public void QueenFightsOnWithSomeoneInside()
        {
            EnemyController queen = QueenSwallowsPerson();
            FieldUnitController friend = AddPerson(Vector3.forward * 14f);
            RunUntil(queen, Crouching, 1f);
            RunUntil(queen, LyingFlat, LeapWait);
            Assert.That(friend.Hp, Is.EqualTo(PersonHp - LeapDamage));
            Assert.That((_person.IsHeld, _person.Hp), Is.EqualTo((true, PersonHp)));
            Run(2.4f);
            // 때리기 전의 체력
            float before = friend.Hp;
            Run(6f);
            Assert.That(friend.IsHeld, Is.False);
            Assert.That(before - friend.Hp, Is.InRange(queen.Monster.Damage * 3f, queen.Monster.Damage * 4f));
            Assert.That(_person.IsHeld, Is.True);
            SlimeNear(queen, 90f, 8f);
            queen.Unit.TakeDamage(500f, null);
            RunUntil(queen, Shivering, CallSeconds);
            RunUntil(queen, Gathering, 1.2f);
            Assert.That(_person.IsHeld, Is.True);
        }
        #endregion

        #region LastPersonInside - 남은 사람이 몸속에 있는 하나뿐이면 싸움은 안 끝나고, 퀸은 그 사람을 못 때림 (1분에 1/10만 잃음)
        [Test]
        public void LastPersonInside()
        {
            EnemyController queen = QueenSwallowsPerson();
            Run(61f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp * 0.9f).Within(0.01f));
            Assert.That(_person.IsHeld, Is.True);
            Assert.That(_field.InCombat, Is.True);
            Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
        }
        #endregion

        #region QueenSpitsFireAndIce - 몸속에서 불이나 얼음 주문을 쓰면 싸우던 퀸도 바로 뱉고(그 사람도 같은 상태 이상) 1초 퍼짐. 물과 전기로는 안 뱉음
        /// <param name="element">주문 원소</param>
        /// <param name="status">주문의 상태 이상</param>
        /// <param name="spits">뱉는지</param>
        [TestCase(SpellElement.Fire, FieldStatus.Burn, true)]
        [TestCase(SpellElement.None, FieldStatus.Freeze, true)]
        [TestCase(SpellElement.Water, FieldStatus.None, false)]
        [TestCase(SpellElement.Electric, FieldStatus.Shock, false)]
        public void QueenSpitsFireAndIce(SpellElement element, FieldStatus status, bool spits)
        {
            EnemyController queen = QueenSwallowsPerson();
            queen.Unit.TakeSpell(5f, status, element, _person);
            Run(Frame * 2f);
            Assert.That(_person.IsHeld, Is.EqualTo(!spits));
            Assert.That(queen.DebugDoing, Is.EqualTo(spits ? "삼키기 · 퍼지기" : "기본 행동 · 쫓기"));
            if (!spits) return;
            Assert.That(_person.HasStatus(status), Is.True);
            Assert.That(_person.Cover, Is.EqualTo(FieldCover.Open));
            Assert.That(queen.FlatDistance(_person.transform.position), Is.GreaterThan(queen.Unit.Radius));
            Run(0.8f);
            Assert.That(queen.DebugDoing, Is.EqualTo("삼키기 · 퍼지기"));
            Run(5f);
            Assert.That(_person.IsHeld, Is.False);
        }
        #endregion

        #region SpitWhileCalling - 슬라임을 부르는 동안 불에 맞으면 바로 뱉되 부르기는 마저 하고, 그다음에 퍼짐
        [Test]
        public void SpitWhileCalling()
        {
            EnemyController queen = QueenSwallowsPerson();
            SlimeNear(queen, 90f, 8f);
            queen.Unit.TakeDamage(500f, null);
            RunUntil(queen, Gathering, CallSeconds + 2f);
            queen.Unit.TakeSpell(5f, FieldStatus.Burn, SpellElement.Fire, _person);
            Run(Frame * 2f);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(queen.DebugDoing, Is.EqualTo(Gathering));
            _person.transform.position = Vector3.back * 3f;
            RunUntil(queen, "삼키기 · 퍼지기", 6.2f);
        }
        #endregion

        #region SpitAfterLanding - 뛰어오른 동안 불에 맞으면 하늘에서는 안 놓고, 땅에 내려선 다음 바로 뱉음
        [Test]
        public void SpitAfterLanding()
        {
            EnemyController queen = QueenSwallowsPerson();
            AddPerson(Vector3.forward * 16f);
            RunUntil(queen, Leaping, 2f);
            Run(0.3f);
            queen.Unit.TakeSpell(5f, FieldStatus.Burn, SpellElement.Fire, _person);
            Run(0.3f);
            Assert.That((queen.IsAloft, _person.IsHeld), Is.EqualTo((true, true)));
            RunUntil(queen, LyingFlat, 1f);
            Run(Frame * 2f);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(_person.transform.position.y, Is.EqualTo(0f).Within(0.05f));
            Assert.That(_person.HasStatus(FieldStatus.Burn), Is.True);
            Assert.That(queen.DebugDoing, Is.EqualTo(LyingFlat));
        }
        #endregion

        #region SheddingFreesTheSwallowed - 슬라임이 떨어져 나올 때 삼킨 사람을 놓음 (상태 이상 없이)
        [Test]
        public void SheddingFreesTheSwallowed()
        {
            EnemyController queen = QueenSwallowsPerson();
            queen.Unit.TakeDamage(QueenHp * 0.2f, null);
            Run(1f);
            Assert.That(_person.IsHeld, Is.True);
            queen.Unit.TakeDamage(QueenHp * 0.05f, null);
            RunUntil(queen, "떨어져 나오기 · 출렁이기", Notice);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(_person.HasStatus(FieldStatus.Burn) || _person.HasStatus(FieldStatus.Freeze), Is.False);
            Assert.That(queen.FlatDistance(_person.transform.position), Is.GreaterThan(queen.Unit.Radius));
            RunUntil(queen, "떨어져 나오기 · 작아지기", 0.7f);
            Assert.That(TakePieces().Count, Is.EqualTo(3));
        }
        #endregion

        #region SwallowedByQueenIsAlwaysLetGo - 퀸이 쓰러지거나, 삼켜진 사람이 쓰러지거나 다른 데로 옮겨지면 풀려나고, 옮겨진 사람을 도로 끌고 오지 않음
        /// <param name="how">무슨 일이 생기는지</param>
        [TestCase("퀸이 쓰러짐")]
        [TestCase("사람이 쓰러짐")]
        [TestCase("다른 데로 옮겨짐")]
        [TestCase("순간이동")]
        public void SwallowedByQueenIsAlwaysLetGo(string how)
        {
            // 사람을 삼킨 퀸, 옮겨질 곳
            EnemyController queen = QueenSwallowsPerson();
            Vector3 away = Vector3.right * 60f;
            switch (how)
            {
                case "퀸이 쓰러짐": Kill(queen); break;
                case "사람이 쓰러짐": _person.TakeDamage(float.MaxValue, queen.Unit); break;
                case "다른 데로 옮겨짐": _person.transform.position = away; break;
                default: _person.Free(away); break;
            }
            Run(1f);
            Assert.That((_person.IsHeld, _person.Holder == null, _person.Cover), Is.EqualTo((false, true, FieldCover.Open)));
            Assert.That(queen.Held, Is.Null);
            Assert.That(_field.InCombat, Is.False);
            if (how is "다른 데로 옮겨짐" or "순간이동") Assert.That(_person.transform.position, Is.EqualTo(away));
        }
        #endregion

        #region SteppingBackEscapesTheQueen - 부푸는 동안(0.7초) 걸어서 물러나면 안 삼켜지고 1초 퍼짐
        [Test]
        public void SteppingBackEscapesTheQueen()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 2f);
            RunUntil(queen, "삼키기 · 부풀기", Notice);
            WalkPerson(Vector3.back * WalkSpeed, 0.7f, () => { });
            RunUntil(queen, "삼키기 · 퍼지기", 0.15f);
            Assert.That(_person.IsHeld, Is.False);
            Run(0.8f);
            Assert.That(queen.DebugDoing, Is.EqualTo("삼키기 · 퍼지기"));
        }
        #endregion

        #region QueenStopsWhereSheStands - 부풀 때 그 자리에 섬. 길찾기의 스스로 멈추기가 켜져 있으면 목표에서 몸 반지름 두 배 안에서는 멈추라고 해도 서서히 멈춰 미끄러지는데, 퀸은 그 안에서 부풀기 시작함
        [Test]
        public void QueenStopsWhereSheStands()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 2f);
            var agent = queen.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Assert.That(queen.Reach(_person), Is.LessThan(agent.radius * 2f));
            Assert.That(agent.autoBraking, Is.False);
        }
        #endregion

        #region BurningQueenHitsInstead - 타는 동안에는 못 삼키고 때리기만 함 (20)
        [Test]
        public void BurningQueenHitsInstead()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 2f);
            queen.Unit.ApplyStatus(FieldStatus.Burn, null);
            Run(0.6f);
            Assert.That(PersonHp - _person.Hp, Is.EqualTo(queen.Monster.Damage));
            Run(3f);
            Assert.That(_person.IsHeld, Is.False);
        }
        #endregion

        #region LeapHitsTheShadow - 멀리(7~22m) 있는 사람 발밑에 그림자(반지름 3.5m)가 지고, 움츠렸다가 거기로 떨어져 피해 34와 3m 밀침. 그림자가 진 다음 4m쯤 비키면 안 맞음
        /// <param name="aside">그림자가 진 다음 비킨 거리 (m)</param>
        /// <param name="damage">받을 피해</param>
        [TestCase(0f, LeapDamage)]
        [TestCase(3f, LeapDamage)]
        [TestCase(4.2f, 0f)]
        public void LeapHitsTheShadow(float aside, float damage)
        {
            AddFloor();
            EnemyController queen = SpawnQueen(Vector3.forward * 15f);
            // 밀려난 거리
            Vector3 pushed = Vector3.zero;
            _person.Pushed += offset => pushed = offset;
            RunUntil(queen, Crouching, Notice);
            Transform shadow = Mark(queen);
            Assert.That(new Vector2(shadow.position.x, shadow.position.z).magnitude, Is.LessThan(0.01f));
            Assert.That(shadow.localScale.x, Is.EqualTo(7f));
            _person.transform.position = Vector3.left * aside;
            Run(0.9f);
            Assert.That(queen.DebugDoing, Is.EqualTo(Crouching));
            RunUntil(queen, Leaping, 0.15f);
            Assert.That(new Vector2(Mark(queen).position.x, Mark(queen).position.z).magnitude, Is.LessThan(0.01f));
            Run(0.4f);
            Assert.That(queen.transform.position.y, Is.EqualTo(5f).Within(0.3f));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            RunUntil(queen, LyingFlat, 0.7f);
            Assert.That(PersonHp - _person.Hp, Is.EqualTo(damage));
            Assert.That(pushed.magnitude, Is.EqualTo(damage > 0f ? 3f : 0f).Within(0.001f));
            Assert.That(queen.transform.position.magnitude, Is.LessThan(0.1f));
            Assert.That(queen.IsAloft, Is.False);
            Assert.That(Mark(queen), Is.Null);
        }
        #endregion

        #region WalkingOutOfTheShadow - 그림자가 진 다음 0.7초 늦게 걷기 시작해도 벗어남
        [Test]
        public void WalkingOutOfTheShadow()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 15f);
            RunUntil(queen, Crouching, Notice);
            Run(0.7f);
            WalkPerson(Vector3.right * WalkSpeed, 1.3f, () => { });
            Assert.That(queen.DebugDoing, Is.EqualTo(LyingFlat));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region FlatQueenIsAnOpening - 덮친 다음 2.5초는 사람이 옆에 있어도, 체력이 한 칸 줄어도 납작하게 퍼져 있음. 그다음 떨어져 나옴
        [Test]
        public void FlatQueenIsAnOpening()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 15f);
            RunUntil(queen, LyingFlat, LeapWait + Notice);
            queen.Unit.TakeDamage(QueenHp * 0.25f, _person);
            Run(2.3f);
            Assert.That(queen.DebugDoing, Is.EqualTo(LyingFlat));
            Assert.That(queen.Unit.AimPoint.y, Is.LessThan(0.5f));
            Assert.That(_person.IsHeld, Is.False);
            RunUntil(queen, "떨어져 나오기 · 출렁이기", 0.4f);
        }
        #endregion

        #region LeapPicksTheFarOnes - 7m 안과 22m 밖에는 안 뜀. 가까운 사람이 있어도 멀리 있는 사람 자리로 뛰고, 멀리 여럿이면 아무나
        [Test]
        public void LeapPicksTheFarOnes()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 5f);
            Run(3f);
            Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            FieldUnitController far = AddPerson(Vector3.forward * 29f);
            Run(3f);
            Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            far.transform.position = Vector3.forward * 20f;
            RunUntil(queen, Crouching, Notice);
            Assert.That(Mark(queen).position.z, Is.EqualTo(20f).Within(0.1f));
            // 멀리 있는 두 사람 사이에서 새로 불러낸 퀸 열둘이 고른 자리
            _person.transform.position = Vector3.back * 20f;
            Kill(queen);
            List<float> picks = Enumerable.Range(0, 12).Select(_ =>
            {
                EnemyController another = SpawnQueen(Vector3.zero);
                another.Unit.TakeDamage(1f, far);
                RunUntil(another, Crouching, Notice);
                float z = Mathf.Sign(Mark(another).position.z);
                Kill(another);
                return z;
            }).Distinct().ToList();
            Assert.That(picks.Count, Is.EqualTo(2));
        }
        #endregion

        #region LeapRests - 덮치고 퍼졌다가 4초 쉰 다음에야 다시 뜀
        [Test]
        public void LeapRests()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 15f);
            RunUntil(queen, LyingFlat, LeapWait + Notice);
            _person.transform.position = Vector3.back * 12f;
            RunUntil(queen, "기본 행동 · 쫓기", 2.7f);
            Run(3.7f);
            Assert.That(queen.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            RunUntil(queen, Crouching, 0.7f);
        }
        #endregion

        #region RootedQueenWaitsToLeap - 움츠리다가 묶이면 풀릴 때까지 못 뛰고, 묶인 퀸은 덮치러 나서지 않음
        [Test]
        public void RootedQueenWaitsToLeap()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 15f);
            RunUntil(queen, Crouching, Notice);
            queen.Unit.ApplyStatus(FieldStatus.Root, _person);
            Run(4f);
            Assert.That(queen.DebugDoing, Is.EqualTo(Crouching));
            StepUnit.Invoke(queen.Unit, new object[] { 3.1f });
            RunUntil(queen, Leaping, Notice);
            // 처음부터 묶인 퀸
            EnemyController rooted = SpawnQueen(Vector3.back * 15f);
            rooted.Unit.ApplyStatus(FieldStatus.Root, _person);
            Run(3f);
            Assert.That(rooted.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
        }
        #endregion

        #region FrozenInTheAirFallsAnyway - 뛰어오른 다음 얼어도 하늘에 안 걸리고 떨어져 덮침. 땅에서는 녹을 때까지 퍼져 있음
        [Test]
        public void FrozenInTheAirFallsAnyway()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 15f);
            RunUntil(queen, Leaping, LeapWait);
            Run(0.2f);
            queen.Unit.ApplyStatus(FieldStatus.Freeze, _person);
            RunUntil(queen, LyingFlat, 1f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - LeapDamage));
            Run(4f);
            Assert.That(queen.DebugDoing, Is.EqualTo(LyingFlat));
        }
        #endregion

        #region FallenLeaper - 하늘에서 쓰러지면 아무도 안 다치고, 그림자가 사라지고, 삼킨 사람을 놓치고, 시체는 땅까지 떨어짐
        [Test]
        public void FallenLeaper()
        {
            AddFloor();
            EnemyController queen = QueenSwallowsPerson();
            FieldUnitController friend = AddPerson(Vector3.forward * 16f);
            RunUntil(queen, Leaping, 2f);
            Run(0.4f);
            Kill(queen);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(Mark(queen), Is.Null);
            Assert.That(queen.transform.position.y, Is.GreaterThan(3f));
            Run(1.5f);
            Assert.That(queen.transform.position.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(friend.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region SheddingStopsTheCrouch - 움츠리는 동안 체력이 한 칸 줄면 떨어져 나오기로 넘어가고 그림자가 사라짐
        [Test]
        public void SheddingStopsTheCrouch()
        {
            EnemyController queen = SpawnQueen(Vector3.forward * 15f);
            RunUntil(queen, Crouching, Notice);
            queen.Unit.TakeDamage(QueenHp * 0.25f, _person);
            RunUntil(queen, "떨어져 나오기 · 출렁이기", Notice);
            Assert.That(Mark(queen), Is.Null);
            Run(1.5f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region QueenAllocatesNothingPerFrame - 덮치고 퍼지고 쫓고 때리고, 삼킨 채로 싸우고, 슬라임을 부르고 기다리는 동안 새로 할당하는 메모리가 없음
        [Test]
        public void QueenAllocatesNothingPerFrame()
        {
            AddFloor();
            EnemyController queen = SpawnQueen(Vector3.forward * 15f);
            SlimeNear(queen, 90f, 12f);
            queen.Unit.TakeDamage(500f, null);
            Run(CallSeconds + 12f);
            Assert.That(() => Run(CallSeconds + 12f), Is.Not.AllocatingGCMemory());
            queen.transform.position = _person.transform.position + Vector3.forward * 2f;
            Run(12f);
            Assert.That(_person.IsHeld, Is.True);
            Assert.That(() => Run(CallSeconds + 12f), Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region SpawnQueen - 슬라임 퀸 하나를 놓음 (무리 번호 1)
        /// <param name="at">자리</param>
        EnemyController SpawnQueen(Vector3 at) => Spawn(Prefabs + "SlimeQueen", Data + "SlimeQueen", at, 1);
        #endregion

        #region QueenSwallowsPerson - 사람 앞에 퀸을 놓고 삼킬 때까지 돌림
        EnemyController QueenSwallowsPerson()
        {
            // 사람 앞의 퀸
            EnemyController queen = SpawnQueen(Vector3.forward * 2f);
            for (float time = 0f; time < 1.5f && !_person.IsHeld; time += Frame) Run(Frame);
            Assert.That((_person.IsHeld, _person.Holder == queen.Unit, _person.IsSwallowed), Is.EqualTo((true, true, true)));
            return queen;
        }
        #endregion

        #region SlimeNear - 퀸에게서 그만큼 떨어진 자리에 슬라임 하나를 깔아 둠 (저마다 다른 무리)
        /// <param name="queen">퀸</param>
        /// <param name="angle">퀸에게서 본 각도 (도)</param>
        /// <param name="distance">거리 (m)</param>
        EnemyController SlimeNear(EnemyController queen, float angle, float distance) =>
            Spawn(Prefabs + "Slime", Data + "Slime", GimmickCalculator.OnRing(queen.transform.position, angle, distance), 100 + _enemies.Count);
        #endregion

        #region CalledSlime - 퀸을 다치게 하고 둘레에 슬라임 하나를 놓은 다음, 퀸이 그 슬라임을 불러 오기 시작할 때까지 돌림
        /// <param name="queen">퀸</param>
        /// <param name="fighting">부르기 전에 사람을 쫓게 해 두는지</param>
        EnemyController CalledSlime(EnemyController queen, bool fighting = false)
        {
            // 둘레의 슬라임
            EnemyController slime = SlimeNear(queen, 90f, 12f);
            Run(Notice);
            queen.Unit.TakeDamage(500f, null);
            if (fighting) slime.Wake(_person);
            RunUntil(queen, Gathering, CallSeconds + 2f);
            Run(Frame * 2f);
            Assert.That(slime.DebugDoing, Is.EqualTo(Joining));
            return slime;
        }
        #endregion

        #region Absorb - 불려 오던 슬라임을 퀸 옆에 두어 합쳐지게 하고, 등록에서 빠졌는지 봄 (EditMode에서는 못 지워서, 더 안 돌리고 끝날 때 지움)
        /// <param name="queen">퀸</param>
        /// <param name="slime">합쳐질 슬라임</param>
        void Absorb(EnemyController queen, EnemyController slime)
        {
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            slime.transform.position = queen.transform.position + Vector3.right * (queen.Unit.Radius + slime.Unit.Radius + 0.25f);
            Run(Frame);
            Assert.That(_field.DebugEnemies, Has.No.Member(slime));
            _enemies.Remove(slime);
            _extras.Add(slime.gameObject);
        }
        #endregion
    }
}
