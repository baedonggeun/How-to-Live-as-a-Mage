using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 크리스탈 웜: 땅속에서 발소리를 쫓아와 발밑에서 솟음(멈추면 못 찾음, 방향을 바꾸거나 서면 피함), 바위가 떨어진 자리로 솟음, 체력 1/4이면 땅속으로 달아남
    public sealed partial class EnemyGimmickTests
    {
        #region WormHearsFootsteps - 땅속의 웜은 서 있는 사람을 못 찾고, 뛰는 소리는 22m, 걷는 소리는 10m에서 듣고, 앉아 걷는 소리는 6m에서도 못 들음
        /// <param name="speed">걷는 빠르기 (m/s)</param>
        /// <param name="distance">웜까지 거리 (m)</param>
        /// <param name="hears">들리는지</param>
        [TestCase(0f, 3f, false)]
        [TestCase(8f, 22f, true)]
        [TestCase(WalkSpeed, 10f, true)]
        [TestCase(WalkSpeed, 16f, false)]
        [TestCase(2.6f, 6f, false)]
        public void WormHearsFootsteps(float speed, float distance, bool hears)
        {
            // 땅속의 웜
            EnemyController worm = SpawnPortal("CrystalWorm", Vector3.forward * distance);
            Run(Notice);
            Assert.That(worm.DebugDoing, Is.EqualTo("숨어 있기 · 땅속"));
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Inside));
            WalkPerson(Vector3.right * speed, 0.8f);
            Assert.That(worm.DebugDoing.StartsWith("땅속에서 솟기", System.StringComparison.Ordinal), Is.EqualTo(hears));
        }
        #endregion

        #region WormBitesWhoKeepsWalking - 곧게 걷는 사람: 발밑을 1초 흔든 다음 솟아 한 번 물고(32) 바깥으로 밀어내고, 드러난 채 2.5초 멈칫함
        [Test]
        public void WormBitesWhoKeepsWalking()
        {
            // 등 뒤의 웜, 사람이 밀린 거리·방향
            EnemyController worm = SpawnPortal("CrystalWorm", Vector3.back * 8f);
            Vector3 pushed = Vector3.zero;
            _person.Pushed += offset => pushed += offset;
            WalkPersonUntil(worm, "땅속에서 솟기 · 발밑 흔들기", Vector3.forward * WalkSpeed, 6f);
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Inside));
            WalkPerson(Vector3.forward * WalkSpeed, 0.9f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            WalkPersonUntil(worm, "땅속에서 솟기 · 솟아 물기", Vector3.forward * WalkSpeed, 0.2f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - worm.Monster.Damage));
            Assert.That(pushed.magnitude, Is.EqualTo(2f).Within(0.01f));
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Open));
            RunUntil(worm, "땅속에서 솟기 · 멈칫하기", 0.4f);
            Run(2.3f);
            Assert.That(worm.DebugDoing, Is.EqualTo("땅속에서 솟기 · 멈칫하기"));
            RunUntil(worm, "땅속에서 솟기 · 파고들기", 0.4f);
            // 솟을 때 들은 발소리로 한 번 더 쫓지만 (시험에서는 게임 시간이 멈춰 있어 안 잊음) 서 있는 사람이라 놓침
            RunUntil(worm, "숨어 있기 · 땅속", 2f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - worm.Monster.Damage));
        }
        #endregion

        #region WormMissesWhoStops - 발밑이 흔들릴 때 멈춰 서거나 옆으로 꺾으면 안 물림
        /// <param name="aside">옆으로 꺾어 걷는지 (아니면 멈춤)</param>
        [TestCase(false)]
        [TestCase(true)]
        public void WormMissesWhoStops(bool aside)
        {
            // 등 뒤의 웜
            EnemyController worm = SpawnPortal("CrystalWorm", Vector3.back * 8f);
            WalkPersonUntil(worm, "땅속에서 솟기 · 발밑 흔들기", Vector3.forward * WalkSpeed, 6f);
            WalkPerson(aside ? Vector3.right * WalkSpeed : Vector3.zero, 1.5f);
            Assert.That(worm.DebugDoing, Is.EqualTo("땅속에서 솟기 · 멈칫하기"));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region StoppedPersonIsLost - 쫓아오는 동안 멈춰 서면 1초 뒤 놓치고 땅속에 그대로 있음 (전투도 끝남)
        [Test]
        public void StoppedPersonIsLost()
        {
            // 멀리서 듣고 쫓아오는 웜
            EnemyController worm = SpawnPortal("CrystalWorm", Vector3.back * 12f);
            WalkPersonUntil(worm, "땅속에서 솟기 · 땅속으로 쫓아가기", Vector3.right * 8f, 2f);
            Assert.That(_field.InCombat, Is.True);
            Run(1.2f);
            Assert.That(worm.DebugDoing, Is.EqualTo("숨어 있기 · 땅속"));
            Run(5f);
            Assert.That(worm.DebugDoing, Is.EqualTo("숨어 있기 · 땅속"));
            Assert.That(_field.InCombat, Is.False);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region RockLuresTheWorm - 바위가 떨어지면 그리로 가서 솟음: 가는 동안 가까이에서 걷는 사람이 있어도 바위로 감. 다른 원소에는 안 감
        /// <param name="element">떨어진 주문의 원소</param>
        /// <param name="lures">거기서 솟는지</param>
        [TestCase(SpellElement.Earth, true)]
        [TestCase(SpellElement.Water, false)]
        [TestCase(SpellElement.Air, false)]
        public void RockLuresTheWorm(SpellElement element, bool lures)
        {
            // 땅속의 웜, 바위가 떨어질 자리
            EnemyController worm = SpawnPortal("CrystalWorm", Vector3.back * 9f);
            Vector3 rock = new(20f, 0f, -9f);
            Run(Notice);
            _field.ReportSpellLanded(rock, element);
            Run(Notice);
            Assert.That(worm.DebugDoing, Is.EqualTo(lures ? "땅속에서 솟기 · 땅속으로 쫓아가기" : "숨어 있기 · 땅속"));
            if (!lures) return;
            WalkPersonUntil(worm, "땅속에서 솟기 · 솟아 물기", Vector3.forward * WalkSpeed, 5f);
            Assert.That(worm.FlatDistance(rock), Is.LessThan(0.01f));
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Open));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region RockCatchesTheWormMidChase - 사람을 쫓아오던 웜도 바위가 떨어지면 그리로 돌아섬
        [Test]
        public void RockCatchesTheWormMidChase()
        {
            // 쫓아오는 웜, 바위가 떨어질 자리
            EnemyController worm = SpawnPortal("CrystalWorm", Vector3.back * 12f);
            Vector3 rock = new(-14f, 0f, -12f);
            WalkPersonUntil(worm, "땅속에서 솟기 · 땅속으로 쫓아가기", Vector3.right * 8f, 2f);
            _field.ReportSpellLanded(rock, SpellElement.Earth);
            WalkPersonUntil(worm, "땅속에서 솟기 · 솟아 물기", Vector3.right * 8f, 5f);
            Assert.That(worm.FlatDistance(rock), Is.LessThan(0.01f));
        }
        #endregion

        #region BuriedWormCannotBeFound - 땅속에 있는 동안은 범위에도 조준에도 안 걸리고, 솟은 다음에는 걸림
        [Test]
        public void BuriedWormCannotBeFound()
        {
            // 땅속의 웜, 둘레의 적
            EnemyController worm = SpawnPortal("CrystalWorm", Vector3.forward * 4f);
            var found = new List<FieldUnitController>();
            Run(Notice);
            _field.FindInRadius(FieldTeam.Enemy, worm.transform.position, 5f, found);
            Assert.That(found, Is.Empty);
            Assert.That(_field.Nearest(FieldTeam.Enemy, Vector3.zero, 20f), Is.Null);
            _field.ReportSpellLanded(worm.transform.position, SpellElement.Earth);
            RunUntil(worm, "땅속에서 솟기 · 멈칫하기", 2f);
            _field.FindInRadius(FieldTeam.Enemy, worm.transform.position, 5f, found);
            Assert.That(found, Has.Count.EqualTo(1));
        }
        #endregion

        #region WoundedWormDigsAway - 체력이 1/4까지 줄면 0.7초 파고들어 땅속으로 멀어짐
        [Test]
        public void WoundedWormDigsAway() => OnTestGround(() =>
        {
            _person.transform.position = High;
            // 바위에 끌려 솟은 웜
            EnemyController worm = SpawnPortal("CrystalWorm", High + Vector3.forward * 6f);
            _field.ReportSpellLanded(worm.transform.position, SpellElement.Earth);
            RunUntil(worm, "땅속에서 솟기 · 멈칫하기", 2f);
            worm.Unit.TakeDamage(worm.Unit.MaxHp * 0.76f, _person);
            RunUntil(worm, "달아나기 · 파고들기", Notice);
            Run(0.5f);
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Open));
            RunUntil(worm, "달아나기 · 달아나기", 0.3f);
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Inside));
            // 달아나기 시작한 거리 (m)
            float before = worm.FlatDistance(High);
            Run(3f);
            Assert.That(worm.FlatDistance(High), Is.GreaterThan(before + 10f));
            Assert.That(_field.InCombat, Is.False);
        });
        #endregion

        #region WormAllocatesNothingPerFrame - 숨어 있고, 쫓아가고, 흔들고, 솟았다가 파고드는 동안 새로 할당하는 메모리가 없음 (처음 한 바퀴는 준비로 뺌)
        [Test]
        public void WormAllocatesNothingPerFrame()
        {
            // 땅속의 웜
            EnemyController worm = SpawnPortal("CrystalWorm", Vector3.forward * 6f);
            _field.ReportSpellLanded(Vector3.zero, SpellElement.Earth);
            RunUntil(worm, "땅속에서 솟기 · 파고들기", 6f);
            Run(1f);
            _field.ReportSpellLanded(Vector3.forward * 12f, SpellElement.Earth);
            Assert.That(() => Run(9f), Is.Not.AllocatingGCMemory());
            Assert.That(worm.DebugDoing, Is.EqualTo("숨어 있기 · 땅속"));
        }
        #endregion

        #region WalkPerson - 사람을 그 속도로 걷게 하면서 돌림 (한 걸음마다 발소리가 남)
        /// <param name="velocity">걷는 속도 (m/s, 방향 포함. 0이면 서 있음)</param>
        /// <param name="seconds">시간 (초)</param>
        void WalkPerson(Vector3 velocity, float seconds)
        {
            // 한 프레임, 돌릴 프레임 수
            object[] frame = { Frame };
            int frames = Mathf.RoundToInt(seconds / Frame);
            for (int i = 0; i < frames; i++)
            {
                _person.transform.position += velocity * Frame;
                StepUnit.Invoke(_person, frame);
                Run(Frame);
            }
        }
        #endregion

        #region WalkPersonUntil - 그 적이 그 일을 할 때까지 사람을 걷게 함 (시간 안에 안 하면 실패)
        /// <param name="enemy">볼 적</param>
        /// <param name="doing">기다릴 일 (기믹 · 단계)</param>
        /// <param name="velocity">걷는 속도 (m/s, 방향 포함)</param>
        /// <param name="limit">최대 시간 (초)</param>
        void WalkPersonUntil(EnemyController enemy, string doing, Vector3 velocity, float limit)
        {
            for (float time = 0f; time < limit + Frame * 0.5f; time += Frame)
            {
                WalkPerson(velocity, Frame);
                if (enemy.DebugDoing == doing) return;
            }
            Assert.Fail($"{limit}초 안에 '{doing}'을 안 함 (지금: {enemy.DebugDoing})");
        }
        #endregion
    }
}
