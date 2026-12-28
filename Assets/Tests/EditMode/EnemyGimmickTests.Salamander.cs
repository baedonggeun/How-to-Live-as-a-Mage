using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 샐러맨더: 차원문 둘레의 변이한 지역 안에 들어온 사람만 쫓음, 둘레 땅에 불 뿜기(물로 끔), 물에 맞거나 변이한 지역 밖이면 느려짐, 불에는 거의 안 다침, 체력 1/4이면 달아남
    public sealed partial class EnemyGimmickTests
    {
        #region SalamanderWatchesOnlyTheMutatedArea - 변이한 지역 밖에 선 사람은 가까워도 그대로 두고, 안에 들어오면 쫓음
        [Test]
        public void SalamanderWatchesOnlyTheMutatedArea()
        {
            AddMutatedArea(Vector3.forward * 20f);
            // 변이한 지역 가운데의 샐러맨더 (사람까지 20m, 알아채는 거리 24m)
            EnemyController salamander = SpawnPortal("Salamander", Vector3.forward * 20f);
            Run(2f);
            Assert.That(salamander.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
            Assert.That(_field.InCombat, Is.False);
            _person.transform.position = Vector3.forward * 7f;
            Run(Notice);
            Assert.That(salamander.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            Assert.That(_field.InCombat, Is.True);
        }
        #endregion

        #region SalamanderBurnsTheGround - 1초 숨을 들이쉰 다음 둘레의 사람을 태우고(16 + 화상) 그 땅에 불을 남김. 불 위에 있으면 계속 다침
        [Test]
        public void SalamanderBurnsTheGround()
        {
            AddMutatedArea(Vector3.zero);
            // 3m 앞의 샐러맨더, 불이 안 닿는 사람
            EnemyController salamander = SpawnPortal("Salamander", Vector3.forward * 3f);
            FieldUnitController away = AddPerson(Vector3.back * 5f);
            RunUntil(salamander, "불 뿜기 · 숨 들이쉬기", Notice);
            Run(0.9f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            RunUntil(salamander, "불 뿜기 · 불 뿜기", 0.2f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - 16f));
            Assert.That(_person.HasStatus(FieldStatus.Burn), Is.True);
            Assert.That(away.Hp, Is.EqualTo(PersonHp));
            Assert.That(Fields(), Has.Length.EqualTo(1));
            RunUntil(salamander, "불 뿜기 · 숨 고르기", 0.5f);
            StepField.Invoke(Fields()[0], new object[] { Frame });
            Assert.That(_person.Hp, Is.LessThan(PersonHp - 16f));
            Assert.That(salamander.Unit.Hp, Is.EqualTo(salamander.Unit.MaxHp));
        }
        #endregion

        #region SteppingAwayFromTheBreath - 숨을 들이쉬는 동안 5m 밖으로 물러나면 안 탐
        [Test]
        public void SteppingAwayFromTheBreath()
        {
            AddMutatedArea(Vector3.zero);
            // 3m 앞의 샐러맨더
            EnemyController salamander = SpawnPortal("Salamander", Vector3.forward * 3f);
            RunUntil(salamander, "불 뿜기 · 숨 들이쉬기", Notice);
            _person.transform.position = Vector3.back * 2.5f;
            RunUntil(salamander, "불 뿜기 · 숨 고르기", 1.8f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            Assert.That(_person.HasStatus(FieldStatus.Burn), Is.False);
        }
        #endregion

        #region WaterPutsTheFireOut - 타는 땅의 보이는 자리(3m) 안에 물 주문이 떨어지면 꺼짐. 밖에 떨어지거나 다른 원소면 안 꺼짐
        [Test]
        public void WaterPutsTheFireOut()
        {
            AddMutatedArea(Vector3.zero);
            // 땅에 불을 남긴 샐러맨더, 그 불 자리
            EnemyController salamander = SpawnPortal("Salamander", Vector3.forward * 3f);
            RunUntil(salamander, "불 뿜기 · 숨 고르기", 2f);
            Vector3 fire = Fields()[0].transform.position;
            // 꺼지면 지우기를 부름 (편집 화면이라 에러로 알려 옴. 안 불렀는데 알려 오면 실패)
            _field.ReportSpellLanded(fire + Vector3.right * 4f, SpellElement.Water);
            _field.ReportSpellLanded(fire, SpellElement.Earth);
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            _field.ReportSpellLanded(fire + Vector3.right * 2f, SpellElement.Water);
        }
        #endregion

        #region WaterCoolsAndFireBarelyHurts - 물 주문에 맞으면 식어서 0.6배로 느려지고(5초), 불 주문은 1/4만 아프고 화상이 안 걸림
        [Test]
        public void WaterCoolsAndFireBarelyHurts()
        {
            AddMutatedArea(Vector3.forward * 30f);
            // 변이한 지역 가운데의 샐러맨더
            EnemyController salamander = SpawnPortal("Salamander", Vector3.forward * 30f);
            salamander.Unit.TakeSpell(20f, FieldStatus.Burn, SpellElement.Fire, _person);
            Assert.That(salamander.Unit.Hp, Is.EqualTo(salamander.Unit.MaxHp - 5f));
            Assert.That(salamander.Unit.HasStatus(FieldStatus.Burn), Is.False);
            salamander.Unit.TakeSpell(4f, FieldStatus.None, SpellElement.Water, _person);
            Assert.That(salamander.Unit.HasStatus(FieldStatus.Chill), Is.True);
            Assert.That(salamander.Unit.MoveScale, Is.EqualTo(0.6f));
            Pass(5.2f);
            Assert.That(salamander.Unit.MoveScale, Is.EqualTo(1f));
        }
        #endregion

        #region SalamanderOutsideTheMutatedArea - 변이한 지역 밖에서 때린 사람은 밖까지 쫓아 나오지만, 밖에서는 식어서 느리고 불을 안 뿜음
        [Test]
        public void SalamanderOutsideTheMutatedArea()
        {
            AddMutatedArea(Vector3.forward * 40f);
            // 변이한 지역 밖에 나와 있는 샐러맨더 (사람도 밖)
            EnemyController salamander = SpawnPortal("Salamander", Vector3.forward * 4f);
            Run(1f);
            Assert.That(salamander.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
            Assert.That(salamander.Unit.HasStatus(FieldStatus.Chill), Is.True);
            salamander.Unit.TakeDamage(5f, _person);
            Run(3f);
            Assert.That(salamander.DebugDoing, Does.StartWith("기본 행동"));
            Assert.That(salamander.Target, Is.EqualTo(_person));
            Assert.That(Fields(), Is.Empty);
        }
        #endregion

        #region WoundedSalamanderFlees - 체력이 1/4까지 줄면 달아남
        [Test]
        public void WoundedSalamanderFlees()
        {
            AddMutatedArea(Vector3.zero);
            // 8m 앞의 샐러맨더
            EnemyController salamander = SpawnPortal("Salamander", Vector3.forward * 8f);
            Run(Notice);
            salamander.Unit.TakeDamage(salamander.Unit.MaxHp * 0.74f, _person);
            Run(Notice);
            Assert.That(salamander.DebugDoing, Does.Not.StartWith("달아나기"));
            salamander.Unit.TakeDamage(salamander.Unit.MaxHp * 0.02f, _person);
            Run(Notice);
            Assert.That(salamander.DebugDoing, Does.StartWith("달아나기"));
            Assert.That(_field.InCombat, Is.False);
        }
        #endregion

        #region SalamanderAllocatesNothingPerFrame - 숨을 들이쉬고 고르고 붙어서 무는 동안 새로 할당하는 메모리가 없음 (불을 뿜는 프레임은 뺌)
        [Test]
        public void SalamanderAllocatesNothingPerFrame()
        {
            AddMutatedArea(Vector3.zero);
            // 붙은 샐러맨더
            EnemyController salamander = SpawnPortal("Salamander", Vector3.forward);
            RunUntil(salamander, "불 뿜기 · 숨 고르기", 2f);
            Run(6f);
            Assert.That(() => Run(6f), Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region AddMutatedArea - 둥근 변이한 지역 하나(크기 14m)를 놓고 현장 규칙에 넣음
        /// <param name="at">가운데</param>
        void AddMutatedArea(Vector3 at)
        {
            // 놓은 변이한 지역
            MutatedAreaView area = new GameObject("MutatedArea").AddComponent<MutatedAreaView>();
            _extras.Add(area.gameObject);
            area.transform.position = at;
            _field.RegisterMutatedArea(area);
        }
        #endregion
    }
}
