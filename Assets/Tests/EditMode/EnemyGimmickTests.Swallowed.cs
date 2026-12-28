using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 몬스터 몸속에 갇힌 사람: 삼킨 몬스터 말고는 안 노리고 안 때림 (마법사를 먼저 노리는 고블린, 시전하는 사람을 노리는 변이 짐승, 막 때리려던 적, 달려들던 늑대). 풀려나면 다시 노림. 거미줄에 감겨 가만히 있는 사람도 같음
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>마법사부터 노리는 적인지 (게임에서는 태어날 때 고블린마다 15%로 정해짐)</summary>
        static readonly FieldInfo FocusesMage = typeof(EnemyController).GetField("_focusMage", BindingFlags.Instance | BindingFlags.NonPublic);

        #region MageHunterLeavesTheSwallowed - 마법사를 먼저 노리는 고블린: 모험가가 더 가까워도 마법사를 노리다가, 마법사가 몸속에 갇히면 모험가를 노리고, 풀려나면 다시 마법사를 노림
        /// <param name="role">고블린 역할</param>
        [TestCase("Goblin")]
        [TestCase("GoblinSoldier")]
        [TestCase("GoblinArcher")]
        [TestCase("GoblinShaman")]
        [TestCase("Hobgoblin")]
        public void MageHunterLeavesTheSwallowed(string role)
        {
            // 고블린 옆의 모험가 (마법사는 그보다 멂)
            FieldUnitController near = AddPerson(Vector3.forward * 10f);
            EnemyController goblin = SpawnGoblin(role, Vector3.forward * 8f);
            FocusesMage.SetValue(goblin, true);
            Run(1f);
            Assert.That(goblin.Target, Is.EqualTo(_person));
            Swallow();
            Run(1f);
            Assert.That(goblin.Target, Is.EqualTo(near));
            _person.Free(Vector3.zero);
            Run(1f);
            Assert.That(goblin.Target, Is.EqualTo(_person));
        }
        #endregion

        #region MageHunterGivesUpTheSwallowed - 남은 사람이 슬라임에게 삼켜진 마법사뿐이면, 마법사를 먼저 노리는 고블린도 바로 옆에서 그만두고 안 때림
        [Test]
        public void MageHunterGivesUpTheSwallowed()
        {
            // 마법사 바로 뒤의 고블린, 앞의 슬라임
            EnemyController goblin = SpawnGoblin("Goblin", Vector3.back * 1.2f);
            FocusesMage.SetValue(goblin, true);
            SwallowPerson();
            // 삼켜진 다음 고블린에게 맞은 횟수
            int hits = 0;
            _person.Damaged += (_, _, source) =>
            {
                if (source == goblin.Unit) hits++;
            };
            Run(6f);
            Assert.That(_person.IsHeld, Is.True);
            Assert.That(hits, Is.Zero);
            Assert.That(goblin.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
        }
        #endregion

        #region SwingMissesTheSwallowed - 막 때리려던 순간에 그 사람이 몸속에 갇히면 헛침
        [Test]
        public void SwingMissesTheSwallowed()
        {
            // 사람에 붙은 고블린
            EnemyController goblin = SpawnGoblin("Goblin", Vector3.back * 1.2f);
            FocusesMage.SetValue(goblin, false);
            RunUntil(goblin, "기본 행동 · 때릴 준비", Notice + Frame);
            Swallow();
            Run(3f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region SwingMissesTheStillWebbed - 거미줄을 스스로 풀던 사람: 계속 풀면 막 때리려던 적에게 맞고, 그치고 가만히 있으면 헛침
        /// <param name="keepsOn">계속 푸는지</param>
        [TestCase(true)]
        [TestCase(false)]
        public void SwingMissesTheStillWebbed(bool keepsOn)
        {
            // 감긴 사람에 붙은 고블린
            EnemyController goblin = SpawnGoblin("Goblin", Vector3.back * 1.2f);
            FocusesMage.SetValue(goblin, false);
            CocoonController cocoon = WrapPerson();
            cocoon.Struggle(true);
            RunUntil(goblin, "기본 행동 · 때릴 준비", 1f);
            cocoon.Struggle(keepsOn);
            Run(1f);
            Assert.That(_person.Hp < PersonHp, Is.EqualTo(keepsOn));
        }
        #endregion

        #region MutantLeavesTheSwallowedCaster - 변이 짐승: 플레이어가 몸속에서 주문을 그려도 싸우던 모험가를 두고 가지 않음. 풀려나면 다시 플레이어를 노림
        [Test]
        public void MutantLeavesTheSwallowedCaster() => OnTestGround(() =>
        {
            // 멀리 선 모험가와 거기 붙은 변이 짐승
            FieldUnitController near = AddPerson(High + Vector3.forward * 10f);
            EnemyController mutant = SpawnMutant(Vector3.forward * 11.2f);
            Swallow();
            _casting = true;
            Run(2f);
            Assert.That(mutant.DebugDoing, Does.StartWith("기본 행동"));
            Assert.That(mutant.Target, Is.EqualTo(near));
            _person.Free(High);
            RunUntil(mutant, "시전하는 사람 노리기 · 달려가기", Notice);
        });
        #endregion

        #region MutantSwingMissesTheSwallowed - 변이 짐승이 때릴 준비를 하는 사이에 플레이어가 몸속에 갇히면 헛침
        [Test]
        public void MutantSwingMissesTheSwallowed() => OnTestGround(() =>
        {
            // 플레이어에 붙은 변이 짐승
            EnemyController mutant = SpawnMutant(Vector3.forward * 1.2f);
            _casting = true;
            RunUntil(mutant, "시전하는 사람 노리기 · 준비", Notice + Frame);
            Swallow();
            RunUntil(mutant, "시전하는 사람 노리기 · 때리기", 0.8f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        });
        #endregion

        #region LungingWolfLeavesTheSwallowed - 달려드는 사이에 그 사람이 몸속에 갇히면 늑대는 안 물고 빠짐
        [Test]
        public void LungingWolfLeavesTheSwallowed()
        {
            // 등 뒤에 바짝 선 늑대
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.back * 1.5f, 1);
            RunUntil(wolf, "둘러싸기 · 달려들기", 6f);
            Swallow();
            Run(Frame);
            Assert.That(wolf.DebugDoing, Is.EqualTo("둘러싸기 · 빠지기"));
            Run(2f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region NobodyElseHurtsTheSwallowed - 붙어서 때리는 몬스터마다: 싸우는 사이사이에 갇혔다 풀려나기를 되풀이해도(준비·달려들기·후딜 어디서든 걸리게 드러나 있는 시간을 바꿔 가며) 갇힌 동안은 한 번도 안 맞음. 플레이어는 내내 주문을 그리고, 마법사를 먼저 노릴 수 있는 종은 그렇게 태어난 것으로 봄
        /// <param name="kind">프리팹 이름</param>
        /// <param name="distance">등 뒤에 놓는 거리 (m)</param>
        [TestCase("Wolf", 1.5f)]
        [TestCase("Boar", 0.9f)]
        [TestCase("Leopard", 1.1f)]
        [TestCase("Mutant", 1.2f)]
        [TestCase("Goblin", 1.2f)]
        [TestCase("GoblinSoldier", 1.2f)]
        [TestCase("Hobgoblin", 1.5f)]
        [TestCase("OrcWarrior", 1.6f)]
        [TestCase("OrcBerserker", 1.6f)]
        [TestCase("Owlbear", 1.8f)]
        [TestCase("GoblinChief", 1.8f)]
        public void NobodyElseHurtsTheSwallowed(string kind, float distance) => OnTestGround(() =>
        {
            // 옆에 선 모험가와 등 뒤의 몬스터
            _person.transform.SetPositionAndRotation(High, Quaternion.identity);
            _field.CastingSource = () => true;
            AddPerson(High + Vector3.right * 3f);
            EnemyController enemy = Spawn(Prefabs + kind, Data + kind, High + Vector3.back * distance, 1);
            FocusesMage.SetValue(enemy, enemy.Monster.MageFocusChance > 0f);
            AssertHitsOnlyInTheOpen(High);
        });
        #endregion

        #region EagleMissesTheSwallowed - 독수리도: 내리꽂는 사이사이에 갇혔다 풀려나기를 되풀이해도 갇혀 있는 동안에는 안 맞음
        [Test]
        public void EagleMissesTheSwallowed()
        {
            NestedEagle(12f);
            AssertHitsOnlyInTheOpen(Vector3.zero);
        }
        #endregion

        #region AssertHitsOnlyInTheOpen - 그 자리에서 드러나 있는 시간을 바꿔 가며 갇혔다 풀려나기를 되풀이함: 드러나 있을 때만 맞아야 함
        /// <param name="at">풀려나는 자리</param>
        void AssertHitsOnlyInTheOpen(Vector3 at)
        {
            // 드러나 있을 때와 갇혀 있을 때 맞은 횟수
            int open = 0;
            int inside = 0;
            _person.Damaged += (person, _, _) =>
            {
                if (person.IsHeld) inside++;
                else open++;
            };
            for (float free = 1f; free < 5f; free += 0.25f)
            {
                Run(free);
                Swallow();
                Run(1.5f);
                _person.Free(at);
                _person.Heal(PersonHp);
            }
            Assert.That(open, Is.Positive);
            Assert.That(inside, Is.Zero);
        }
        #endregion

        #region Swallow - 사람을 선 자리에서 몸속에 가둠 (가두기만 하는 몸이라 체력은 안 깎임)
        void Swallow()
        {
            // 가두는 몸
            FieldUnitController belly = new GameObject("Belly").AddComponent<FieldUnitController>();
            _extras.Add(belly.gameObject);
            belly.transform.position = _person.transform.position;
            belly.Init(PersonHp);
            Assert.That(_person.Hold(belly, belly.transform), Is.True);
        }
        #endregion
    }
}
