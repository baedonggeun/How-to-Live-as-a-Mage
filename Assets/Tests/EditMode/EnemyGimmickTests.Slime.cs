using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 슬라임: 깔려 있기(밟혀야 깨어남), 삼키기(가두고 체력이 줄음, 불과 얼음에는 뱉음), 둘로 나뉘기(칼에 베이거나 사람을 가둔 채 크게 다침. 얼거나 타면 안 나뉨), 잡힌 사람이 풀려나는 길
    public sealed partial class EnemyGimmickTests
    {
        #region SlimeWaitsUntilSteppedOn - 깔린 슬라임은 3m 앞에 사람이 서 있어도 그대로 있고(못 알아채게 숨음, 전투 아님), 밟히면 바로 부풂
        [Test]
        public void SlimeWaitsUntilSteppedOn()
        {
            // 3m 앞에 깔린 슬라임
            EnemyController slime = SpawnPortal("Slime", Vector3.forward * 3f);
            Run(3f);
            Assert.That(slime.DebugDoing, Is.EqualTo("숨어 있기 · 깔려 있기"));
            Assert.That(slime.Unit.Cover, Is.EqualTo(FieldCover.Unnoticed));
            Assert.That(_field.InCombat, Is.False);
            _person.transform.position = Vector3.forward * 2f;
            RunUntil(slime, "삼키기 · 부풀기", Notice);
            Assert.That(slime.Unit.Cover, Is.EqualTo(FieldCover.Open));
            Assert.That(_field.InCombat, Is.True);
        }
        #endregion

        #region HitSlimeWakesAndChases - 깔린 슬라임을 멀리서 맞히면 깨어나 쫓아오고, 다시 깔리지 않음
        [Test]
        public void HitSlimeWakesAndChases()
        {
            // 12m 앞에 깔린 슬라임
            EnemyController slime = SpawnPortal("Slime", Vector3.forward * 12f);
            Run(Notice);
            slime.Unit.TakeDamage(5f, _person);
            Run(5f);
            Assert.That(slime.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            Assert.That(slime.Unit.Cover, Is.EqualTo(FieldCover.Open));
            Assert.That(slime.Target, Is.EqualTo(_person));
        }
        #endregion

        #region SwallowedPersonLosesATenthPerMinute - 부풀고(0.7초) 삼켜서 몸속에 가둠: 아무도 못 겨누게 숨고, 1분에 최대 체력의 1/10을 잃음
        [Test]
        public void SwallowedPersonLosesATenthPerMinute()
        {
            // 사람을 가둔 슬라임
            EnemyController slime = SwallowPerson();
            Assert.That(_person.Holder, Is.EqualTo(slime.Unit));
            Assert.That(_person.Cover, Is.EqualTo(FieldCover.Inside));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            Assert.That(_field.Nearest(FieldTeam.Party, Vector3.zero, 5f), Is.Null);
            Run(61f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp * 0.9f).Within(0.01f));
            Assert.That(_person.IsHeld, Is.True);
        }
        #endregion

        #region SteppingBackEscapesTheSlime - 부푸는 동안 물러나면 못 삼키고 1초 퍼짐
        [Test]
        public void SteppingBackEscapesTheSlime()
        {
            // 발밑의 슬라임
            EnemyController slime = SpawnPortal("Slime", Vector3.forward);
            RunUntil(slime, "삼키기 · 부풀기", Notice);
            _person.transform.position = Vector3.back * 3f;
            Run(0.75f);
            Assert.That(slime.DebugDoing, Is.EqualTo("삼키기 · 퍼지기"));
            Assert.That(_person.IsHeld, Is.False);
            Run(0.8f);
            Assert.That(slime.DebugDoing, Is.EqualTo("삼키기 · 퍼지기"));
            Run(0.4f);
            Assert.That(slime.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
        }
        #endregion

        #region SpellFromInside - 몸속에서 불이나 얼음 주문을 쓰면 뱉고, 뱉힌 사람도 같은 상태 이상에 걸림. 물과 전기로는 안 뱉음
        /// <param name="element">주문 원소</param>
        /// <param name="status">주문의 상태 이상</param>
        /// <param name="spits">뱉는지</param>
        [TestCase(SpellElement.Fire, FieldStatus.Burn, true)]
        [TestCase(SpellElement.None, FieldStatus.Freeze, true)]
        [TestCase(SpellElement.Water, FieldStatus.Freeze, true)]
        [TestCase(SpellElement.Water, FieldStatus.None, false)]
        [TestCase(SpellElement.Electric, FieldStatus.None, false)]
        public void SpellFromInside(SpellElement element, FieldStatus status, bool spits)
        {
            // 사람을 가둔 슬라임
            EnemyController slime = SwallowPerson();
            slime.Unit.TakeSpell(5f, status, element, _person);
            Run(Frame);
            Assert.That(_person.IsHeld, Is.EqualTo(!spits));
            Assert.That(_person.HasStatus(status), Is.EqualTo(spits));
            Assert.That(slime.DebugDoing, Is.EqualTo(spits ? "삼키기 · 퍼지기" : "삼키기 · 몸속에 가두기"));
            if (!spits) return;
            Assert.That(_person.Cover, Is.EqualTo(FieldCover.Open));
            Assert.That(slime.FlatDistance(_person.transform.position), Is.GreaterThan(slime.Unit.Radius));
            Run(5f);
            Assert.That(_person.IsHeld, Is.False);
        }
        #endregion

        #region CutSlimeSplitsInTwo - 칼에 베이면 0.5초 출렁이다가 체력이 절반씩인 작은 슬라임 둘로 갈라짐. 작은 것은 베여도 더 안 나뉘고 사람도 못 삼킴. 둘이 다 쓰러져야 원래 것도 한 번 쓰러짐
        [Test]
        public void CutSlimeSplitsInTwo()
        {
            // 깔린 슬라임, 쓰러졌다고 알린 수
            EnemyController slime = SpawnPortal("Slime", Vector3.forward * 1f);
            int fell = 0;
            slime.Died += _ => fell++;
            slime.Unit.TakeCut(5f, _person);
            RunUntil(slime, "둘로 나뉘기 · 출렁이기", Notice);
            Run(0.4f);
            Assert.That(slime.DebugDoing, Is.EqualTo("둘로 나뉘기 · 출렁이기"));
            RunUntil(slime, "둘로 나뉘기 · 갈라진 채로 있기", 0.15f);
            Assert.That(slime.Unit.Cover, Is.EqualTo(FieldCover.Inside));
            // 갈라진 둘
            List<EnemyController> pieces = TakePieces();
            Assert.That(pieces.Count, Is.EqualTo(2));
            Assert.That(pieces.Sum(piece => piece.Unit.MaxHp), Is.EqualTo(slime.Unit.MaxHp));
            foreach (EnemyController piece in pieces)
            {
                Assert.That(piece.Target, Is.EqualTo(_person));
                piece.Unit.TakeCut(5f, _person);
            }
            Run(3f);
            Assert.That(TakePieces(), Is.Empty);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(_person.Hp, Is.LessThan(PersonHp));
            Kill(pieces[0]);
            Run(Notice);
            Assert.That((slime.Unit.IsAlive, fell), Is.EqualTo((true, 0)));
            Kill(pieces[1]);
            Run(Notice);
            Assert.That((slime.Unit.IsAlive, fell), Is.EqualTo((false, 1)));
        }
        #endregion

        #region StiffSlimeDoesNotSplit - 얼었거나 타는 중이면 베여도 안 나뉨
        /// <param name="status">걸린 상태 이상</param>
        [TestCase(FieldStatus.Freeze)]
        [TestCase(FieldStatus.Burn)]
        public void StiffSlimeDoesNotSplit(FieldStatus status)
        {
            // 멀리서 깨운 슬라임
            EnemyController slime = SpawnPortal("Slime", Vector3.forward * 6f);
            slime.Unit.ApplyStatus(status, _person);
            slime.Unit.TakeCut(5f, _person);
            Run(1f);
            Assert.That(slime.DebugDoing, Does.Not.StartWith("둘로 나뉘기"));
            Assert.That(TakePieces(), Is.Empty);
        }
        #endregion

        #region FriendFreesTheSwallowed - 사람을 가둔 슬라임을 동료가 베거나 크게(1/3) 다치게 하면 나뉘면서 사람을 놓음. 조금 다친 것으로는 안 놓음
        /// <param name="damage">피해</param>
        /// <param name="cut">칼로 베었는지</param>
        /// <param name="frees">풀려나는지</param>
        [TestCase(5f, true, true)]
        [TestCase(31f, false, true)]
        [TestCase(12f, false, false)]
        public void FriendFreesTheSwallowed(float damage, bool cut, bool frees)
        {
            // 사람을 가둔 슬라임과 옆의 동료
            EnemyController slime = SwallowPerson();
            FieldUnitController friend = AddPerson(Vector3.right * 6f);
            if (cut) slime.Unit.TakeCut(damage, friend);
            else slime.Unit.TakeSpell(damage, FieldStatus.None, SpellElement.Air, friend);
            Run(Notice);
            Assert.That(_person.IsHeld, Is.EqualTo(!frees));
            Assert.That(slime.DebugDoing, Does.StartWith(frees ? "둘로 나뉘기" : "삼키기"));
        }
        #endregion

        #region HeldPersonIsAlwaysLetGo - 잡은 슬라임이 쓰러지거나, 잡힌 사람이 쓰러지거나 다른 데로 옮겨지면 잠금이 안 남고, 옮겨진 사람을 도로 끌고 오지 않음
        /// <param name="how">무슨 일이 생기는지</param>
        [TestCase("슬라임이 쓰러짐")]
        [TestCase("사람이 쓰러짐")]
        [TestCase("다른 데로 옮겨짐")]
        [TestCase("순간이동")]
        public void HeldPersonIsAlwaysLetGo(string how)
        {
            // 사람을 가둔 슬라임, 옮겨질 곳
            EnemyController slime = SwallowPerson();
            Vector3 away = Vector3.right * 20f;
            switch (how)
            {
                case "슬라임이 쓰러짐": Kill(slime); break;
                case "사람이 쓰러짐": _person.TakeDamage(float.MaxValue, slime.Unit); break;
                case "다른 데로 옮겨짐": _person.transform.position = away; break;
                default: _person.Free(away); break;
            }
            Run(Notice);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(_person.Holder, Is.Null);
            Assert.That(_person.Cover, Is.EqualTo(FieldCover.Open));
            Assert.That(slime.Held, Is.Null);
            if (how is "다른 데로 옮겨짐" or "순간이동") Assert.That(_person.transform.position, Is.EqualTo(away));
        }
        #endregion

        #region OnePersonOneSlime - 두 슬라임이 한 사람을 덮치면 하나만 가두고, 가둔 슬라임은 다른 사람을 더 안 삼킴
        [Test]
        public void OnePersonOneSlime()
        {
            // 사람을 사이에 둔 두 슬라임
            EnemyController first = SpawnPortal("Slime", Vector3.forward);
            EnemyController second = SpawnPortal("Slime", Vector3.back);
            Run(1.5f);
            Assert.That(_person.IsHeld, Is.True);
            Assert.That(new[] { first, second }.Count(slime => slime.Held == _person), Is.EqualTo(1));
            // 가둔 슬라임 옆에 선 다른 사람
            EnemyController holder = first.Held != null ? first : second;
            FieldUnitController other = AddPerson(holder.transform.position + Vector3.right);
            _enemies.Remove(holder == first ? second : first);
            _extras.Add((holder == first ? second : first).gameObject);
            Run(3f);
            Assert.That(holder.Held, Is.EqualTo(_person));
            Assert.That(other.IsHeld, Is.False);
        }
        #endregion

        #region SlimesAllocateNothingPerFrame - 깔려 있고, 부풀고 삼키고, 가두고 있는 동안 새로 할당하는 메모리가 없음
        [Test]
        public void SlimesAllocateNothingPerFrame()
        {
            // 멀리 깔린 슬라임과 사람을 가둔 슬라임
            SpawnPortal("Slime", Vector3.forward * 9f);
            SwallowPerson();
            Run(7f);
            Assert.That(() => Run(13f), Is.Not.AllocatingGCMemory());
            _person.Free(Vector3.back);
            Run(Notice);
            Assert.That(() => Run(3f), Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region SpawnPortal - 차원문 몬스터 하나를 놓음 (무리 번호 1)
        /// <param name="kind">프리팹 이름</param>
        /// <param name="at">자리</param>
        EnemyController SpawnPortal(string kind, Vector3 at) => Spawn(Prefabs + kind, Data + kind, at, 1);
        #endregion

        #region SwallowPerson - 사람 발밑에 슬라임을 놓고 삼킬 때까지 돌림
        EnemyController SwallowPerson()
        {
            // 발밑의 슬라임
            EnemyController slime = SpawnPortal("Slime", Vector3.forward);
            RunUntil(slime, "삼키기 · 몸속에 가두기", 1.5f);
            Assert.That(_person.IsHeld, Is.True);
            return slime;
        }
        #endregion

        #region TakePieces - 둘로 나뉘며 새로 생긴 적을 시험이 돌릴 적에 넣고 돌려줌 (새로 생긴 것이 없으면 빈 목록)
        List<EnemyController> TakePieces()
        {
            // 새로 생긴 적
            List<EnemyController> pieces = _field.DebugEnemies.Where(enemy => !_enemies.Contains(enemy) && !_extras.Contains(enemy.gameObject)).ToList();
            _enemies.AddRange(pieces);
            return pieces;
        }
        #endregion
    }
}
