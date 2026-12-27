using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 종끼리 쫓고 물기: 사냥(쫓아가기 → 물 준비 → 물기 → 숨 고르기, 먹기, 물러나 기다리기), 쫓기는 쪽의 겁과 속도, 파티가 먼저
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>사람이 없는 셈 치는 먼 곳</summary>
        static readonly Vector3 Nowhere = Vector3.right * 500f;

        #region HunterBitesTheQuarry - 닿으면 0.4초 준비했다가 한 번 물고, 때리는 간격만큼 쉬었다가 다시 묾. 파티와 싸우는 것으로 안 침
        [Test]
        public void HunterBitesTheQuarry()
        {
            _person.transform.position = Nowhere;
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.zero, 1);
            EnemyController deer = Spawn(Prefabs + "Deer", Data + "Deer", Vector3.forward * 1.5f, 2);
            Run(Notice);
            wolf.Catch(deer);
            RunUntil(wolf, "사냥 · 물 준비", Frame * 2f);
            Run(0.3f);
            Assert.That(deer.Unit.Hp, Is.EqualTo(deer.Unit.MaxHp));
            RunUntil(wolf, "사냥 · 숨 고르기", 0.2f);
            Assert.That(deer.Unit.Hp, Is.EqualTo(deer.Unit.MaxHp - wolf.Monster.Damage));
            Assert.That(deer.Attacker, Is.EqualTo(wolf.Unit));
            Assert.That(deer.IsBusy || wolf.IsBusy || _field.InCombat, Is.False);
            Run(0.8f);
            Assert.That(wolf.DebugDoing, Is.EqualTo("사냥 · 숨 고르기"));
            RunUntil(wolf, "사냥 · 물 준비", 0.4f);
            RunUntil(wolf, "사냥 · 숨 고르기", 0.5f);
            Assert.That(deer.Unit.Hp, Is.EqualTo(deer.Unit.MaxHp - 2f * wolf.Monster.Damage));
            deer.transform.position = Vector3.forward * 10f;
            RunUntil(wolf, "사냥 · 쫓아가기", 1.2f);
            wolf.Dismiss();
            RunUntil(wolf, "기본 행동 · 돌아다니기", Frame);
        }
        #endregion

        #region PersonComesBeforeTheQuarry - 쫓다가 사람을 알아채면 사냥을 그만두고 싸움
        [Test]
        public void PersonComesBeforeTheQuarry()
        {
            _person.transform.position = Nowhere;
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.zero, 1);
            EnemyController deer = Spawn(Prefabs + "Deer", Data + "Deer", Vector3.forward * 12f, 2);
            wolf.Catch(deer);
            RunUntil(wolf, "사냥 · 쫓아가기", Notice);
            _person.transform.position = Vector3.back * 10f;
            RunUntil(wolf, "둘러싸기 · 울기", Notice + Frame);
            Assert.That(wolf.IsBusy, Is.True);
        }
        #endregion

        #region QuarrySlowsThenStops - 겁먹은 사슴 떼는 알리고 달아남. 찍힌 하나만 늑대보다 느리고, 한 번 물리면 멈춤. 풀리면 다시 제 속도
        [Test]
        public void QuarrySlowsThenStops() => OnTestGround(() =>
        {
            _person.transform.position = Nowhere;
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", High + Vector3.back * 10f, 1);
            EnemyController deer = Spawn(Prefabs + "Deer", Data + "Deer", High, 2);
            EnemyController friend = Spawn(Prefabs + "Deer", Data + "Deer", High + Vector3.right * 3f, 2);
            Run(Notice);
            deer.Mark(true);
            deer.Frighten(wolf, true);
            friend.Frighten(wolf, false);
            Run(Frame);
            Assert.That(new[] { deer, friend }.Select(body => body.DebugDoing), Is.All.EqualTo("알리고 달아나기 · 알리기"));
            Run(0.9f);
            Assert.That(new[] { deer, friend }.Select(body => body.DebugDoing), Is.All.EqualTo("알리고 달아나기 · 달아나기"));
            Assert.That(deer.FleeSpeed, Is.LessThan(wolf.Monster.Speed * 0.7f));
            Assert.That(friend.FleeSpeed, Is.EqualTo(friend.Monster.Speed));
            deer.Unit.TakeDamage(1f, wolf.Unit);
            friend.Unit.TakeDamage(1f, wolf.Unit);
            Assert.That(deer.FleeSpeed, Is.Zero);
            Assert.That(friend.FleeSpeed, Is.EqualTo(friend.Monster.Speed));
            deer.Mark(false);
            Assert.That(deer.FleeSpeed, Is.EqualTo(deer.Monster.Speed));
        });
        #endregion

        #region FrightPasses - 알리는 기믹이 없는 종도 겁내는 몬스터에게서 달아나고, 그 몬스터가 멀어지거나 쓰러지면 마음을 놓음. 겁먹은 동안에도 사람을 알아채면 싸우고, 놓치면 겁먹었던 것도 잊음
        [Test]
        public void FrightPasses()
        {
            _person.transform.position = Nowhere;
            EnemyController goblin = Spawn(Prefabs + "Goblin", Data + "Goblin", Vector3.zero, 1);
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.forward * 12f, 2);
            Run(Notice);
            goblin.Frighten(wolf, true);
            RunUntil(goblin, "기본 행동 · 겁먹고 달아나기", Frame);
            Run(3f);
            Assert.That(goblin.DebugDoing, Is.EqualTo("기본 행동 · 겁먹고 달아나기"));
            wolf.transform.position = Vector3.forward * 47f;
            RunUntil(goblin, "기본 행동 · 돌아다니기", Notice);
            Assert.That(goblin.Spotted, Is.False);
            wolf.transform.position = Vector3.forward * 12f;
            goblin.Frighten(wolf, false);
            RunUntil(goblin, "기본 행동 · 겁먹고 달아나기", Frame);
            _person.transform.position = Vector3.back * 10f;
            Run(Notice);
            Assert.That(goblin.Noticed, Is.EqualTo(_person));
            _person.transform.position = Nowhere;
            Run(1f);
            Assert.That(goblin.Threat, Is.Null);
            goblin.Frighten(wolf, false);
            RunUntil(goblin, "기본 행동 · 겁먹고 달아나기", Frame);
            Kill(wolf);
            RunUntil(goblin, "기본 행동 · 돌아다니기", Notice);
        }
        #endregion

        #region QuarryCannotHide - 토끼는 늑대를 보면 굴로 숨고, 늑대가 굴 앞에 있는 동안은 안 나옴. 사냥감으로 찍힌 토끼는 굴에 못 들어감
        /// <param name="isQuarry">사냥감으로 찍혔는지</param>
        [TestCase(false)]
        [TestCase(true)]
        public void QuarryCannotHide(bool isQuarry) => WithHideouts(() =>
        {
            // 입구, 입구에서 트인 쪽, 굴 앞의 토끼와 다가온 늑대
            (Vector3 mouth, Vector3 open) = Mouth(HideoutKind.Burrow);
            _person.transform.position = High + Nowhere;
            EnemyController rabbit = Spawn(Prefabs + "Rabbit", Data + "Rabbit", mouth + open * 0.5f, 1);
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", mouth + open * 8f, 2);
            Run(Notice);
            if (isQuarry) rabbit.Mark(true);
            rabbit.Frighten(wolf, true);
            if (isQuarry)
            {
                RunUntil(rabbit, "알리고 달아나기 · 달아나기", 1f);
                Run(5f);
                Assert.That(rabbit.DebugDoing, Is.EqualTo("알리고 달아나기 · 달아나기"));
                return;
            }
            RunUntil(rabbit, "알리고 달아나기 · 숨어 있기", 4f);
            Run(30f);
            Assert.That(rabbit.DebugDoing, Is.EqualTo("알리고 달아나기 · 숨어 있기"));
            wolf.transform.position = mouth + open * 60f;
            RunUntil(rabbit, "기본 행동 · 돌아다니기", 15f);
        });
        #endregion

        #region EatersStandRoundTheMeal - 시체를 보고 숙이고 먹음. 물러나라고 하면 엎드려 기다리고, 그만두라고 하면 하던 대로 돌아감
        [Test]
        public void EatersStandRoundTheMeal()
        {
            _person.transform.position = Nowhere;
            // 먹을 자리에 둘러선 셋
            Vector3 meal = Vector3.forward * 3f;
            List<EnemyController> pack = Enumerable.Range(0, 3).Select(i => Spawn(Prefabs + "Wolf", Data + "Wolf", meal + Quaternion.Euler(0f, 120f * i, 0f) * Vector3.forward * 1.4f, 1)).ToList();
            foreach (EnemyController wolf in pack) wolf.Eat(meal);
            Run(6f);
            Assert.That(Doings(), Is.All.EqualTo("사냥 · 먹기"));
            Assert.That(pack.All(wolf => Vector3.Angle(wolf.transform.forward, meal - wolf.transform.position) < 5f), Is.True);
            foreach (EnemyController wolf in pack) wolf.Yield(meal);
            Run(6f);
            Assert.That(Doings(), Is.All.EqualTo("사냥 · 물러나 기다리기"));
            foreach (EnemyController wolf in pack) wolf.Dismiss();
            Run(Frame);
            Assert.That(Doings(), Is.All.EqualTo("기본 행동 · 돌아다니기"));
        }
        #endregion

        #region HuntingAllocatesNothingPerFrame - 쫓고, 물고, 달아나고, 먹는 동안 새로 할당하는 메모리가 없음
        [Test]
        public void HuntingAllocatesNothingPerFrame()
        {
            _person.transform.position = Nowhere;
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.zero, 1);
            EnemyController deer = Spawn(Prefabs + "Deer", Data + "Deer", Vector3.forward * 1.5f, 2);
            EnemyController goblin = Spawn(Prefabs + "Goblin", Data + "Goblin", Vector3.right * 8f, 3);
            deer.Mark(true);
            deer.Frighten(wolf, true);
            goblin.Frighten(wolf, true);
            wolf.Catch(deer);
            Run(3f);
            Assert.That(() => Run(2f), Is.Not.AllocatingGCMemory());
            wolf.Eat(Vector3.forward);
            Run(6f);
            Assert.That(() => Run(2f), Is.Not.AllocatingGCMemory());
        }
        #endregion
    }
}
