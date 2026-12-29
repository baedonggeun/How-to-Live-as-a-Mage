using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>섬의 새 확인 (진짜 새 데이터로 파티 자리를 옮겨 가며 봄). 이 파일은 땅마다 앉는 새와 떨어진 고기: 안 보일 때 앉고, 누가 다가오면 한꺼번에 날아가고, 맞은 만큼만 떨어지고, 잡은 새는 사흘 뒤에 옴</summary>
    public sealed partial class BirdServiceTests
    {
        /// <summary>한 번에 돌리는 시간 (초. 거리를 다시 재는 간격과 같음)</summary>
        const float Beat = 0.25f;

        /// <summary>파티가 한 번에 걷는 거리 (m. 이보다 멀리 옮겨지면 옮겨진 것으로 침)</summary>
        const float Stride = 10f;

        /// <summary>떼가 다 날아가 없어지기까지 넉넉한 시간 (초)</summary>
        const float GoneSeconds = 11f;

        /// <summary>새 데이터 폴더</summary>
        const string Data = "Assets/Data/Birds/";

        /// <summary>앉는 자리 (파티는 그 남쪽에서 다가감)</summary>
        static readonly Vector3 At = Vector3.forward * 500f;

        /// <summary>시험이 만든 것</summary>
        readonly List<GameObject> _made = new();

        /// <summary>둘레의 몸을 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _near = new();

        /// <summary>마법사</summary>
        FieldUnitController _person;

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>새 판 데이터</summary>
        BirdEntry _data;

        /// <summary>새 캡슐</summary>
        BirdService _birds;

        /// <summary>오늘, 지금 때, 비가 오는지</summary>
        int _day;
        DayPart _part;
        bool _raining;

        #region SetUp - 넓은 바닥과 마법사와 현장 규칙
        [SetUp]
        public void SetUp()
        {
            Random.InitState(7);
            (_day, _part, _raining) = (1, DayPart.Day, false);
            // 윗면이 0m인 바닥
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(floor);
            floor.transform.position = new Vector3(0f, -0.5f, 500f);
            floor.transform.localScale = new Vector3(3000f, 1f, 3000f);
            Physics.SyncTransforms();
            _person = Make("Person").AddComponent<FieldUnitController>();
            _person.Init(1000f);
            _field = new FieldService(_person);
            _data = new BirdEntry();
        }
        #endregion

        #region TearDown - 만든 것과 나온 새를 지움
        [TearDown]
        public void TearDown()
        {
            foreach (BirdController bird in Object.FindObjectsByType<BirdController>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(bird.gameObject);
            foreach (EnemyController body in Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(body.gameObject);
            foreach (GameObject made in _made) Object.DestroyImmediate(made);
            _made.Clear();
            if (_ground.valid) _ground.Remove();
        }
        #endregion

        #region SeatedBeforeTheyAreSeen - 눈에 보이기 전(100m)에 벌써 앉아 있고, 조금 더 멀어져야(130m) 치워짐
        [Test]
        public void SeatedBeforeTheyAreSeen()
        {
            Open(300f, Spot("Quail", 10));
            Walk(105f);
            Assert.That(Birds("Quail"), Is.Empty);
            Walk(95f);
            Assert.That(Birds("Quail"), Has.Count.EqualTo(10));
            Assert.That(Birds("Quail").All(IsSeated), Is.True);
            Walk(125f);
            Assert.That(Birds("Quail"), Has.Count.EqualTo(10));
            Walk(140f);
            Assert.That(Birds("Quail"), Is.Empty);
        }
        #endregion

        #region AllFlyWhenSomebodyComes - 새마다 정한 거리까지는 앉아 있고, 그 안으로 들어가면 한꺼번에 반대쪽으로 날아가 없어짐
        /// <param name="bird">새</param>
        /// <param name="count">앉는 수</param>
        /// <param name="distance">날아가는 거리 (m)</param>
        [TestCase("Seagull", 5, 12f)]
        [TestCase("Pheasant", 3, 8f)]
        [TestCase("Quail", 10, 12f)]
        [TestCase("Crane", 4, 20f)]
        public void AllFlyWhenSomebodyComes(string bird, int count, float distance)
        {
            Open(60f, Spot(bird, count));
            Walk(distance + 0.6f);
            Wait(2f);
            Assert.That(Birds(bird).Count(IsSeated), Is.EqualTo(count));
            Walk(distance - 0.6f);
            Wait(3f);
            Assert.That(Birds(bird), Has.Count.EqualTo(count));
            Assert.That(Birds(bird).All(one => one.transform.position.y > 4f && one.transform.position.z > At.z + 5f), Is.True);
            Wait(GoneSeconds);
            Assert.That(Birds(bird), Is.Empty);
        }
        #endregion

        #region TheyClearTheSlope - 오르막 쪽으로 날아가면 그만큼 가파르게 올라서 비탈에 안 박힘
        [Test]
        public void TheyClearTheSlope()
        {
            // 앉는 자리 5m 뒤에서 시작하는 40도 비탈
            Transform slope = Cliff(new Vector3(300f, 10f, 200f), Vector3.zero);
            slope.rotation = Quaternion.Euler(-40f, 0f, 0f);
            slope.position = At + Vector3.forward * 5f + slope.forward * 100f - slope.up * 5f;
            Physics.SyncTransforms();
            Open(50f, Spot("Quail", 10));
            Walk(8f);
            Assert.That(CountInRock(GoneSeconds), Is.Zero);
            Assert.That(Birds("Quail"), Is.Empty);
        }
        #endregion

        #region TheyComeBackUnseen - 날아간 자리에는 그 자리에서 기다려도 안 돌아오고, 멀어졌다 오면 다시 앉아 있음
        [Test]
        public void TheyComeBackUnseen()
        {
            Open(60f, Spot("Pheasant", 3));
            Walk(5f);
            Wait(GoneSeconds);
            Walk(90f);
            Wait(5f);
            Assert.That(Birds("Pheasant"), Is.Empty);
            Walk(105f);
            Walk(95f);
            Assert.That(Birds("Pheasant").Count(IsSeated), Is.EqualTo(3));
        }
        #endregion

        #region ArrivedPartySeesThemSeated - 들어오거나 옮겨진 자리가 가까우면 바로 앉아 있음 (화면이 덮여 있는 동안)
        [Test]
        public void ArrivedPartySeesThemSeated()
        {
            Open(30f, Spot("Seagull", 5));
            Assert.That(Birds("Seagull").Count(IsSeated), Is.EqualTo(5));
            Walk(5f);
            Move(300f);
            Assert.That(Birds("Seagull"), Is.Empty);
            Move(30f);
            Assert.That(Birds("Seagull").Count(IsSeated), Is.EqualTo(5));
        }
        #endregion

        #region GrazersPassHuntersScare - 초식 동물이 곁에 와도 앉아 있고, 육식 동물이나 몬스터가 오면 날아감. 그 몬스터가 쓰러졌으면 안 놀람
        [Test]
        public void GrazersPassHuntersScare()
        {
            Open(50f, Spot("Quail", 10));
            // 곁에 온 몬스터
            EnemyController beast = Object.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyController>("Assets/Prefabs/World/Enemy.prefab"), At + Vector3.right * 6f, Quaternion.identity);
            beast.Init(AssetDatabase.LoadAssetAtPath<MonsterSO>("Assets/Data/Monsters/Island/Deer.asset"), _field, "home", 1);
            _field.IsGrazer = _ => true;
            Wait(1f);
            Assert.That(Birds("Quail").Count(IsSeated), Is.EqualTo(10));
            _field.IsGrazer = _ => false;
            Wait(1f);
            Assert.That(Birds("Quail").Count(IsSeated), Is.Zero);
            beast.Unit.TakeDamage(float.MaxValue, null);
            Walk(105f);
            Walk(95f);
            Assert.That(Birds("Quail").Count(IsSeated), Is.EqualTo(10));
        }
        #endregion

        #region WatchingAllocatesNothing - 새가 앉아 있고 독수리와 까마귀와 박쥐가 다 나와 있는 동안 새로 쓰는 메모리가 없음
        [Test]
        public void WatchingAllocatesNothing()
        {
            _part = DayPart.Evening;
            Open(60f, Spot("Quail", 10, 60f), Nest(2));
            _birds.FindCarrion = into => into.AddRange(_carrion);
            _carrion.Clear();
            _carrion.Add(new CarrionSpec(At + Vector3.left * 60f, 9));
            _birds.BatsAt = _ => 14;
            _birds.SetRoosts(new[] { new RoostSpec("bat_cave", Make("Mouth").transform) });
            _person.transform.position = Vector3.forward * 200f;
            _birds.Open(_person.transform.position);
            Wait(20f);
            Assert.That(new[] { Birds("Quail").Count, Birds("Crow").Count, Birds("Bat").Count, Eagles().Length }, Is.EqualTo(new[] { 0, 9, 14, 0 }));
            Move(60f);
            Assert.That(new[] { Birds("Quail").Count, Eagles().Length }, Is.EqualTo(new[] { 10, 2 }));
            Wait(20f);
            Assert.That(() => Wait(5f), Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region OnlyTheHitFall - 떼에서 맞은 둘만 떨어지고 나머지는 날아감. 그 둘은 사흘 뒤에 옴
        [Test]
        public void OnlyTheHitFall()
        {
            Open(50f, Spot("Quail", 10));
            foreach (BirdController hit in Birds("Quail").Take(2).ToArray()) hit.Unit.TakeDamage(1f, _person);
            Assert.That(Birds("Quail"), Has.Count.EqualTo(8));
            Wait(2f);
            Assert.That(Birds("Quail").Count(IsSeated), Is.Zero);
            Assert.That(Meats(), Has.Count.EqualTo(2));
            foreach ((int day, int seated) in new[] { (1, 8), (3, 8), (4, 10) })
            {
                _day = day;
                Walk(140f);
                Walk(95f);
                Assert.That(Birds("Quail").Count(IsSeated), Is.EqualTo(seated), $"{day}일째");
            }
        }
        #endregion

        #region ForgettingRefillsTheFlock - 디버그로 잡은 기록을 지우면 남은 새가 앉아 있던 자리도 바로 다 참. 사람이 곁에 서 있던 자리는 비어 있다가, 멀어졌다 오면 다 앉아 있음
        [Test]
        public void ForgettingRefillsTheFlock()
        {
            Open(50f, Spot("Quail", 10));
            foreach (BirdController hit in Birds("Quail").Take(4).ToArray()) hit.Unit.TakeDamage(1f, _person);
            Walk(140f);
            Walk(50f);
            Assert.That(Birds("Quail").Count(IsSeated), Is.EqualTo(6));
            _birds.DebugForget();
            Assert.That(Birds("Quail").Count(IsSeated), Is.EqualTo(10));
            Birds("Quail")[0].Unit.TakeDamage(1f, _person);
            Walk(5f);
            Wait(GoneSeconds);
            _birds.DebugForget();
            Assert.That(Birds("Quail"), Is.Empty);
            Walk(105f);
            Walk(95f);
            Assert.That(Birds("Quail").Count(IsSeated), Is.EqualTo(10));
        }
        #endregion

        #region AnySpellDropsABird - 피해가 없는 주문에 맞아도 떨어짐
        [Test]
        public void AnySpellDropsABird()
        {
            Open(50f, Spot("Crane", 2));
            Birds("Crane")[0].Unit.TakeSpell(0f, FieldStatus.None, SpellElement.Air, _person);
            Assert.That(Birds("Crane"), Has.Count.EqualTo(1));
        }
        #endregion

        #region LandingSpellScares - 주문이 곁에 떨어지면 안 맞았어도 날아가고, 놀라는 거리보다 멀면 그대로 있음
        [Test]
        public void LandingSpellScares()
        {
            Open(50f, Spot("Quail", 10));
            _field.ReportSpellLanded(At + Vector3.right * 15f, SpellElement.Fire);
            Wait(1f);
            Assert.That(Birds("Quail").Count(IsSeated), Is.EqualTo(10));
            _field.ReportSpellLanded(At + Vector3.right * 9f, SpellElement.Fire);
            Wait(1f);
            Assert.That(Birds("Quail").Count(IsSeated), Is.Zero);
        }
        #endregion

        #region NobodySitsAtNight - 밤이 되면 날아가고, 밤에 오면 아무도 없고, 새벽에는 멀리서부터 다시 앉아 있음
        [Test]
        public void NobodySitsAtNight()
        {
            Open(50f, Spot("Seagull", 5));
            _part = DayPart.Night;
            Wait(GoneSeconds);
            Assert.That(Birds("Seagull"), Is.Empty);
            _birds.Open(_person.transform.position);
            Assert.That(Birds("Seagull"), Is.Empty);
            _part = DayPart.Dawn;
            Wait(1f);
            Assert.That(Birds("Seagull"), Is.Empty);
            Walk(90f);
            Assert.That(Birds("Seagull").Count(IsSeated), Is.EqualTo(5));
        }
        #endregion

        #region MeatIsPickedOnce - 날아가다 맞은 새는 땅에 떨어져 주울 수 있게 되고, 한 번 주우면 없어짐
        [Test]
        public void MeatIsPickedOnce()
        {
            Open(50f, Spot("Crane", 3));
            Walk(15f);
            Wait(2f);
            // 하늘에서 맞은 새
            BirdController shot = Birds("Crane")[0];
            Assert.That(shot.transform.position.y, Is.GreaterThan(3f));
            Assert.That(shot.Meat.gameObject.activeSelf, Is.False);
            shot.Unit.TakeDamage(5f, _person);
            Assert.That(Meats(), Is.Empty);
            Wait(3f);
            Assert.That(shot.transform.position.y, Is.EqualTo(0f).Within(0.05f));
            Assert.That(Meats().Single(), Is.SameAs(shot.Meat));
            Assert.That(shot.Meat.Id, Is.EqualTo("bird_meat"));
            Assert.That(_birds.Pick(shot.Meat), Is.True);
            Assert.That(_birds.Pick(shot.Meat), Is.False);
        }
        #endregion

        #region FarMeatIsGone - 떨어진 고기는 150m까지 남아 있고, 더 멀어지면 없어짐
        [Test]
        public void FarMeatIsGone()
        {
            Open(50f, Spot("Pheasant", 1));
            BirdController shot = Birds("Pheasant")[0];
            shot.Unit.TakeDamage(1f, _person);
            Wait(1f);
            Walk(140f);
            Assert.That(Meats(), Has.Count.EqualTo(1));
            Walk(160f);
            Assert.That(_birds.Pick(shot.Meat), Is.False);
        }
        #endregion

        #region Open - 그 자리와 둥지로 새 캡슐을 만들고, 파티가 그 거리에서 들어옴
        /// <param name="distance">앉는 자리에서 떨어진 거리 (m)</param>
        /// <param name="places">앉는 자리와 둥지</param>
        void Open(float distance, params Component[] places)
        {
            LogAssert.ignoreFailingMessages = true;
            // 씬 참조 (인스펙터 칸)
            var view = Make("Birds").AddComponent<BirdsView>();
            var fields = new SerializedObject(view);
            Fill(fields.FindProperty("_spots"), places.OfType<BirdSpotView>().ToArray());
            Fill(fields.FindProperty("_nests"), places.OfType<EagleNestView>().ToArray());
            fields.FindProperty("_eagle").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EagleSO>(Data + "Eagle.asset");
            fields.FindProperty("_crow").objectReferenceValue = Bird("Crow");
            fields.FindProperty("_bat").objectReferenceValue = Bird("Bat");
            fields.FindProperty("_small").objectReferenceValue = Bird("SmallBird");
            fields.ApplyModifiedPropertiesWithoutUndo();
            _birds = new BirdService(_data, view, _field, () => _day, () => _part, () => _raining);
            _person.transform.position = At + Vector3.back * distance;
            _birds.Open(_person.transform.position);
        }
        #endregion

        #region Fill - 인스펙터 목록 칸을 채움
        /// <param name="list">칸</param>
        /// <param name="items">넣을 것</param>
        static void Fill(SerializedProperty list, Component[] items)
        {
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
        #endregion

        #region Bird - 진짜 새 데이터
        /// <param name="name">데이터 이름</param>
        static BirdSO Bird(string name) => AssetDatabase.LoadAssetAtPath<BirdSO>(Data + name + ".asset");
        #endregion

        #region Spot - 앉는 자리 하나
        /// <param name="bird">새</param>
        /// <param name="count">앉는 수</param>
        /// <param name="aside">동쪽으로 비킨 거리 (m)</param>
        BirdSpotView Spot(string bird, int count, float aside = 0f)
        {
            var spot = Make("Spot").AddComponent<BirdSpotView>();
            spot.transform.position = At + Vector3.right * aside;
            var fields = new SerializedObject(spot);
            fields.FindProperty("_bird").objectReferenceValue = Bird(bird);
            fields.FindProperty("_count").intValue = count;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return spot;
        }
        #endregion

        #region Make - 시험 끝에 지울 오브젝트
        /// <param name="name">이름</param>
        GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }
        #endregion

        #region Walk - 파티가 앉는 자리에서 그만큼 떨어진 데까지 걸어감
        /// <param name="distance">떨어진 거리 (m)</param>
        void Walk(float distance)
        {
            Vector3 to = At + Vector3.back * distance;
            while (_person.transform.position != to)
            {
                _person.transform.position = Vector3.MoveTowards(_person.transform.position, to, Stride);
                Wait(Beat);
            }
        }
        #endregion

        #region Move - 파티가 앉는 자리에서 그만큼 떨어진 데로 바로 옮겨짐
        /// <param name="distance">떨어진 거리 (m)</param>
        void Move(float distance)
        {
            _person.transform.position = At + Vector3.back * distance;
            Wait(Beat);
        }
        #endregion

        #region Wait - 파티는 가만히 있고 새만 그만큼 돌림
        /// <param name="seconds">시간 (초)</param>
        void Wait(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / Beat); i > 0; i--) _birds.Step(_person.transform.position, Beat);
        }
        #endregion

        #region Cliff - 하늘을 막는 땅 덩어리 (바닥이 0m)
        /// <param name="size">크기 (m)</param>
        /// <param name="at">바닥 가운데</param>
        Transform Cliff(Vector3 size, Vector3 at)
        {
            Transform cliff = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            _made.Add(cliff.gameObject);
            cliff.localScale = size;
            cliff.position = at + Vector3.up * (size.y * 0.5f);
            Physics.SyncTransforms();
            return cliff;
        }
        #endregion

        #region CountInRock - 파티는 가만히 있고 새만 그만큼 돌리면서, 땅속에 들어간 새를 셈
        /// <param name="seconds">시간 (초)</param>
        int CountInRock(float seconds)
        {
            int count = 0;
            for (float time = 0f; time < seconds; time += 0.05f)
            {
                _birds.Step(_person.transform.position, 0.05f);
                _field.FindInRadius(FieldTeam.Enemy, At, 2000f, _near);
                count += _near.Count(bird => bird.transform.position.y < FieldService.GroundAt(bird.transform.position).y - 0.05f);
            }
            return count;
        }
        #endregion

        #region Birds - 산 새 가운데 그 새 (치운 것은 시험에서 바로 안 지워져서 등록으로 셈)
        /// <param name="bird">새 데이터 이름</param>
        List<BirdController> Birds(string bird)
        {
            _field.FindInRadius(FieldTeam.Enemy, At, 2000f, _near);
            return _near.Select(unit => unit.GetComponent<BirdController>()).Where(one => one != null && one.Bird.name == bird).ToList();
        }
        #endregion

        #region IsSeated - 땅에 앉아 있는지
        /// <param name="bird">볼 새</param>
        static bool IsSeated(BirdController bird) => bird.transform.position.y < 0.05f;
        #endregion

        #region Meats - 땅에 떨어져 주울 수 있는 고기 지점
        static List<InteractPointView> Meats() => Object.FindObjectsByType<InteractPointView>(FindObjectsSortMode.None).ToList();
        #endregion
    }
}
