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
    // 오크 다섯: 앞줄 밀어내기(전사), 창 던지기(사냥꾼), 철퇴 돌리기(광전사), 앞질러 돌진하기(멧돼지 기수), 북 치기와 룬 그려 주문 쓰기(주술사), 달아나기(북의 효과가 있으면 안 함), 땅에 남는 주문이 맞히는 편.
    // 걷지 않는 시험이라 사람만 옮기고, 상태 이상과 북의 효과의 시간은 Pass가 흐르게 함
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>북의 효과가 가는 시간 (초)</summary>
        const float DrumSeconds = 20f;

        /// <summary>북의 효과 빠르기 배율</summary>
        const float DrumSpeed = 1.2f;

        /// <summary>몸의 시간(상태 이상·북의 효과)을 흐르게 하는 것 (Play에서는 Update가 부름)</summary>
        static readonly MethodInfo StepUnit = typeof(FieldUnitController).GetMethod("Step", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>땅에 남는 주문의 시간을 흐르게 하는 것 (Play에서는 Update가 부름)</summary>
        static readonly MethodInfo StepField = typeof(SpellFieldController).GetMethod("Step", BindingFlags.Instance | BindingFlags.NonPublic);

        #region ClearFields - 시험이 남긴 땅에 남는 주문을 지움
        [TearDown]
        public void ClearFields()
        {
            foreach (SpellFieldController field in Fields()) Object.DestroyImmediate(field.gameObject);
        }
        #endregion

        #region WarriorPushesTheFrontRow - 전사: 0.7초 치켜들었다가 앞에 나란히 선 사람을 한꺼번에 때려(22) 저마다 3m 밀어냄. 등 뒤에 붙은 사람과 안 닿는 사람은 안 맞음
        [Test]
        public void WarriorPushesTheFrontRow()
        {
            // 옆에 나란히 선 사람, 전사 등 뒤에 붙은 사람, 안 닿는 사람
            FieldUnitController beside = AddPerson(Vector3.right * 1.2f);
            FieldUnitController behind = AddPerson(Vector3.forward * 3.4f);
            FieldUnitController away = AddPerson(Vector3.back * 2.5f);
            // 사람마다 밀린 거리·방향
            Vector3 pushed = Vector3.zero;
            Vector3 pushedBeside = Vector3.zero;
            _person.Pushed += offset => pushed += offset;
            beside.Pushed += offset => pushedBeside += offset;
            EnemyController warrior = SpawnOrc("OrcWarrior", Vector3.forward * 1.6f);
            RunUntil(warrior, "후려치기 · 치켜들기", Notice);
            Run(0.6f);
            Assert.That(_person.Hp + beside.Hp, Is.EqualTo(PersonHp * 2f));
            RunUntil(warrior, "후려치기 · 휘두르기", 0.15f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - warrior.Monster.Damage));
            Assert.That(beside.Hp, Is.EqualTo(PersonHp - warrior.Monster.Damage));
            Assert.That(behind.Hp + away.Hp, Is.EqualTo(PersonHp * 2f));
            Assert.That(Vector3.Distance(pushed, Vector3.back * 3f), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(pushedBeside, (beside.transform.position - warrior.transform.position).normalized * 3f), Is.LessThan(0.001f));
            RunUntil(warrior, "후려치기 · 후딜", 0.2f);
            Run(0.9f);
            Assert.That(warrior.DebugDoing, Is.EqualTo("후려치기 · 후딜"));
        }
        #endregion

        #region SpearsOftenHit - 하나씩 던지는 창(16): 가까우면 거의 다 맞고 멀어도 절반 넘게 맞음. 한쪽으로 계속 걷는 사람도 앞질러 겨눠 맞힘 (고블린 사수의 화살보다 잘 맞음)
        /// <param name="distance">사람까지 거리 (m)</param>
        /// <param name="speed">옆으로 걷는 속도 (m/s)</param>
        /// <param name="least">40번 가운데 맞는 수 (적어도)</param>
        /// <param name="most">40번 가운데 맞는 수 (많아도)</param>
        [TestCase(6f, 0f, 36, 40)]
        [TestCase(12f, 0f, 21, 37)]
        [TestCase(8f, WalkSpeed, 30, 40)]
        public void SpearsOftenHit(float distance, float speed, int least, int most)
        {
            AddBody(_person);
            // 앞에 선 사냥꾼
            EnemyController hunter = SpawnOrc("OrcHunter", Vector3.forward * distance);
            for (int i = 0; i < 40; i++)
            {
                RunUntil(hunter, "쏘기 · 겨누기", 1.8f);
                ThrowAtWalker(hunter, Vector3.right * speed);
                Assert.That(Shots().Length, Is.EqualTo(1));
                Fly(Vector3.right * speed);
                ClearShots();
                _person.transform.position = Vector3.zero;
            }
            // 맞은 수
            int hits = Mathf.RoundToInt((PersonHp - _person.Hp) / 16f);
            Assert.That(hits, Is.InRange(least, most));
        }
        #endregion

        #region SpearMissesTheOneWhoTurns - 걷다가 창이 손을 떠날 때 반대로 돌아서면 안 맞음
        [Test]
        public void SpearMissesTheOneWhoTurns()
        {
            AddBody(_person);
            // 앞에 선 사냥꾼
            EnemyController hunter = SpawnOrc("OrcHunter", Vector3.forward * 9f);
            for (int i = 0; i < 10; i++)
            {
                RunUntil(hunter, "쏘기 · 겨누기", 1.8f);
                ThrowAtWalker(hunter, Vector3.right * WalkSpeed);
                Fly(Vector3.left * WalkSpeed);
                ClearShots();
                _person.transform.position = Vector3.zero;
            }
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region SpearLeavesTheHand - 던진 창은 손에서 없어졌다가 새 창을 꺼내면 다시 보임. 활은 쏴도 그대로 듦
        [Test]
        public void SpearLeavesTheHand()
        {
            // 앞에 선 사냥꾼과 손에 든 창
            EnemyController hunter = SpawnOrc("OrcHunter", Vector3.forward * 9f);
            GameObject spear = hunter.transform.Find("Visual/Spear").gameObject;
            RunUntil(hunter, "쏘기 · 겨누기", Notice);
            Assert.That(spear.activeSelf, Is.True);
            RunUntil(hunter, "쏘기 · 창 던지기", 0.8f);
            Assert.That(spear.activeSelf, Is.False);
            RunUntil(hunter, "쏘기 · 새 창 꺼내기", 0.3f);
            Assert.That(spear.activeSelf, Is.False);
            RunUntil(hunter, "쏘기 · 겨누기", 1.4f);
            Assert.That(spear.activeSelf, Is.True);
        }
        #endregion

        #region TeleportDoesNotBreakTheThrow - 겨누는 사이에 순간이동해도 (잰 빠르기가 창보다 빨라짐) 창은 지금 있는 쪽으로 날아감
        /// <param name="wait">겨누기 시작하고 순간이동할 때까지 (초)</param>
        [Test]
        public void TeleportDoesNotBreakTheThrow([Values(0.4f, 0.45f, 0.5f, 0.55f, 0.6f)] float wait)
        {
            // 앞에 선 사냥꾼
            EnemyController hunter = SpawnOrc("OrcHunter", Vector3.forward * 5f);
            RunUntil(hunter, "쏘기 · 겨누기", Notice);
            Run(wait);
            _person.transform.position += Vector3.right * 10f;
            RunUntil(hunter, "쏘기 · 창 던지기", 0.4f);
            // 창이 날아가는 쪽과 사람이 있는 쪽
            Vector3 way = Shots().Single().transform.forward;
            Assert.That(Vector3.Angle(way, _person.AimPoint - hunter.Unit.AimPoint), Is.LessThan(5f));
        }
        #endregion

        #region RiderAimsAhead - 옆으로 계속 걷는 사람: 기수는 그대로 걸어갈 곳으로 달려 들이받고, 멧돼지는 있던 쪽으로 달려 지나침
        /// <param name="role">돌진하는 몬스터 프리팹 이름</param>
        /// <param name="hits">받히는지</param>
        [TestCase("OrcBoarRider", true)]
        [TestCase("Boar", false)]
        public void RiderAimsAhead(string role, bool hits)
        {
            // 앞에 선 몬스터
            EnemyController rider = SpawnOrc(role, Vector3.forward * 12f);
            for (float time = 0f; time < 2f && rider.DebugDoing != "돌진 · 곧게 달리기"; time += Frame)
            {
                _person.transform.position += Vector3.right * (WalkSpeed * Frame);
                Run(Frame);
            }
            Assert.That(rider.DebugDoing, Is.EqualTo("돌진 · 곧게 달리기"));
            // 달리는 속도, 둘 다 그대로 갔을 때 가장 가까워지는 거리
            var charge = new SerializedObject(rider.GetComponent<ChargeGimmick>());
            float speed = charge.FindProperty("_runSpeed").floatValue;
            float closest = Enumerable.Range(0, 100).Min(i => Vector3.Distance(rider.transform.position + rider.transform.forward * (speed * i * 0.02f), _person.transform.position + Vector3.right * (WalkSpeed * i * 0.02f)));
            Assert.That(closest < rider.Unit.Radius + _person.Radius + charge.FindProperty("_hitMargin").floatValue, Is.EqualTo(hits));
        }
        #endregion

        #region FlailHitsEveryoneAround - 광전사: 0.7초 사슬을 푼 뒤, 둘레 2.6m 안의 사람이 앞이든 뒤든 한 바퀴(1초)에 한 번씩 다 맞음(8). 그 밖의 사람은 안 맞음
        [Test]
        public void FlailHitsEveryoneAround()
        {
            // 앞·옆·뒤에 붙은 셋과 안 닿는 하나
            FieldUnitController[] around = { _person, AddPerson(new Vector3(2f, 0f, 2f)), AddPerson(Vector3.forward * 4f) };
            FieldUnitController away = AddPerson(new Vector3(-3.5f, 0f, 2f));
            EnemyController berserker = SpawnOrc("OrcBerserker", Vector3.forward * 2f);
            RunUntil(berserker, "철퇴 돌리기 · 사슬 풀기", Notice);
            Run(0.6f);
            Assert.That(around.Select(person => person.Hp), Is.All.EqualTo(PersonHp));
            RunUntil(berserker, "철퇴 돌리기 · 돌리며 걸어가기", 0.2f);
            Run(1f);
            Assert.That(around.Select(person => person.Hp), Is.All.EqualTo(PersonHp - berserker.Monster.Damage));
            Run(4f);
            Assert.That(around.Select(person => person.Hp), Is.All.EqualTo(PersonHp - berserker.Monster.Damage * 5f));
            Assert.That(away.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region FlailGetsFasterWhenHurt - 맞아서 체력이 줄수록 철퇴가 빨라짐: 다섯 바퀴 돌 시간에 바닥이면 여덟 바퀴
        /// <param name="hp">남은 체력 비율</param>
        /// <param name="hits">5초 동안 맞는 수</param>
        [TestCase(1f, 5)]
        [TestCase(0.01f, 8)]
        public void FlailGetsFasterWhenHurt(float hp, int hits)
        {
            // 사람에 붙은 광전사
            EnemyController berserker = SpawnOrc("OrcBerserker", Vector3.forward * 2f);
            RunUntil(berserker, "철퇴 돌리기 · 돌리며 걸어가기", 1.2f);
            berserker.Unit.TakeDamage(berserker.Unit.MaxHp * (1f - hp), _person);
            Run(5f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - berserker.Monster.Damage * hits).Within(berserker.Monster.Damage * 0.5f));
        }
        #endregion

        #region BoundBerserkerDropsTheFlail - 발이 묶이면(구속·빙결) 바로 철퇴가 멎어 아무도 안 맞고, 풀려나면 다시 사슬 풀기부터 해서 돌림
        /// <param name="status">거는 상태 이상</param>
        /// <param name="seconds">그 상태 이상이 가는 시간 (초)</param>
        /// <param name="after">풀려난 뒤 다시 사슬을 풀기까지 (초, 적어도)</param>
        [TestCase(FieldStatus.Root, 3f, 0f)]
        [TestCase(FieldStatus.Freeze, 2f, 0.9f)]
        public void BoundBerserkerDropsTheFlail(FieldStatus status, float seconds, float after)
        {
            // 사람에 붙어 철퇴를 돌리는 광전사
            EnemyController berserker = SpawnOrc("OrcBerserker", Vector3.forward * 2f);
            RunUntil(berserker, "철퇴 돌리기 · 돌리며 걸어가기", 1.2f);
            Pass(1.5f);
            // 묶이기 전 사람 체력
            float before = _person.Hp;
            berserker.Unit.ApplyStatus(status, _person);
            Pass(seconds + after - 0.1f);
            Assert.That(berserker.DebugDoing, Is.EqualTo("철퇴 돌리기 · 멎기"));
            Pass(0.3f);
            Assert.That(berserker.DebugDoing, Is.EqualTo("철퇴 돌리기 · 사슬 풀기"));
            Assert.That(_person.Hp, Is.EqualTo(before));
            Pass(1.7f);
            Assert.That(berserker.DebugDoing, Is.EqualTo("철퇴 돌리기 · 돌리며 걸어가기"));
            Assert.That(_person.Hp, Is.LessThan(before));
        }
        #endregion

        #region SlowedFlailKeepsSpinning - 진흙과 감전은 철퇴를 느리게만 함
        /// <param name="status">거는 상태 이상</param>
        [TestCase(FieldStatus.Mud)]
        [TestCase(FieldStatus.Shock)]
        public void SlowedFlailKeepsSpinning(FieldStatus status)
        {
            // 사람에 붙어 철퇴를 돌리는 광전사
            EnemyController berserker = SpawnOrc("OrcBerserker", Vector3.forward * 2f);
            RunUntil(berserker, "철퇴 돌리기 · 돌리며 걸어가기", 1.2f);
            berserker.Unit.ApplyStatus(status, _person);
            Run(6f);
            // 맞은 수
            int hits = Mathf.RoundToInt((PersonHp - _person.Hp) / berserker.Monster.Damage);
            Assert.That(hits, Is.InRange(3, 4));
            Assert.That(berserker.DebugDoing, Is.EqualTo("철퇴 돌리기 · 돌리며 걸어가기"));
        }
        #endregion

        #region DrumRousesThePack - 주술사: 싸움이 시작되면 맨 먼저 0.7초 북을 들었다가 침. 치는 순간 20m 안의 같은 무리가 자기까지 다 빨라지고 표시가 켜짐. 먼 오크와 다른 무리는 못 들음. 북을 내리면 룬을 그리고, 효과가 끝나면 다시 북부터
        [Test]
        public void DrumRousesThePack()
        {
            // 주술사, 가까운 전사, 너무 먼 전사, 다른 무리의 전사
            EnemyController shaman = SpawnOrc("OrcShaman", Vector3.forward * 12f);
            EnemyController near = SpawnOrc("OrcWarrior", new Vector3(6f, 0f, 14f));
            EnemyController far = SpawnOrc("OrcWarrior", Vector3.forward * 35f);
            EnemyController other = Spawn(Prefabs + "OrcWarrior", Data + "OrcWarrior", new Vector3(-6f, 0f, 14f), 2);
            RunUntil(shaman, "북 치기 · 북 들기", Notice);
            Run(0.6f);
            Assert.That(_enemies.Any(enemy => enemy.Unit.HearsDrum), Is.False);
            RunUntil(shaman, "북 치기 · 북 치기", 0.2f);
            foreach (EnemyController enemy in _enemies)
            {
                // 북소리를 들었어야 하는지
                bool hears = enemy == shaman || enemy == near;
                Assert.That(enemy.Unit.HearsDrum, Is.EqualTo(hears));
                Assert.That(enemy.Unit.MoveScale, Is.EqualTo(hears ? DrumSpeed : 1f));
                Assert.That(enemy.Unit.AttackRate, Is.EqualTo(hears ? DrumSpeed : 1f));
                Assert.That(enemy.transform.Find("Visual/DrumMark").gameObject.activeSelf, Is.EqualTo(hears));
            }
            RunUntil(shaman, "북 치기 · 북 내리기", 0.7f);
            RunUntil(shaman, "룬 그려 주문 쓰기 · 허공에 룬 그리기", 1.1f);
            Pass(DrumSeconds - 2f);
            Assert.That(shaman.DebugDoing, Does.StartWith("룬 그려 주문 쓰기"));
            Assert.That(near.Unit.HearsDrum, Is.True);
            Pass(2.5f);
            Assert.That(near.Unit.HearsDrum, Is.False);
            Assert.That(near.transform.Find("Visual/DrumMark").gameObject.activeSelf, Is.False);
            Assert.That(shaman.DebugDoing, Does.StartWith("북 치기"));
        }
        #endregion

        #region DrumAndStatuses - 북의 효과는 상태 이상에 곱해져서 묶이거나 언 몸은 그대로 못 움직임. 쓰러지면 없어지고 다시 일어나도 안 남음
        /// <param name="status">같이 걸린 상태 이상</param>
        /// <param name="move">이동 빠르기 배율</param>
        /// <param name="attack">공격 빠르기 배율</param>
        [TestCase(FieldStatus.None, DrumSpeed, DrumSpeed)]
        [TestCase(FieldStatus.Mud, 0.5f * DrumSpeed, 0.5f * DrumSpeed)]
        [TestCase(FieldStatus.Root, 0f, DrumSpeed)]
        [TestCase(FieldStatus.Freeze, 0f, 0f)]
        public void DrumAndStatuses(FieldStatus status, float move, float attack)
        {
            // 북소리를 들은 전사
            EnemyController warrior = SpawnOrc("OrcWarrior", Vector3.forward * 60f);
            warrior.Unit.HearDrum(DrumSpeed, DrumSeconds);
            warrior.Unit.ApplyStatus(status, _person);
            Assert.That(warrior.Unit.MoveScale, Is.EqualTo(move).Within(0.0001f));
            Assert.That(warrior.Unit.AttackRate, Is.EqualTo(attack).Within(0.0001f));
            Kill(warrior);
            Assert.That(warrior.transform.Find("Visual/DrumMark").gameObject.activeSelf, Is.False);
            warrior.Revive(_field, warrior.transform.position);
            Assert.That(warrior.Unit.HearsDrum, Is.False);
            Assert.That((warrior.Unit.MoveScale, warrior.Unit.AttackRate), Is.EqualTo((1f, 1f)));
        }
        #endregion

        #region FreezingEndsTheDrum - 북소리를 들은 오크가 얼면 북의 효과가 바로 풀려서 녹은 뒤에도 안 빨라짐. 얼어 있는 동안 친 북은 못 들음
        [Test]
        public void FreezingEndsTheDrum()
        {
            // 북소리를 들은 전사와 그 표시
            EnemyController warrior = SpawnOrc("OrcWarrior", Vector3.forward * 60f);
            GameObject mark = warrior.transform.Find("Visual/DrumMark").gameObject;
            warrior.Unit.HearDrum(DrumSpeed, DrumSeconds);
            Assert.That(mark.activeSelf, Is.True);
            warrior.Unit.ApplyStatus(FieldStatus.Freeze, _person);
            Assert.That(mark.activeSelf, Is.False);
            warrior.Unit.HearDrum(DrumSpeed, DrumSeconds);
            Assert.That(warrior.Unit.HearsDrum, Is.False);
            Pass(2.1f);
            Assert.That((warrior.Unit.MoveScale, warrior.Unit.AttackRate), Is.EqualTo((1f, 1f)));
            warrior.Unit.HearDrum(DrumSpeed, DrumSeconds);
            Assert.That(warrior.Unit.MoveScale, Is.EqualTo(DrumSpeed));
        }
        #endregion

        #region DrumKeepsThemFighting - 북의 효과가 남은 동안은 절반이 쓰러져도 안 달아나고, 효과가 끝나면 주술사까지 다 달아남
        [Test]
        public void DrumKeepsThemFighting()
        {
            // 주술사와 전사 셋
            EnemyController shaman = SpawnOrc("OrcShaman", Vector3.forward * 12f);
            EnemyController[] warriors = Enumerable.Range(-1, 3).Select(i => SpawnOrc("OrcWarrior", new Vector3(i * 2f, 0f, 9f))).ToArray();
            RunUntil(shaman, "북 치기 · 북 치기", 1.2f);
            Kill(warriors[0]);
            Kill(warriors[1]);
            Pass(DrumSeconds - 1f);
            Assert.That(Doings(), Has.None.StartsWith("달아나기"));
            Pass(1f + Notice);
            Assert.That(Doings(), Is.All.StartsWith("달아나기"));
        }
        #endregion

        #region FleeingOrcComesBackToTheDrum - 달아나던 오크도 북소리를 들으면 돌아서서 싸우고, 효과가 끝나면 다시 달아남
        [Test]
        public void FleeingOrcComesBackToTheDrum()
        {
            // 하나가 쓰러져 절반이 된 무리
            EnemyController warrior = SpawnOrc("OrcWarrior", Vector3.forward * 9f);
            Kill(SpawnOrc("OrcWarrior", Vector3.forward * 11f));
            RunUntil(warrior, "달아나기 · 돌아서기", Notice);
            warrior.Unit.HearDrum(DrumSpeed, 2f);
            Run(Notice);
            Assert.That(warrior.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            Pass(2f + Notice);
            Assert.That(warrior.DebugDoing, Does.StartWith("달아나기"));
        }
        #endregion

        #region KillingTheShamanStopsTheDrum - 북을 들고 있을 때 주술사를 쓰러뜨리면 아무도 못 들어서, 절반이 되면 달아남
        [Test]
        public void KillingTheShamanStopsTheDrum()
        {
            // 주술사와 전사 셋
            EnemyController shaman = SpawnOrc("OrcShaman", Vector3.forward * 12f);
            EnemyController[] warriors = Enumerable.Range(-1, 3).Select(i => SpawnOrc("OrcWarrior", new Vector3(i * 2f, 0f, 9f))).ToArray();
            RunUntil(shaman, "북 치기 · 북 들기", Notice);
            Run(0.5f);
            Kill(shaman);
            Run(1f);
            Assert.That(warriors.Any(warrior => warrior.Unit.HearsDrum), Is.False);
            Assert.That(Doings(), Has.None.StartsWith("달아나기"));
            Kill(warriors[0]);
            Run(Notice);
            Assert.That(Doings(), Is.All.StartsWith("달아나기"));
        }
        #endregion

        #region OrcsFleeWhenHalved - 역할을 섞은 넷: 하나가 쓰러질 때까지는 싸우고, 둘째가 쓰러지면 역할과 상관없이 다 달아남. 돌리던 철퇴는 다시 늘어뜨림
        [Test]
        public void OrcsFleeWhenHalved()
        {
            // 섞은 무리
            string[] roles = { "OrcWarrior", "OrcWarrior", "OrcHunter", "OrcBerserker" };
            EnemyController[] pack = roles.Select((role, i) => SpawnOrc(role, new Vector3((i - 1.5f) * 2f, 0f, 9f))).ToArray();
            RunUntil(pack[3], "철퇴 돌리기 · 돌리며 걸어가기", 1.2f);
            Run(1f);
            // 철퇴의 쇠공
            Transform ball = pack[3].transform.Find("Visual/Flail/Ball");
            Assert.That(pack[3].FlatDistance(ball.position), Is.GreaterThan(2f));
            Kill(pack[0]);
            Run(Notice);
            Assert.That(Doings(), Has.None.StartsWith("달아나기"));
            Kill(pack[1]);
            Run(Notice);
            Assert.That(Doings(), Is.All.StartsWith("달아나기"));
            Assert.That(pack[3].FlatDistance(ball.position), Is.LessThan(1f));
            Assert.That(_field.InCombat, Is.False);
        }
        #endregion

        #region CombinedRunesAreDrawn - 자기 그림이 없는 결합 룬(필드·지속·구)도 자기 차례에 재료 룬이 그려져서, 룬마다 1초씩 빈 시간 없이 선이 늘어남
        /// <param name="spell">주문 에셋 이름</param>
        [TestCase("FlameBarrier")]
        [TestCase("Fireball")]
        public void CombinedRunesAreDrawn(string spell)
        {
            // 그 주문만 알고 북은 이미 친 주술사
            EnemyController shaman = SpawnOrc("OrcShaman", Vector3.forward * 9f);
            SpellSO data = AssetDatabase.LoadAssetAtPath<SpellSO>($"Assets/Data/Spells/{spell}.asset");
            SetKnown(shaman, null, data);
            shaman.Unit.HearDrum(1f, float.MaxValue);
            RunUntil(shaman, "룬 그려 주문 쓰기 · 허공에 룬 그리기", Notice);
            // 룬 하나에서 그릴 그림, 앞 룬들의 획 수
            var parts = new List<RuneSO>();
            int strokes = 0;
            foreach (RuneSO rune in data.Runes)
            {
                Run(0.5f);
                Assert.That(DrawnLines(shaman), Is.GreaterThan(strokes), rune.name);
                parts.Clear();
                MagicCircleLayoutCalculator.Flatten(rune, parts, 0);
                strokes += parts.Sum(part => part.Strokes.Count);
                Assert.That(DrawnLines(shaman), Is.LessThanOrEqualTo(strokes), rune.name);
                if (rune != data.Runes[^1]) Run(0.5f);
            }
        }
        #endregion

        #region OrcShamanHitsPeople - 오크 주술사가 쓸 줄 아는 주문은 땅에 남는 것까지 다, 서 있는 사람을 맞힘. 같이 붙은 오크는 안 다침
        /// <param name="kind">프리팹에 적힌 차례 (룬 주문부터)</param>
        [Test]
        public void OrcShamanHitsPeople([NUnit.Framework.Range(0, 7)] int kind)
        {
            AddBody(_person);
            // 사람에 붙은 전사, 그 주문만 알고 북은 이미 친 주술사
            EnemyController warrior = SpawnOrc("OrcWarrior", new Vector3(1.2f, 0f, -1f));
            EnemyController shaman = SpawnOrc("OrcShaman", Vector3.forward * 9f);
            KeepOnly(shaman, kind, 8);
            shaman.Unit.HearDrum(1f, float.MaxValue);
            // 전사는 세워 둠
            _enemies.Remove(warrior);
            _extras.Add(warrior.gameObject);
            RunUntil(shaman, "룬 그려 주문 쓰기 · 주문 쓰기", 5.5f);
            Fly(Vector3.zero);
            foreach (SpellFieldController field in Fields()) StepField.Invoke(field, new object[] { Frame });
            Assert.That(_person.Hp, Is.LessThan(PersonHp));
            Assert.That(warrior.Unit.Hp, Is.EqualTo(warrior.Unit.MaxHp));
        }
        #endregion

        #region FieldSpellHitsTheOtherSide - 땅에 남는 주문은 만든 몸의 상대 편만 다침: 사람이 만들면 오크가, 오크가 만들면 사람이
        /// <param name="fromOrc">오크가 만들었는지</param>
        [TestCase(true)]
        [TestCase(false)]
        public void FieldSpellHitsTheOtherSide(bool fromOrc)
        {
            // 사람 발밑에 붙은 오크, 그 자리에 만든 불길
            EnemyController orc = SpawnOrc("OrcWarrior", Vector3.right);
            SpellFieldController fire = Object.Instantiate(AssetDatabase.LoadAssetAtPath<SpellFieldController>("Assets/Prefabs/World/SpellField.prefab"));
            fire.Launch(2f, 8f, 12f, FieldStatus.None, SpellElement.Fire, fromOrc ? orc.Unit : _person, _field, Color.red);
            StepField.Invoke(fire, new object[] { Frame });
            Assert.That(_person.Hp < PersonHp, Is.EqualTo(fromOrc));
            Assert.That(orc.Unit.Hp < orc.Unit.MaxHp, Is.EqualTo(!fromOrc));
        }
        #endregion

        #region OrcsAllocateNothingPerFrame - 휘두르고, 겨누고, 철퇴를 돌리다 멎고, 돌진을 준비하고, 북을 치고 룬을 그리는 동안 새로 할당하는 메모리가 없음 (창·주문이 나가는 프레임과 룬 선을 처음 만드는 때는 뺌)
        [Test]
        public void OrcsAllocateNothingPerFrame()
        {
            // 붙어서 싸우는 셋
            SpawnOrc("OrcWarrior", Vector3.forward * 1.5f);
            SpawnOrc("OrcBoarRider", Vector3.right * 1.5f);
            EnemyController berserker = SpawnOrc("OrcBerserker", Vector3.back * 2f);
            Run(9f);
            Assert.That(() => Run(9f), Is.Not.AllocatingGCMemory());
            berserker.Unit.ApplyStatus(FieldStatus.Root, _person);
            Run(Frame);
            Assert.That(() => Run(1f), Is.Not.AllocatingGCMemory());
            // 사람과 떨어진 사냥꾼과 주술사 (다른 무리)
            EnemyController hunter = Spawn(Prefabs + "OrcHunter", Data + "OrcHunter", Vector3.forward * 9f, 2);
            EnemyController shaman = Spawn(Prefabs + "OrcShaman", Data + "OrcShaman", Vector3.forward * 10f, 3);
            KeepOnly(shaman, 7, 8);
            RunUntil(shaman, "룬 그려 주문 쓰기 · 손 내리기", 9f);
            RunUntil(hunter, "쏘기 · 새 창 꺼내기", 2f);
            RunUntil(hunter, "쏘기 · 겨누기", 1.5f);
            Assert.That(() => Run(0.5f), Is.Not.AllocatingGCMemory());
            hunter.gameObject.SetActive(false);
            _enemies.Remove(hunter);
            _extras.Add(hunter.gameObject);
            shaman.Unit.HearDrum(DrumSpeed, Frame);
            Pass(Notice);
            Assert.That(shaman.DebugDoing, Is.EqualTo("북 치기 · 북 들기"));
            Assert.That(() => Run(4f), Is.Not.AllocatingGCMemory());
            Assert.That(shaman.DebugDoing, Is.EqualTo("룬 그려 주문 쓰기 · 허공에 룬 그리기"));
        }
        #endregion

        #region SpawnOrc - 오크 하나(무리 번호 1)를 놓음
        /// <param name="role">역할 프리팹 이름</param>
        /// <param name="at">자리</param>
        EnemyController SpawnOrc(string role, Vector3 at) => Spawn(Prefabs + role, Data + role, at, 1);
        #endregion

        #region ThrowAtWalker - 겨누기 시작한 사냥꾼이 창을 던질 때까지 사람을 그 속도로 걷게 함
        /// <param name="hunter">사냥꾼</param>
        /// <param name="velocity">걷는 속도 (m/s, 방향 포함)</param>
        void ThrowAtWalker(EnemyController hunter, Vector3 velocity)
        {
            for (float time = 0f; time < 1f && hunter.DebugDoing == "쏘기 · 겨누기"; time += Frame)
            {
                _person.transform.position += velocity * Frame;
                Run(Frame);
            }
        }
        #endregion

        #region Fields - 지금 땅에 남아 있는 주문
        static SpellFieldController[] Fields() => Object.FindObjectsByType<SpellFieldController>(FindObjectsSortMode.None);
        #endregion

        #region Pass - 불러낸 적을 다 그 시간만큼 돌리면서 몸의 시간(상태 이상·북의 효과)도 흐르게 함
        /// <param name="seconds">시간 (초)</param>
        void Pass(float seconds)
        {
            // 한 프레임, 돌릴 프레임 수
            object[] frame = { Frame };
            int frames = Mathf.RoundToInt(seconds / Frame);
            for (int i = 0; i < frames; i++)
            {
                foreach (EnemyController enemy in _enemies) StepUnit.Invoke(enemy.Unit, frame);
                Run(Frame);
            }
        }
        #endregion
    }
}
