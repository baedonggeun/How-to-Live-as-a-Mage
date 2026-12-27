using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 전초기지 밖에 사는 무리가 때마다 하는 일: 울고 떠나기, 쉬기, 멀리 보기, 둥지에 내려앉기, 비 오는 날 땅 위에 올라오기, 쫓다가 그만두면 있을 곳으로 돌아가기
    public sealed partial class EnemyGimmickTests
    {
        #region WolvesCryThenLeave - 저녁이면 굴에서 고개를 들고 2.5초 울고 나서 사냥터로 떠남. 낮에는 굴에 웅크려 쉼. 사는 곳이 없는 몬스터(던전, 시험용 평지)는 그대로 돌아다님
        [Test]
        public void WolvesCryThenLeave()
        {
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.forward * 80f, 1);
            Run(1f);
            Assert.That(wolf.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
            Assert.That(wolf.IsWild, Is.False);
            Settle(wolf, Vector3.forward * 80f, HerdKind.Wolf, DayPart.Day);
            Run(1f);
            Assert.That(wolf.DebugDoing, Is.EqualTo("기본 행동 · 쉬기"));
            Settle(wolf, Vector3.forward * 160f, HerdKind.Wolf, DayPart.Evening);
            Run(2.4f);
            Assert.That(wolf.DebugDoing, Is.EqualTo("기본 행동 · 울기"));
            Run(0.2f);
            Assert.That(wolf.DebugDoing, Is.EqualTo("기본 행동 · 옮겨 가기"));
            Assert.That(wolf.Home, Is.EqualTo(Vector3.forward * 160f));
            Assert.That(wolf.Lair, Is.EqualTo(Vector3.forward * 80f));
        }
        #endregion

        #region RestingOnesStillNotice - 쉬던 무리도 가까이 온 사람을 알아채고, 그만두면 있을 곳이 그대로임 (쫓다가 멈춘 자리가 집이 되지 않음)
        [Test]
        public void RestingOnesStillNotice()
        {
            EnemyController boar = Spawn(Prefabs + "Boar", Data + "Boar", Vector3.forward * 30f, 1);
            Settle(boar, Vector3.forward * 30f, HerdKind.Boar, DayPart.Day);
            Run(1f);
            Assert.That(boar.DebugDoing, Is.EqualTo("기본 행동 · 쉬기"));
            _person.transform.position = Vector3.forward * 20f;
            Run(Notice);
            Assert.That(boar.Noticed, Is.EqualTo(_person));
            boar.transform.position = Vector3.forward * 40f;
            _person.transform.position = Vector3.back * 60f;
            Run(1.5f);
            Assert.That(boar.Noticed, Is.Null);
            Assert.That(boar.Home, Is.EqualTo(Vector3.forward * 30f));
            Assert.That(boar.DebugDoing, Is.EqualTo("기본 행동 · 옮겨 가기"));
        }
        #endregion

        #region ScoutsSeeFarther - 정찰조는 40m 가까이에서 알아채고, 경비는 18m
        /// <param name="duty">맡은 일 (0 경비, 1 정찰조, 2 채집조)</param>
        /// <param name="distance">사람까지 거리 (m)</param>
        /// <param name="notices">알아채는지</param>
        [TestCase(0, 17f, true)]
        [TestCase(0, 20f, false)]
        [TestCase(1, 38f, true)]
        [TestCase(1, 41f, false)]
        [TestCase(2, 20f, false)]
        public void ScoutsSeeFarther(int duty, float distance, bool notices)
        {
            EnemyController goblin = Spawn(Prefabs + "Goblin", Data + "Goblin", Vector3.forward * distance, 1);
            Settle(goblin, Vector3.forward * distance, HerdKind.Goblin, DayPart.Day, false, duty);
            Run(Notice);
            Assert.That(goblin.Noticed != null, Is.EqualTo(notices));
        }
        #endregion

        #region HarpySleepsInTheNest - 밤에는 둥지에 앉아 안 날아오르고, 낮이면 날아올라 간 곳 위를 돌고, 다시 밤이면 둥지로 돌아와 내려앉음. 자다가도 사람이 오면 날아오름
        [Test]
        public void HarpySleepsInTheNest()
        {
            AddFloor();
            // 둥지와 낮에 갈 곳
            Vector3 nest = Vector3.forward * 80f;
            Vector3 out1 = Vector3.forward * 110f;
            EnemyController harpy = Spawn(Prefabs + "Harpy", Data + "Harpy", nest, 1);
            harpy.Settle(nest, nest, nest, Haunt(HerdKind.Harpy, DayPart.Night), 1f);
            Run(20f);
            Assert.That(harpy.DebugDoing, Is.EqualTo("기본 행동 · 쉬기"));
            harpy.Settle(nest, out1, out1, Haunt(HerdKind.Harpy, DayPart.Day), 1f);
            RunUntil(harpy, "맴돌기 · 맴돌기", 4f);
            Run(12f);
            Assert.That(harpy.FlatDistance(out1), Is.LessThan(12f));
            Assert.That(harpy.transform.position.y, Is.EqualTo(6f).Within(1f));
            harpy.Settle(nest, nest, nest, Haunt(HerdKind.Harpy, DayPart.Night), 1f);
            RunUntil(harpy, "기본 행동 · 쉬기", 20f);
            Assert.That(harpy.IsAloft, Is.False);
            Assert.That(harpy.transform.position.y, Is.EqualTo(0f).Within(0.05f));
            Assert.That(harpy.FlatDistance(nest), Is.LessThan(1.5f));
            Run(20f);
            Assert.That(harpy.IsAloft, Is.False);
            _person.transform.position = nest + Vector3.back * 10f;
            Run(3f);
            Assert.That(harpy.IsAloft, Is.True);
        }
        #endregion

        #region WormComesUpInTheRain - 비가 오면 땅 위로 올라와 돌아다니고, 발소리를 들으면 파고든 다음 땅속으로 쫓아가고, 놓치면 다시 올라옴. 비가 그치면 가라앉음
        [Test]
        public void WormComesUpInTheRain()
        {
            EnemyController worm = SpawnPortal("CrystalWorm", Vector3.back * 12f);
            worm.Settle(Vector3.back * 12f, Vector3.back * 12f, Vector3.back * 12f, Haunt(HerdKind.CrystalWorm, DayPart.Evening), 0.3f);
            Run(Notice);
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Inside));
            worm.Settle(Vector3.back * 12f, Vector3.back * 12f, Vector3.back * 12f, Haunt(HerdKind.CrystalWorm, DayPart.Evening, true), 0.3f);
            Run(Notice);
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Open));
            Assert.That(worm.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
            WalkPersonUntil(worm, "땅속에서 솟기 · 파고들기", Vector3.right * 8f, 2f);
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Open));
            WalkPersonUntil(worm, "땅속에서 솟기 · 땅속으로 쫓아가기", Vector3.right * 8f, 1.5f);
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Inside));
            _person.transform.position = Vector3.right * 200f;
            Run(3f);
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Open));
            worm.Settle(Vector3.back * 12f, Vector3.back * 12f, Vector3.back * 12f, Haunt(HerdKind.CrystalWorm, DayPart.Evening), 0.3f);
            Run(Notice);
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Open));
            Run(1f);
            Assert.That(worm.Unit.Cover, Is.EqualTo(FieldCover.Inside));
            Assert.That(worm.DebugDoing, Is.EqualTo("숨어 있기 · 땅속"));
        }
        #endregion

        #region DeepWormHearsLess - 낮에는 깊이 숨어서, 저녁에 듣던 거리의 걷는 소리를 못 들음
        /// <param name="part">때</param>
        /// <param name="hears">들리는지</param>
        [TestCase(DayPart.Day, false)]
        [TestCase(DayPart.Evening, true)]
        public void DeepWormHearsLess(DayPart part, bool hears)
        {
            EnemyController worm = SpawnPortal("CrystalWorm", Vector3.forward * 10f);
            worm.Settle(Vector3.forward * 10f, Vector3.forward * 10f, Vector3.forward * 10f, Haunt(HerdKind.CrystalWorm, part), 0.3f);
            Run(Notice);
            WalkPerson(Vector3.right * WalkSpeed, 0.8f);
            Assert.That(worm.DebugDoing.StartsWith("땅속에서 솟기", System.StringComparison.Ordinal), Is.EqualTo(hears));
        }
        #endregion

        #region WildOnesAllocateNothingPerFrame - 쉬고, 울고, 하늘에서 옮겨 다니는 동안 새로 할당하는 메모리가 없음
        [Test]
        public void WildOnesAllocateNothingPerFrame()
        {
            AddFloor();
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.forward * 80f, 1);
            EnemyController harpy = Spawn(Prefabs + "Harpy", Data + "Harpy", Vector3.back * 80f, 2);
            Settle(wolf, Vector3.forward * 80f, HerdKind.Wolf, DayPart.Day);
            Settle(harpy, Vector3.back * 140f, HerdKind.Harpy, DayPart.Day);
            RunUntil(harpy, "맴돌기 · 맴돌기", 4f);
            Assert.That(() => Run(2f), Is.Not.AllocatingGCMemory());
            Settle(wolf, Vector3.forward * 180f, HerdKind.Wolf, DayPart.Evening);
            Assert.That(() => Run(2f), Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region Settle - 그 몬스터에게 그 때에 있을 곳을 알림 (쉬는 곳은 태어난 자리)
        /// <param name="body">몬스터</param>
        /// <param name="home">있을 곳</param>
        /// <param name="kind">종</param>
        /// <param name="part">때</param>
        /// <param name="isRaining">비가 오는지</param>
        /// <param name="duty">몇 번째 일인지</param>
        static void Settle(EnemyController body, Vector3 home, HerdKind kind, DayPart part, bool isRaining = false, int duty = 0)
        {
            // 거기서 하는 일
            HauntEntry haunt = Haunt(kind, part, isRaining, duty);
            body.Settle(body.Lair, home, home, haunt, haunt.Pace);
        }
        #endregion

        #region Haunt - 그 종이 그 때에 있을 곳과 하는 일 (진짜 무리 데이터)
        /// <param name="kind">종</param>
        /// <param name="part">때</param>
        /// <param name="isRaining">비가 오는지</param>
        /// <param name="duty">몇 번째 일인지</param>
        static HauntEntry Haunt(HerdKind kind, DayPart part, bool isRaining = false, int duty = 0) => AssetDatabase.LoadAssetAtPath<HerdSO>($"Assets/Data/Herds/{kind}.asset").Duties[duty].At(part, isRaining);
        #endregion
    }
}
