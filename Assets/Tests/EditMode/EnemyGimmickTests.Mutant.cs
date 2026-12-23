using NUnit.Framework;
using UnityEngine;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 변이 짐승: 주문을 쓰는 플레이어 노리기(준비 → 때리기 → 후딜, 취소, 비키기), 주문이 떨어진 자리로 몰려가기
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>플레이어가 주문을 쓰는 중인지 (시험이 켜고 끔)</summary>
        bool _casting;

        #region MutantHuntsTheCaster - 옆의 모험가와 싸우다가, 플레이어가 주문을 쓰면 그 모험가를 두고 플레이어를 노림: 0.7초 준비 뒤 때리고(11) 1초 쉬고 되풀이. 주문을 그만두면 기본 행동
        [Test]
        public void MutantHuntsTheCaster() => OnTestGround(() =>
        {
            // 멀리 선 모험가와 거기 붙은 변이 짐승
            FieldUnitController near = AddPerson(High + Vector3.forward * 10f);
            EnemyController mutant = SpawnMutant(Vector3.forward * 11.2f);
            RunUntil(mutant, "기본 행동 · 때릴 준비", Notice + Frame);
            Assert.That(mutant.Target, Is.EqualTo(near));
            _casting = true;
            RunUntil(mutant, "시전하는 사람 노리기 · 달려가기", Notice);
            // 노리기 시작할 때 모험가 체력
            float hp = near.Hp;
            Run(2f);
            Assert.That(near.Hp, Is.EqualTo(hp));
            Assert.That(_field.InCombat, Is.True);
            mutant.transform.position = High + Vector3.forward * 1.2f;
            RunUntil(mutant, "시전하는 사람 노리기 · 준비", Frame);
            Run(0.6f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            RunUntil(mutant, "시전하는 사람 노리기 · 때리기", 0.2f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - mutant.Monster.Damage));
            RunUntil(mutant, "시전하는 사람 노리기 · 후딜", 0.2f);
            RunUntil(mutant, "시전하는 사람 노리기 · 달려가기", 1.1f);
            _casting = false;
            Run(Frame);
            Assert.That(mutant.DebugDoing, Does.StartWith("기본 행동"));
        });
        #endregion

        #region SwingAlreadyStartedLands - 준비를 시작한 다음에는 주문을 그만둬도 그 한 번은 때리고, 후딜이 끝나면 기본 행동
        [Test]
        public void SwingAlreadyStartedLands() => OnTestGround(() =>
        {
            // 플레이어에 붙은 변이 짐승
            EnemyController mutant = SpawnMutant(Vector3.forward * 1.2f);
            _casting = true;
            RunUntil(mutant, "시전하는 사람 노리기 · 준비", Notice + Frame);
            _casting = false;
            RunUntil(mutant, "시전하는 사람 노리기 · 때리기", 0.8f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - mutant.Monster.Damage));
            RunUntil(mutant, "시전하는 사람 노리기 · 후딜", 0.2f);
            Run(1.1f);
            Assert.That(mutant.DebugDoing, Does.StartWith("기본 행동"));
        });
        #endregion

        #region SteppingAwayDodges - 준비하는 사이에 멀리 비키면 헛침
        [Test]
        public void SteppingAwayDodges() => OnTestGround(() =>
        {
            // 플레이어에 붙은 변이 짐승
            EnemyController mutant = SpawnMutant(Vector3.forward * 1.2f);
            _casting = true;
            RunUntil(mutant, "시전하는 사람 노리기 · 준비", Notice + Frame);
            _person.transform.position = High + Vector3.back * 4f;
            RunUntil(mutant, "시전하는 사람 노리기 · 때리기", 0.8f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        });
        #endregion

        #region MutantsRunToTheSpell - 파티를 못 알아챈 변이 짐승은 60m 안에 떨어진 주문으로 달려가 3초 둘러보고 돌아감. 그 밖이면 안 감. 늑대는 안 끌려감
        [Test]
        public void MutantsRunToTheSpell() => OnTestGround(() =>
        {
            // 알아채는 거리 밖의 변이 짐승과 늑대
            EnemyController mutant = SpawnMutant(Vector3.forward * 40f);
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", High + Vector3.forward * 40f, 2);
            Run(Notice);
            Assert.That(mutant.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
            _field.ReportSpellLanded(mutant.transform.position + Vector3.left * 61f, SpellElement.None);
            Run(Notice);
            Assert.That(mutant.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
            // 주문이 떨어진 자리
            Vector3 spell = mutant.transform.position + Vector3.right * 30f;
            _field.ReportSpellLanded(spell, SpellElement.None);
            RunUntil(mutant, "몰려가기 · 달려가기", Notice);
            Assert.That(wolf.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
            mutant.transform.position = spell;
            RunUntil(mutant, "몰려가기 · 둘러보기", Frame);
            Run(2.8f);
            Assert.That(mutant.DebugDoing, Is.EqualTo("몰려가기 · 둘러보기"));
            Assert.That(_field.InCombat, Is.False);
            RunUntil(mutant, "기본 행동 · 돌아다니기", 0.3f);
        });
        #endregion

        #region NextSpellCallsAgain - 둘러보는 중에 또 떨어지면 새 자리로 감
        [Test]
        public void NextSpellCallsAgain() => OnTestGround(() =>
        {
            // 알아채는 거리 밖의 변이 짐승과, 서 있는 자리에 떨어진 주문
            EnemyController mutant = SpawnMutant(Vector3.forward * 40f);
            _field.ReportSpellLanded(mutant.transform.position, SpellElement.None);
            RunUntil(mutant, "몰려가기 · 둘러보기", Notice + Frame);
            _field.ReportSpellLanded(mutant.transform.position + Vector3.right * 20f, SpellElement.None);
            RunUntil(mutant, "몰려가기 · 달려가기", Frame);
        });
        #endregion

        #region SeeingThePartyStopsTheSwarm - 몰려가다가 파티를 알아채면 그만두고 덤빔
        [Test]
        public void SeeingThePartyStopsTheSwarm() => OnTestGround(() =>
        {
            // 알아채는 거리 밖의 변이 짐승
            EnemyController mutant = SpawnMutant(Vector3.forward * 40f);
            _field.ReportSpellLanded(mutant.transform.position + Vector3.right * 30f, SpellElement.None);
            RunUntil(mutant, "몰려가기 · 달려가기", Notice);
            _person.transform.position = High + Vector3.forward * 25f;
            RunUntil(mutant, "기본 행동 · 쫓기", Notice + Frame);
            Assert.That(_field.InCombat, Is.True);
        });
        #endregion

        #region SpawnMutant - 사람을 평지 가운데(+z를 봄)에 주문을 안 쓰는 채로 세우고, 거기서 그만큼 떨어진 자리에 변이 짐승을 놓음
        /// <param name="offset">사람에게서 떨어진 거리·방향</param>
        EnemyController SpawnMutant(Vector3 offset)
        {
            _casting = false;
            _field.CastingSource = () => _casting;
            _person.transform.SetPositionAndRotation(High, Quaternion.identity);
            return Spawn(Prefabs + "Mutant", Data + "Mutant", High + offset, 1);
        }
        #endregion
    }
}
