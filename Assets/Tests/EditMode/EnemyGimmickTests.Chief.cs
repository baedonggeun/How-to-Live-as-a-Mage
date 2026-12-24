using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 고블린 족장: 부하 부르기(체력 절반에 한 번), 붉은 원 강타(6~8초마다 마법사 자리에), 쫓아가 때리기, 안 달아나기
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>붉은 원이 뜨기까지 넉넉한 시간 (초. 가장 긴 간격 8초 + 기본 공격 한 번)</summary>
        const float SlamWait = 9f;

        /// <summary>붉은 원이 뜬 다음 강타까지 (초)</summary>
        const float SlamWind = 1.1f;

        /// <summary>붉은 원 강타의 피해</summary>
        const float SlamDamage = 38f;

        /// <summary>땅에 깔린 표시를 제자리에 다시 두는 것 (Play에서는 몸이 움직인 다음 LateUpdate로 불림)</summary>
        static readonly MethodInfo HoldMark = typeof(GroundMarkSequence).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);

        #region ChiefHitsWhoIsInReach - 족장은 알아채면 쫓아오고, 닿는 사람을 1.6초마다 때림 (24)
        [Test]
        public void ChiefHitsWhoIsInReach()
        {
            // 멀리 선 족장
            EnemyController chief = SpawnChief(Vector3.forward * 10f);
            Run(Notice);
            Assert.That(chief.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            chief.transform.position = Vector3.forward * 2f;
            Run(0.4f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - 24f));
            Run(1.1f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - 24f));
            Run(0.9f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - 48f));
        }
        #endregion

        #region ChiefCallsAtHalf - 체력이 절반이 되면 1초 외친 다음 고블린 셋이 나와 바로 덤빔. 그 전에도, 그다음에도 안 부름
        [Test]
        public void ChiefCallsAtHalf()
        {
            // 멀리 선 족장
            EnemyController chief = SpawnChief(Vector3.forward * 15f);
            Run(Notice);
            chief.Unit.TakeDamage(1199f, _person);
            Run(Notice);
            Assert.That(chief.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            chief.Unit.TakeDamage(1f, _person);
            RunUntil(chief, "부하 부르기 · 크게 외치기", Notice);
            Run(0.9f);
            Assert.That(TakePieces(), Is.Empty);
            RunUntil(chief, "부하 부르기 · 부하가 나오기", 0.15f);
            // 나온 부하
            List<EnemyController> followers = TakePieces();
            Assert.That(followers.Select(follower => follower.Monster), Is.All.EqualTo(AssetDatabase.LoadAssetAtPath<MonsterSO>(Data + "Goblin.asset")));
            Assert.That(followers.Count, Is.EqualTo(3));
            Assert.That(followers.Select(follower => follower.Target), Is.All.EqualTo(_person));
            Assert.That(followers.Select(follower => follower.Pack).Distinct().Count(), Is.EqualTo(1));
            Assert.That(followers[0].Pack, Is.Not.EqualTo(chief.Pack));
            foreach (EnemyController follower in followers)
                Assert.That(chief.FlatDistance(follower.transform.position), Is.EqualTo(4f).Within(0.1f));
            Run(1.1f);
            Assert.That(chief.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            chief.Unit.TakeDamage(1000f, _person);
            Run(3f);
            Assert.That(TakePieces(), Is.Empty);
        }
        #endregion

        #region FollowersFightOn - 족장과 같이 온 넷이 다 쓰러진 다음에 나온 부하도 바로 달아나지 않고 덤빔. 족장은 혼자 남아도 안 달아남
        [Test]
        public void FollowersFightOn()
        {
            // 족장과 고블린 넷
            EnemyController chief = SpawnChief(Vector3.forward * 15f);
            for (int i = 0; i < 4; i++) SpawnGoblin("Goblin", new Vector3(i - 1.5f, 0f, 13f));
            Run(Notice);
            foreach (EnemyController goblin in _enemies.Skip(1)) Kill(goblin);
            Run(Notice);
            Assert.That(chief.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            chief.Unit.TakeDamage(1200f, _person);
            RunUntil(chief, "부하 부르기 · 부하가 나오기", 1.5f);
            // 나온 부하
            List<EnemyController> followers = TakePieces();
            Run(1f);
            Assert.That(followers.Select(follower => follower.DebugDoing), Has.None.StartsWith("달아나기"));
            Kill(followers[0]);
            Kill(followers[1]);
            Run(Notice);
            Assert.That(followers[2].DebugDoing, Does.StartWith("달아나기"));
            Assert.That(chief.DebugDoing, Does.Not.StartWith("달아나기"));
        }
        #endregion

        #region SilencedChiefCallsNobody - 외치는 동안 쓰러지면 부하가 안 나옴. 얼면 외치다가 멈추고 녹은 다음에 마저 외침
        [Test]
        public void SilencedChiefCallsNobody()
        {
            // 멀리 선 족장
            EnemyController chief = SpawnChief(Vector3.forward * 15f);
            Run(Notice);
            chief.Unit.TakeDamage(1200f, _person);
            RunUntil(chief, "부하 부르기 · 크게 외치기", Notice);
            Run(0.5f);
            chief.Unit.ApplyStatus(FieldStatus.Freeze, _person);
            Run(3f);
            Assert.That(chief.DebugDoing, Is.EqualTo("부하 부르기 · 크게 외치기"));
            Kill(chief);
            Run(1f);
            Assert.That(TakePieces(), Is.Empty);
        }
        #endregion

        #region SlamHitsEveryoneInTheCircle - 싸우기 시작하고 6~8초 뒤 마법사가 선 자리에 반지름 5m 붉은 원이 뜨고, 1.1초 뒤 그 안의 사람이 모두 맞음(38). 원 밖의 사람은 안 맞음. 그다음 원도 6~8초 뒤
        [Test]
        public void SlamHitsEveryoneInTheCircle()
        {
            AddFloor();
            // 멀리 선 족장, 원 안팎의 모험가
            EnemyController chief = SpawnChief(Vector3.forward * 15f);
            FieldUnitController inside = AddPerson(Vector3.right * 5.3f);
            FieldUnitController outside = AddPerson(Vector3.left * 5.6f);
            Run(5.9f);
            Assert.That(chief.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            RunUntil(chief, "붉은 원 강타 · 붉은 원 띄우기", 2.4f);
            // 붉은 원
            Transform mark = Mark(chief);
            Assert.That(Vector3.Distance(mark.position, _person.transform.position), Is.LessThan(0.1f));
            Assert.That(mark.lossyScale, Is.EqualTo(new Vector3(10f, 1f, 10f)));
            Run(SlamWind - 0.1f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            Assert.That(Mark(chief), Is.Not.Null);
            RunUntil(chief, "붉은 원 강타 · 강타", 0.15f);
            Assert.That(Mark(chief), Is.Null);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - SlamDamage));
            Assert.That(inside.Hp, Is.EqualTo(PersonHp - SlamDamage));
            Assert.That(outside.Hp, Is.EqualTo(PersonHp));
            RunUntil(chief, "붉은 원 강타 · 숨 고르기", 0.35f);
            Run(0.9f);
            Assert.That(chief.DebugDoing, Is.EqualTo("붉은 원 강타 · 숨 고르기"));
            RunUntil(chief, "기본 행동 · 쫓기", 0.2f);
            // 앞 원이 뜬 다음 지난 시간 (강타까지 1.1 + 내려치기 0.3 + 숨 고르기 1)
            Run(3.4f);
            Assert.That(chief.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            RunUntil(chief, "붉은 원 강타 · 붉은 원 띄우기", 2.6f);
        }
        #endregion

        #region WalkingOutOfTheCircle - 원이 뜬 다음 걸어 나가면 안 맞고, 가만히 서 있거나 안에서 서성이면 맞음. 원은 처음 자리에 그대로 있음
        /// <param name="speed">뒤로 가는 속도 (m/s)</param>
        /// <param name="hit">맞는지</param>
        [TestCase(0f, true)]
        [TestCase(3f, true)]
        [TestCase(WalkSpeed, false)]
        [TestCase(RunSpeed, false)]
        public void WalkingOutOfTheCircle(float speed, bool hit)
        {
            AddFloor();
            // 붉은 원을 띄운 족장
            EnemyController chief = SlammingChief(Vector3.forward * 15f);
            // 원이 뜬 자리
            Vector3 at = Mark(chief).position;
            WalkPerson(Vector3.back * speed, SlamWind - Frame * 2f, () => { });
            Assert.That(Mark(chief).position, Is.EqualTo(at));
            WalkPerson(Vector3.back * speed, Frame * 3f, () => { });
            Assert.That(chief.DebugDoing, Is.EqualTo("붉은 원 강타 · 강타"));
            Assert.That(_person.Hp, Is.EqualTo(hit ? PersonHp - SlamDamage : PersonHp));
        }
        #endregion

        #region SlamSeeksTheMage - 모험가를 쫓아 때리고 있어도 원은 멀리 있는 마법사 자리에 뜸. 마법사가 쓰러졌거나 쫓는 거리 밖이면 안 뜸
        /// <param name="how">마법사가 어떤지</param>
        /// <param name="slams">원이 뜨는지</param>
        [TestCase("멀리 있음", true)]
        [TestCase("쓰러짐", false)]
        [TestCase("쫓는 거리 밖", false)]
        public void SlamSeeksTheMage(string how, bool slams)
        {
            AddFloor();
            // 모험가에 붙은 족장
            FieldUnitController mercenary = AddPerson(Vector3.forward * 28f);
            EnemyController chief = SpawnChief(Vector3.forward * 30f);
            Run(Notice);
            if (how == "쓰러짐") _person.TakeDamage(float.MaxValue, null);
            if (how == "쫓는 거리 밖") _person.transform.position = Vector3.back * 17f;
            for (float time = 0f; time < SlamWait && Mark(chief) == null; time += Frame) Run(Frame);
            Assert.That(chief.Target, Is.EqualTo(mercenary));
            Assert.That(mercenary.Hp, Is.LessThan(PersonHp));
            Assert.That(Mark(chief) != null, Is.EqualTo(slams));
            if (slams) Assert.That(Vector3.Distance(Mark(chief).position, _person.transform.position), Is.LessThan(0.1f));
        }
        #endregion

        #region CircleGoesAway - 내려치기 전에 족장이 쓰러지거나 부하를 부르기 시작하면 원이 사라지고 아무도 안 맞음
        /// <param name="falls">쓰러지는지 (아니면 체력이 절반이 됨)</param>
        [TestCase(true)]
        [TestCase(false)]
        public void CircleGoesAway(bool falls)
        {
            AddFloor();
            // 붉은 원을 띄운 족장
            EnemyController chief = SlammingChief(Vector3.forward * 15f);
            Run(0.5f);
            chief.Unit.TakeDamage(falls ? float.MaxValue : 1200f, null);
            Run(Notice);
            Assert.That(Mark(chief), Is.Null);
            if (!falls) Assert.That(chief.DebugDoing, Is.EqualTo("부하 부르기 · 크게 외치기"));
            Run(0.8f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region FrozenChiefHoldsTheSlam - 원을 띄운 채 얼면 녹을 때까지 안 내려침
        [Test]
        public void FrozenChiefHoldsTheSlam()
        {
            AddFloor();
            // 붉은 원을 띄운 족장
            EnemyController chief = SlammingChief(Vector3.forward * 15f);
            Run(0.5f);
            chief.Unit.ApplyStatus(FieldStatus.Freeze, _person);
            Run(3f);
            Assert.That(chief.DebugDoing, Is.EqualTo("붉은 원 강타 · 붉은 원 띄우기"));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region CircleLiesOnASlope - 비탈에서는 원이 비탈만큼 기울어 땅에 붙음
        [Test]
        public void CircleLiesOnASlope()
        {
            // 20도 비탈 (원점을 지남)
            GameObject slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _extras.Add(slope);
            slope.transform.localScale = new Vector3(200f, 1f, 200f);
            slope.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            slope.transform.position = slope.transform.up * -0.5f;
            Physics.SyncTransforms();
            // 붉은 원을 띄운 족장
            EnemyController chief = SlammingChief(Vector3.forward * 15f);
            Assert.That(Vector3.Angle(Mark(chief).up, slope.transform.up), Is.LessThan(1f));
        }
        #endregion

        #region ChiefAllocatesNothingPerFrame - 쫓고 때리고 원을 띄워 치고, 부하를 부른 다음 싸우는 동안 새로 할당하는 메모리가 없음
        [Test]
        public void ChiefAllocatesNothingPerFrame()
        {
            AddFloor();
            // 사람에 붙은 족장
            EnemyController chief = SpawnChief(Vector3.forward * 2f);
            Run(18f);
            Assert.That(() => Run(18f), Is.Not.AllocatingGCMemory());
            chief.Unit.TakeDamage(1200f, null);
            RunUntil(chief, "부하 부르기 · 부하가 나오기", 2f);
            TakePieces();
            Run(3f);
            Assert.That(() => Run(3f), Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region SpawnChief - 고블린 족장 하나를 놓음 (무리 번호 1)
        /// <param name="at">자리</param>
        EnemyController SpawnChief(Vector3 at) => Spawn(Prefabs + "GoblinChief", Data + "GoblinChief", at, 1);
        #endregion

        #region SlammingChief - 족장을 놓고 붉은 원을 띄울 때까지 돌림
        /// <param name="at">자리</param>
        EnemyController SlammingChief(Vector3 at)
        {
            EnemyController chief = SpawnChief(at);
            RunUntil(chief, "붉은 원 강타 · 붉은 원 띄우기", SlamWait);
            return chief;
        }
        #endregion

        #region Mark - 그 몬스터가 땅에 깔아 둔 표시 (안 깔았으면 null). 몸이 돌아도 깔린 자리에 다시 둔 다음 봄
        /// <param name="enemy">몬스터</param>
        static Transform Mark(EnemyController enemy)
        {
            // 켜져 있는 표시
            GroundMarkSequence mark = enemy.GetComponentInChildren<GroundMarkSequence>();
            if (mark == null) return null;
            HoldMark.Invoke(mark, null);
            return mark.transform;
        }
        #endregion
    }
}
