using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 고블린의 꾀 (전초기지 밖 무리만): 파티를 멀리서 먼저 보면 수를 견줘 뒤밟기·길목에 숨기·뿔나팔 습격을 함께 고름. 하나라도 들키면 다 같이 싸움
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>시험에서 무리가 사는 곳 (사람에게서 멂)</summary>
        static readonly Vector3 Den = Vector3.forward * 200f;

        #region FewGoblinsTailTheParty - 둘이 다섯을 먼저 보면 하나는 떨어져서 따라가고 맨 끝 하나는 굴에 알리러 감 (싸우는 것으로 안 침). 굴에 닿으면 한 조를 부르고, 한동안은 다시 알리러 안 감
        [Test]
        public void FewGoblinsTailTheParty()
        {
            AddPeople(4);
            List<EnemyController> scouts = SpawnScouts(2, Vector3.forward * 30f, 1);
            // 굴에 알린 것
            var alarms = new List<(EnemyController caller, bool all)>();
            _field.Alarmed += (caller, all) => alarms.Add((caller, all));
            Run(Notice);
            Assert.That(Doings(), Is.EqualTo(new[] { "뒤밟기 · 따라가기", "뒤밟기 · 알리러 가기" }));
            Assert.That(_field.InCombat, Is.False);
            Run(5f);
            Assert.That(alarms, Is.Empty);
            scouts[1].transform.position = Den + Vector3.right * 2f;
            Run(Notice);
            Assert.That(alarms, Is.EqualTo(new[] { (scouts[1], false) }));
            Assert.That(scouts[1].Noticed, Is.Null);
            scouts[1].transform.position = Vector3.forward * 30f;
            Run(Notice);
            Assert.That(Doings(), Is.All.EqualTo("뒤밟기 · 따라가기"));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region TailingOnesFightWhenMet - 뒤를 밟다가 14m 안에서 맞닥뜨리거나, 맞거나, 주문에 닿으면(피해가 없어도) 들켜서 다 같이 싸움
        /// <param name="how">들키는 까닭 (0 맞닥뜨림, 1 맞음, 2 피해 없는 주문)</param>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void TailingOnesFightWhenMet(int how)
        {
            AddPeople(4);
            List<EnemyController> scouts = SpawnScouts(3, Vector3.forward * 30f, 1);
            Run(Notice);
            Assert.That(Doings(), Is.All.StartsWith("뒤밟기"));
            if (how == 0) _person.transform.position = Vector3.forward * 17f;
            else if (how == 1) scouts[2].Unit.TakeDamage(1f, _person);
            else scouts[0].Unit.TakeSpell(0f, FieldStatus.None, SpellElement.Water, _person);
            Run(Notice);
            Assert.That(Doings(), Is.All.StartsWith("기본 행동"));
            Assert.That(scouts.All(scout => scout.Noticed != null && scout.Scheme == WildScheme.None), Is.True);
            Assert.That(_field.InCombat, Is.True);
        }
        #endregion

        #region TiredOnesGoHome - 90초 따라가도 그대로면 그만두고 돌아감. 1분 동안은 보여도 모른 척하지만 맞닥뜨리면 싸우고, 1분이 지나면 다시 뒤를 밟음
        /// <param name="meets">그만둔 다음 맞닥뜨리는지</param>
        [TestCase(false)]
        [TestCase(true)]
        public void TiredOnesGoHome(bool meets)
        {
            AddPeople(4);
            EnemyController scout = SpawnScouts(2, Vector3.forward * 30f, 1)[0];
            Run(88f);
            Assert.That(scout.DebugDoing, Is.EqualTo("뒤밟기 · 따라가기"));
            Run(4f);
            Assert.That(scout.Noticed, Is.Null);
            Run(50f);
            Assert.That(scout.Noticed, Is.Null);
            if (meets)
            {
                _person.transform.position = Vector3.forward * 18f;
                Run(Notice);
                Assert.That(scout.DebugDoing, Does.StartWith("기본 행동 · "));
                Assert.That(_field.InCombat, Is.True);
                return;
            }
            Run(12f);
            Assert.That(scout.DebugDoing, Is.EqualTo("뒤밟기 · 따라가기"));
        }
        #endregion

        #region EvenOddsHideAhead - 넷이 넷을 먼저 보면 파티가 가는 쪽 34m쯤 앞의 길목에 나눠 숨을 자리를 받고 달려감. 다 오면 엎드려 숨어서 모험가가 못 알아챔
        [Test]
        public void EvenOddsHideAhead() => OnTestGround(() =>
        {
            // 평지 가운데에서 +z로 가는 파티, 옆에서 본 고블린
            _person.transform.position = High + Vector3.back * 20f;
            for (int i = 1; i < 4; i++) AddPerson(_person.transform.position + Vector3.right * i);
            List<EnemyController> scouts = SpawnScouts(4, _person.transform.position + new Vector3(24f, 0f, 14f), 1);
            Run(Notice);
            Assert.That(Doings(), Is.All.EqualTo("길목에 숨기 · 길목으로 가기"));
            foreach (EnemyController scout in scouts)
            {
                // 파티에서 숨을 자리까지
                Vector3 way = scout.Hideaway - _person.transform.position;
                Assert.That(way.magnitude, Is.EqualTo(34f).Within(4f));
                Assert.That(Vector3.Angle(way, Vector3.forward), Is.LessThan(20f));
                scout.transform.position = scout.Hideaway;
            }
            Assert.That(scouts.Select(scout => scout.Hideaway).Distinct().Count(), Is.EqualTo(4));
            Run(Notice);
            Assert.That(Doings(), Is.All.EqualTo("길목에 숨기 · 숨기"));
            Assert.That(scouts.All(scout => scout.Unit.Cover == FieldCover.Unnoticed), Is.True);
            Assert.That(_field.InCombat, Is.False);
        });
        #endregion

        #region HiddenOnesSpring - 숨은 고블린은 9m 안으로 오면 덮치고, 곁을 지나쳐 가도 덮침. 멀리서 서성이면 안 덮치고 40초 뒤 그만둠
        /// <param name="walk">파티가 가는 자리 (숨은 데가 z 30)</param>
        /// <param name="springs">덮치는지</param>
        [TestCase(new[] { 22f }, true)]
        [TestCase(new[] { 16f, 14f }, false)]
        [TestCase(new[] { 16f, 8f }, true)]
        public void HiddenOnesSpring(float[] walk, bool springs)
        {
            AddPeople(3);
            List<EnemyController> scouts = SpawnScouts(4, Vector3.forward * 30f, 1);
            Hide(scouts);
            foreach (float z in walk)
            {
                _person.transform.position = Vector3.forward * z;
                Run(Notice);
            }
            Assert.That(scouts.All(scout => scout.Scheme == WildScheme.None && scout.Unit.Cover == FieldCover.Open), Is.EqualTo(springs));
            Assert.That(_field.InCombat, Is.EqualTo(springs));
            if (springs) return;
            Run(41f);
            Assert.That(scouts.All(scout => scout.Noticed == null && scout.Unit.Cover == FieldCover.Open), Is.True);
        }
        #endregion

        #region ManyGoblinsBlowTheHorn - 여덟이 다섯을 먼저 보면 조마다 하나가 2초 뿔나팔을 불고 나머지는 들썩이다가, 다 불면 소리가 들리는 데서 쉬던 고블린까지 다 덤빔
        [Test]
        public void ManyGoblinsBlowTheHorn()
        {
            AddPeople(4);
            List<EnemyController> scouts = SpawnScouts(4, Vector3.forward * 30f, 1);
            scouts.AddRange(SpawnScouts(4, Vector3.forward * 33f, 2));
            // 같은 자리에 살지만 파티 너머에서 쉬는 고블린 (같이 수를 세기엔 멂)
            EnemyController sleeper = SpawnScouts(1, Vector3.back * 20f, 3)[0];
            Settle(sleeper, sleeper.transform.position, HerdKind.Goblin, DayPart.Night, false, 2);
            Run(Notice);
            Assert.That(Doings().Count(doing => doing == "뿔나팔 습격 · 뿔나팔 불기"), Is.EqualTo(2));
            Assert.That(Doings().Count(doing => doing == "뿔나팔 습격 · 들썩이기"), Is.EqualTo(6));
            Run(1.6f);
            Assert.That(scouts.All(scout => scout.Scheme == WildScheme.Raid), Is.True);
            Assert.That(sleeper.Noticed, Is.Null);
            Run(0.5f);
            Assert.That(scouts.All(scout => scout.Scheme == WildScheme.None && scout.Noticed != null), Is.True);
            Assert.That(sleeper.Noticed != null, Is.True);
            Assert.That(_field.InCombat, Is.True);
        }
        #endregion

        #region OnlyTheOnesOutThere - 꾀를 안 쓰고 바로 싸우는 고블린: 사는 곳이 없는 것(던전, 시험용 평지), 굴 앞을 지키던 것, 14m 안에서 본 것. 벌써 싸우는 동료가 있으면 같이 싸움
        [Test]
        public void OnlyTheOnesOutThere()
        {
            AddPeople(4);
            EnemyController dungeon = Spawn(Prefabs + "Goblin", Data + "Goblin", Vector3.forward * 16f, 1);
            Run(Notice);
            Assert.That(dungeon.Scheme, Is.EqualTo(WildScheme.None));
            Assert.That(_field.InCombat, Is.True);
            Kill(dungeon);
            EnemyController guard = Spawn(Prefabs + "Goblin", Data + "Goblin", Vector3.forward * 16f, 2);
            Settle(guard, guard.transform.position, HerdKind.Goblin, DayPart.Day);
            Run(Notice);
            Assert.That(guard.Scheme, Is.EqualTo(WildScheme.None));
            Assert.That(guard.Noticed != null, Is.True);
            EnemyController late = SpawnScouts(1, Vector3.forward * 30f, 3)[0];
            Run(Notice);
            Assert.That(late.Noticed != null, Is.True);
            Assert.That(late.Scheme, Is.EqualTo(WildScheme.None));
            Kill(guard);
            Kill(late);
            EnemyController close = SpawnScouts(1, Vector3.forward * 13f, 4)[0];
            Run(Notice);
            Assert.That(close.Scheme, Is.EqualTo(WildScheme.None));
            Assert.That(close.Noticed != null, Is.True);
        }
        #endregion

        #region SchemingAllocatesNothingPerFrame - 뒤를 밟고, 숨고, 뿔나팔을 부는 동안 새로 할당하는 메모리가 없음
        [Test]
        public void SchemingAllocatesNothingPerFrame()
        {
            AddPeople(4);
            SpawnScouts(2, Vector3.forward * 30f, 1);
            Run(1f);
            Assert.That(Doings()[0], Is.EqualTo("뒤밟기 · 따라가기"));
            Assert.That(() => Run(2f), Is.Not.AllocatingGCMemory());
            foreach (EnemyController scout in _enemies.ToArray()) Kill(scout);
            Hide(SpawnScouts(4, Vector3.forward * 30f, 2));
            Assert.That(() => Run(2f), Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region Hide - 길목에 숨기로 한 고블린을 숨을 자리에 데려다 놓고 숨을 때까지 돌림 (시험에서는 걷지 않음)
        /// <param name="scouts">고블린</param>
        void Hide(List<EnemyController> scouts)
        {
            Run(Notice);
            foreach (EnemyController scout in scouts) scout.transform.position = scout.Hideaway;
            Run(Notice);
            Assert.That(scouts.Select(scout => scout.DebugDoing), Is.All.EqualTo("길목에 숨기 · 숨기"));
        }
        #endregion

        #region AddPeople - 사람 옆에 모험가를 나란히 세움
        /// <param name="count">수</param>
        void AddPeople(int count)
        {
            for (int i = 1; i <= count; i++) AddPerson(Vector3.right * (i * 1.5f));
        }
        #endregion

        #region SpawnScouts - 굴에서 멀리 나온 정찰조를 옆으로 나란히 놓음
        /// <param name="count">수</param>
        /// <param name="at">첫 고블린 자리</param>
        /// <param name="pack">무리 번호</param>
        List<EnemyController> SpawnScouts(int count, Vector3 at, int pack)
        {
            // 놓은 고블린
            var scouts = new List<EnemyController>();
            for (int i = 0; i < count; i++)
            {
                EnemyController scout = Spawn(Prefabs + "Goblin", Data + "Goblin", at + Vector3.right * (i * 1.5f), pack);
                // 거기서 하는 일
                HauntEntry haunt = Haunt(HerdKind.Goblin, DayPart.Day, false, 1);
                scout.Settle(Den, scout.transform.position, scout.transform.position, haunt, haunt.Pace);
                scouts.Add(scout);
            }
            return scouts;
        }
        #endregion
    }
}
