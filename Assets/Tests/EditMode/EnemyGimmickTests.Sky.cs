using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 와이번·하피: 날아오르기, 그림자로 지나간 다음 채 올리기, 내리꽂기, 하늘에서 감전돼 떨어지기, 꼬리, 노래로 홀리기, 둥지로 채 가기
    public sealed partial class EnemyGimmickTests
    {
        #region WyvernCirclesHigh - 태어나면 바로 날개를 펴고 날아올라 집 위를 맴돎 (땅 위 12m). 사람이 멀면 싸우는 적에 안 셈
        [Test]
        public void WyvernCirclesHigh()
        {
            AddFloor();
            EnemyController wyvern = SpawnPortal("Wyvern", Vector3.forward * 80f);
            RunUntil(wyvern, "날아오르기 · 날개 펴기", Notice);
            Assert.That(wyvern.IsAloft, Is.False);
            RunUntil(wyvern, "맴돌기 · 맴돌기", 3.5f);
            Run(5f);
            Assert.That(wyvern.IsAloft, Is.True);
            Assert.That(wyvern.transform.position.y, Is.EqualTo(12f).Within(0.5f));
            Assert.That(wyvern.FlatDistance(Vector3.forward * 80f), Is.EqualTo(14f).Within(1f));
            Assert.That(_field.InCombat, Is.False);
        }
        #endregion

        #region WyvernLiftsAndDrops - 그림자로 두 번 지나가고, 노려보다 내려와 채서, 5초에 10m까지 올라가 거기서 떨어뜨림. 싸움마다 한 번이고 그다음은 내리꽂기
        [Test]
        public void WyvernLiftsAndDrops()
        {
            AddFloor();
            EnemyController wyvern = SpawnPortal("Wyvern", Vector3.forward * 20f);
            RunUntil(wyvern, "채 올리기 · 그림자로 지나가기", 3.8f);
            RunUntil(wyvern, "채 올리기 · 노려보기", 8f);
            Assert.That(_person.IsHeld, Is.False);
            RunUntil(wyvern, "채 올리기 · 높이 오르기", 3f);
            Assert.That(_person.IsHeld, Is.True);
            Assert.That(_person.IsSwallowed, Is.False);
            Run(4.8f);
            Assert.That(_person.IsHeld, Is.True);
            RunUntil(wyvern, "채 올리기 · 솟아오르기", 0.4f);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(_person.transform.position.y, Is.EqualTo(10f).Within(0.5f));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            _person.transform.position = Vector3.zero;
            RunUntil(wyvern, "내리꽂기 · 맴돌기", 3f);
        }
        #endregion

        #region DiveHitsOnlyWhereItAimed - 날개를 접은 다음 서 있으면 맞고(32), 정한 자리에서 비키면 안 맞음
        /// <param name="aside">내리꽂기 시작한 다음 옆으로 비킨 거리 (m)</param>
        /// <param name="damage">받을 피해</param>
        [TestCase(0f, 32f)]
        [TestCase(1.5f, 32f)]
        [TestCase(2.5f, 0f)]
        public void DiveHitsOnlyWhereItAimed(float aside, float damage)
        {
            EnemyController wyvern = DivingWyvern();
            RunUntil(wyvern, "내리꽂기 · 날개 접기", 4f);
            RunUntil(wyvern, "내리꽂기 · 내리꽂기", 1.2f);
            _person.transform.position = Vector3.right * aside;
            RunUntil(wyvern, "내리꽂기 · 솟아오르기", 1.5f);
            Assert.That(PersonHp - _person.Hp, Is.EqualTo(damage));
        }
        #endregion

        #region WyvernStaysAboveTheTree - 나무 밑에 있는 사람에게는 채러도 내리꽂으러도 안 내려옴. 나오면 채러 옴
        [Test]
        public void WyvernStaysAboveTheTree()
        {
            AddFloor();
            // 사람 옆의 나무 (가지가 3m까지 가림)
            TreeView tree = new GameObject("Tree").AddComponent<TreeView>();
            _extras.Add(tree.gameObject);
            tree.transform.position = Vector3.right * 2f;
            _field.RegisterTree(tree);
            EnemyController wyvern = SpawnPortal("Wyvern", Vector3.forward * 20f);
            RunUntil(wyvern, "맴돌기 · 맴돌기", 3.8f);
            for (int i = 0; i < 20; i++)
            {
                Run(0.5f);
                Assert.That(wyvern.DebugDoing, Is.EqualTo("맴돌기 · 맴돌기"));
            }
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            _person.transform.position = Vector3.left * 3f;
            RunUntil(wyvern, "채 올리기 · 그림자로 지나가기", Notice);
        }
        #endregion

        #region ShockDropsTheWyvern - 사람을 채서 오르다 감전되면 놓치고(그 높이에서) 땅까지 떨어져 누웠다가 덤빔. 15초가 지나면 다시 날아오름
        [Test]
        public void ShockDropsTheWyvern()
        {
            AddFloor();
            EnemyController wyvern = SpawnPortal("Wyvern", Vector3.forward * 20f);
            RunUntil(wyvern, "채 올리기 · 높이 오르기", 15f);
            Run(3f);
            wyvern.Unit.TakeSpell(10f, FieldStatus.Shock, SpellElement.Electric, _person);
            RunUntil(wyvern, "경직 · 떨어지기", 0.1f);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(_person.transform.position.y, Is.EqualTo(6f).Within(0.7f));
            _person.transform.position = Vector3.zero;
            RunUntil(wyvern, "경직 · 누워 있기", 2.5f);
            Assert.That(wyvern.IsAloft, Is.False);
            Assert.That(wyvern.transform.position.y, Is.EqualTo(0f).Within(0.01f));
            RunUntil(wyvern, "기본 행동 · 쫓기", 6f);
            Run(5f);
            Assert.That(wyvern.IsAloft, Is.False);
            RunUntil(wyvern, "날아오르기 · 날개 펴기", 14f);
        }
        #endregion

        #region DeadWyvernFalls - 하늘에서 쓰러지면 잡고 있던 사람을 놓치고 땅까지 떨어짐
        [Test]
        public void DeadWyvernFalls()
        {
            AddFloor();
            EnemyController wyvern = SpawnPortal("Wyvern", Vector3.forward * 20f);
            RunUntil(wyvern, "채 올리기 · 높이 오르기", 15f);
            Run(2f);
            Kill(wyvern);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(wyvern.transform.position.y, Is.GreaterThan(3f));
            Run(2f);
            Assert.That(wyvern.transform.position.y, Is.EqualTo(0f).Within(0.01f));
        }
        #endregion

        #region TailNeedsACrowd - 땅에 있는 와이번: 앞에 하나면 물고(24), 둘이 둘러서면 꼬리로 둘 다 후려침
        [Test]
        public void TailNeedsACrowd()
        {
            EnemyController wyvern = GroundedWyvern();
            _person.transform.position = wyvern.transform.position + Vector3.back * 2.5f;
            // 물리기 전 체력
            float before = _person.Hp;
            Run(1.5f);
            Assert.That(_person.Hp, Is.EqualTo(before - 24f));
            FieldUnitController behind = AddPerson(wyvern.transform.position + Vector3.forward * 2.5f);
            before = _person.Hp;
            RunUntil(wyvern, "후려치기 · 치켜들기", 2f);
            RunUntil(wyvern, "후려치기 · 후딜", 1.5f);
            Assert.That(_person.Hp, Is.EqualTo(before - 24f));
            Assert.That(behind.Hp, Is.EqualTo(PersonHp - 24f));
        }
        #endregion

        #region TailSweepsThroughTheFront - 와이번 꼬리: 준비하는 동안 몸 위로 치켜들고, 맞는 순간 앞쪽을 지나고, 다 돌고 나면 뒤에서 아래로 늘어짐
        [Test]
        public void TailSweepsThroughTheFront()
        {
            EnemyController wyvern = GroundedWyvern();
            // 꼬리 끝, 가만히 있을 때의 높이
            Transform blade = wyvern.GetComponentsInChildren<Transform>().Single(part => part.name == "TailBlade");
            float rest = blade.position.y;
            _person.transform.position = wyvern.transform.position + Vector3.back * 2.5f;
            AddPerson(wyvern.transform.position + Vector3.forward * 2.5f);
            RunUntil(wyvern, "후려치기 · 치켜들기", 2f);
            Run(0.45f);
            Assert.That(blade.position.y, Is.GreaterThan(rest + 1f), "치켜들기");
            // 맞기 전 체력
            float before = _person.Hp;
            for (float time = 0f; time < 0.5f && _person.Hp == before; time += Frame) Run(Frame);
            Assert.That(_person.Hp, Is.EqualTo(before - 24f));
            // 몸 가운데에서 꼬리 끝까지 (평면)
            Vector3 reach = Vector3.ProjectOnPlane(blade.position - wyvern.transform.position, Vector3.up);
            Assert.That(Vector3.Angle(wyvern.transform.forward, reach), Is.LessThan(60f), "앞을 지남");
            Assert.That(reach.magnitude, Is.GreaterThan(3f), "뻗음");
            Run(0.9f);
            reach = Vector3.ProjectOnPlane(blade.position - wyvern.transform.position, Vector3.up);
            Assert.That(Vector3.Angle(-wyvern.transform.forward, reach), Is.LessThan(1f), "뒤로 돌아옴");
            Assert.That(blade.position.y, Is.LessThan(rest), "늘어뜨림");
        }
        #endregion

        #region KilledWyvernLowersItsTail - 꼬리를 치켜든 채 쓰러지면 꼬리도 바로 내려감
        [Test]
        public void KilledWyvernLowersItsTail()
        {
            EnemyController wyvern = GroundedWyvern();
            // 꼬리 마디
            LimbSequence[] tail = wyvern.GetComponentsInChildren<LimbSequence>();
            _person.transform.position = wyvern.transform.position + Vector3.back * 2.5f;
            AddPerson(wyvern.transform.position + Vector3.forward * 2.5f);
            RunUntil(wyvern, "후려치기 · 치켜들기", 2f);
            Run(0.3f);
            Assert.That(tail.Count(limb => limb.transform.localRotation == Quaternion.identity), Is.EqualTo(0));
            Kill(wyvern);
            Assert.That(tail.Count(limb => limb.transform.localRotation != Quaternion.identity), Is.EqualTo(0));
        }
        #endregion

        #region SongCharmsTwoMercenaries - 하피 하나만 노래해서 모험가 셋 가운데 둘을 홀리고 마법사는 안 홀림. 노래하는 하피가 맞으면 다 깨고, 무리는 다시 안 부름
        [Test]
        public void SongCharmsTwoMercenaries()
        {
            AddFloor();
            // 모험가 셋과 하피 넷
            FieldUnitController[] mercenaries = { AddPerson(Vector3.left * 3f), AddPerson(Vector3.right * 3f), AddPerson(Vector3.back * 3f) };
            EnemyController[] harpies = Enumerable.Range(0, 4).Select(i => SpawnPortal("Harpy", new Vector3(i * 2f - 3f, 0f, 14f))).ToArray();
            Run(3.5f);
            // 노래하는 하피
            EnemyController singer = harpies.Single(harpy => harpy.DebugDoing == "노래로 홀리기 · 노래하기");
            Assert.That(mercenaries.Count(person => person.IsCharmed), Is.EqualTo(2));
            Assert.That(_person.IsCharmed, Is.False);
            Assert.That(harpies.Any(harpy => harpy.DebugDoing.StartsWith("채 올리기", System.StringComparison.Ordinal)), Is.False);
            singer.Unit.TakeDamage(1f, _person);
            Assert.That(mercenaries.Any(person => person.IsCharmed), Is.False);
            Run(0.5f);
            Assert.That(singer.DebugDoing, Is.EqualTo("노래로 홀리기 · 노래가 끊김"));
            Run(4f);
            Assert.That(harpies.Any(harpy => harpy.DebugDoing.StartsWith("노래로 홀리기", System.StringComparison.Ordinal)), Is.False);
        }
        #endregion

        #region HarpyCarriesToTheNest - 하피는 사람을 채서 10m 올라가 태어난 자리로 데려가 내려놓고, 둥지에 있는 사람은 다시 안 채고 할큄
        [Test]
        public void HarpyCarriesToTheNest()
        {
            AddFloor();
            // 둥지와 하피
            Vector3 nest = Vector3.forward * 20f;
            EnemyController harpy = SpawnPortal("Harpy", nest);
            RunUntil(harpy, "채 올리기 · 노려보기", 4f);
            RunUntil(harpy, "채 올리기 · 높이 오르기", 4f);
            RunUntil(harpy, "채 올리기 · 둥지로 날아가기", 5.2f);
            Assert.That(_person.transform.position.y, Is.EqualTo(10f).Within(0.6f));
            RunUntil(harpy, "채 올리기 · 솟아오르기", 8f);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That((_person.transform.position - nest).magnitude, Is.LessThan(0.3f));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            RunUntil(harpy, "할퀴기 · 날아가기", 2f);
            Run(4f);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(_person.Hp, Is.LessThan(PersonHp));
        }
        #endregion

        #region WoundedHarpyLetsGo - 채 가던 하피가 크게 다치면(체력 3분의 1 이하) 그 높이에서 놓치고 솟아오름
        [Test]
        public void WoundedHarpyLetsGo()
        {
            AddFloor();
            EnemyController harpy = SpawnPortal("Harpy", Vector3.forward * 20f);
            RunUntil(harpy, "채 올리기 · 높이 오르기", 8f);
            Run(2f);
            harpy.Unit.TakeDamage(harpy.Unit.MaxHp * 0.7f, _person);
            RunUntil(harpy, "채 올리기 · 솟아오르기", 0.1f);
            Assert.That(_person.IsHeld, Is.False);
            Assert.That(_person.transform.position.y, Is.EqualTo(4f).Within(0.6f));
        }
        #endregion

        #region HalvedHarpiesFlyAway - 넷 가운데 둘이 쓰러지면 남은 하피는 하늘로 달아남
        [Test]
        public void HalvedHarpiesFlyAway()
        {
            AddFloor();
            EnemyController[] harpies = Enumerable.Range(0, 4).Select(i => SpawnPortal("Harpy", new Vector3(i * 2f - 3f, 0f, 14f))).ToArray();
            Run(4f);
            Kill(harpies[0]);
            Kill(harpies[1]);
            RunUntil(harpies[2], "달아나기 · 달아나기", 2f);
            // 달아나기 시작한 거리
            float from = harpies[2].FlatDistance(_person.transform.position);
            Run(3f);
            Assert.That(harpies[2].FlatDistance(_person.transform.position), Is.GreaterThan(from + 10f));
            Assert.That(harpies[2].transform.position.y, Is.GreaterThan(5f));
        }
        #endregion

        #region BrinkIsAtTheBluff - 벼랑 위에서는 걸어서 떨어질 끝과 바깥 쪽을 찾고, 평지 가운데에서는 못 찾음. 하늘에서 재면 벼랑 위가 땅임
        [Test]
        public void BrinkIsAtTheBluff()
        {
            // 하늘 높이 놓은 시험용 평지
            GameObject ground = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/TestGround.prefab"), High, Quaternion.identity);
            _extras.Add(ground);
            Physics.SyncTransforms();
            // 벼랑 위 (남쪽 끝에서 4m)
            Vector3 top = ground.transform.Find("Bluff/Top").position + Vector3.back * 6f;
            Assert.That(FieldService.Below(top + Vector3.up * 20f).y, Is.EqualTo(GroundHeight + 10f).Within(0.05f));
            Assert.That(FieldService.FindBrink(FieldService.Sample(top), 25f, out Vector3 brink, out Vector3 outward), Is.True);
            Assert.That(brink.y, Is.EqualTo(GroundHeight + 10f).Within(0.2f));
            Assert.That(Vector3.Distance(brink, top), Is.LessThan(5f));
            Assert.That(FieldService.Below(brink + outward * 1.5f).y, Is.EqualTo(GroundHeight).Within(0.05f));
            Assert.That(FieldService.FindBrink(FieldService.Sample(High), 25f, out _, out _), Is.False);
        }
        #endregion

        #region FlyersAllocateNothingPerFrame - 날고 채고 떨어뜨리고 내리꽂고, 할퀴는 동안 새로 할당하는 메모리가 없음
        [Test]
        public void FlyersAllocateNothingPerFrame()
        {
            EnemyController wyvern = DivingWyvern();
            Run(12f);
            Assert.That(() => Run(12f), Is.Not.AllocatingGCMemory());
            wyvern.Unit.TakeSpell(10f, FieldStatus.Shock, SpellElement.Electric, _person);
            Run(4f);
            Assert.That(() => Run(4f), Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region AddFloor - 하늘에서 재는 땅을 놓음 (윗면이 0m)
        void AddFloor()
        {
            // 넓은 바닥
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _extras.Add(floor);
            floor.transform.position = Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(400f, 1f, 400f);
            Physics.SyncTransforms();
        }
        #endregion

        #region DivingWyvern - 채 올리기를 헛친 다음(사람이 비켜서) 내리꽂으려고 맴도는 와이번. 사람은 가운데에 서 있음
        EnemyController DivingWyvern()
        {
            AddFloor();
            EnemyController wyvern = SpawnPortal("Wyvern", Vector3.forward * 20f);
            RunUntil(wyvern, "채 올리기 · 내려와 채기", 14f);
            Run(0.45f);
            _person.transform.position = Vector3.right * 6f;
            RunUntil(wyvern, "채 올리기 · 솟아오르기", 1.5f);
            Assert.That(_person.IsHeld, Is.False);
            _person.transform.position = Vector3.zero;
            RunUntil(wyvern, "내리꽂기 · 맴돌기", 2.5f);
            return wyvern;
        }
        #endregion

        #region GroundedWyvern - 하늘에서 감전돼 떨어졌다가 일어난 와이번
        EnemyController GroundedWyvern()
        {
            EnemyController wyvern = DivingWyvern();
            wyvern.Unit.TakeSpell(1f, FieldStatus.Shock, SpellElement.Electric, _person);
            RunUntil(wyvern, "기본 행동 · 쫓기", 8f);
            return wyvern;
        }
        #endregion
    }
}
