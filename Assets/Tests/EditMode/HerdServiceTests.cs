using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>무리 나타내기 확인 (진짜 무리 데이터로 파티 자리를 옮겨 가며 봄): 가까우면 사는 수만큼 나오고 멀면 사라짐, 잡은 만큼 줄고 다시 가면 남은 수만큼, 우두머리가 쓰러지면 줄어든 만큼 흩어짐, 시체는 며칠 남음. 편집 화면에서는 치울 때마다 'Destroy' 에러가 남아서 로그를 무시함</summary>
    public sealed partial class HerdServiceTests
    {
        /// <summary>한 프레임으로 치는 시간 (초)</summary>
        const float Frame = 0.05f;

        /// <summary>자리마다 지금 모습</summary>
        readonly Dictionary<string, HabitatSpec> _homes = new(StringComparer.Ordinal);

        /// <summary>시험이 만든 것</summary>
        readonly List<GameObject> _made = new();

        /// <summary>등록된 적 (놓은 차례)</summary>
        readonly List<EnemyController> _bodies = new();

        /// <summary>판 데이터</summary>
        HerdEntry _data;

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>무리 캡슐</summary>
        HerdService _herds;

        /// <summary>오늘</summary>
        int _day;

        /// <summary>지금 때</summary>
        DayPart _part;

        /// <summary>우두머리가 쓰러지면 그 자리가 다 비는지 (퀸의 늪. 아니면 절반)</summary>
        bool _emptied;

        #region SetUp - 원점에서 북쪽 1000m에 늑대, 동쪽 1000m에 슬라임, 서쪽 1000m에 토끼
        [SetUp]
        public void SetUp()
        {
            UnityEngine.Random.InitState(7);
            _day = 1;
            _part = DayPart.Day;
            _emptied = false;
            _homes.Clear();
            _homes["wolf"] = new HabitatSpec(HerdKind.Wolf, 6);
            _homes["slime"] = new HabitatSpec(HerdKind.Slime, 4);
            _homes["rabbit"] = new HabitatSpec(HerdKind.Rabbit, 0);
            FieldUnitController person = Make("Person").AddComponent<FieldUnitController>();
            person.Init(1000f);
            _field = new FieldService(person);
            _field.EnemyRegistered += _bodies.Add;
            _data = new HerdEntry();
            _herds = Create(new[] { Point("wolf", Vector3.forward * 1000f), Point("slime", Vector3.right * 1000f), Point("rabbit", Vector3.left * 1000f) });
        }
        #endregion

        #region TearDown - 만든 것을 지움
        [TearDown]
        public void TearDown()
        {
            foreach (EnemyController body in _bodies)
                if (body != null) Object.DestroyImmediate(body.gameObject);
            _bodies.Clear();
            foreach (GameObject made in _made) Object.DestroyImmediate(made);
            _made.Clear();
        }
        #endregion

        #region AppearsNearAndHidesFar - 멀면 없고, 가까이 가면 한 프레임에 하나씩 그 수만큼 나오고, 나타난 거리보다 조금 멀어진 것으로는 안 사라지고, 더 멀어지면 다 사라짐
        [Test]
        public void AppearsNearAndHidesFar()
        {
            LogAssert.ignoreFailingMessages = true;
            _herds.Open(Vector3.zero);
            Assert.That(Alive(), Is.Zero);
            Assert.That(_herds.IsOut("wolf"), Is.False);
            Walk(Vector3.zero, Vector3.forward * 800f);
            Assert.That(Alive(), Is.EqualTo(6));
            Assert.That(_herds.IsOut("wolf"), Is.True);
            Assert.That(_bodies.Count(body => body.IsLeader), Is.EqualTo(2));
            Assert.That(_bodies.Select(body => body.Pack).Distinct().Count(), Is.EqualTo(1));
            Walk(Vector3.forward * 800f, Vector3.forward * 765f);
            Assert.That(Alive(), Is.EqualTo(6));
            Walk(Vector3.forward * 765f, Vector3.forward * 700f);
            Assert.That(_herds.IsOut("wolf"), Is.False);
            Assert.That(Registered(), Is.Zero);
        }
        #endregion

        #region PlacesOnePerFrame - 걸어서 가까이 가면 한 프레임에 하나씩, 옮겨져 오면 바로 다 놓음
        [Test]
        public void PlacesOnePerFrame()
        {
            LogAssert.ignoreFailingMessages = true;
            _herds.Open(Vector3.forward * 760f);
            Assert.That(Alive(), Is.Zero);
            _herds.Step(Vector3.forward * 785f, 1f);
            Assert.That(Alive(), Is.EqualTo(1));
            _herds.Step(Vector3.forward * 785f, Frame);
            Assert.That(Alive(), Is.EqualTo(2));
            _herds.Step(Vector3.right * 990f, Frame);
            Assert.That(_bodies.Count(body => body.SpawnKey == "slime"), Is.EqualTo(4));
            Assert.That(_bodies.Where(body => body.SpawnKey == "slime").Select(body => body.Pack).Distinct().Count(), Is.EqualTo(4));
        }
        #endregion

        #region KillsAreCounted - 하나 잡을 때마다 한 번 알리고, 갔다 오면 남은 수만큼 있고, 다 잡으면 다시 안 나옴
        [Test]
        public void KillsAreCounted()
        {
            LogAssert.ignoreFailingMessages = true;
            _herds.Open(Vector3.forward * 990f);
            Kill("wolf", 2);
            Assert.That(_homes["wolf"].Count, Is.EqualTo(4));
            _herds.Step(Vector3.zero, Frame);
            _herds.Step(Vector3.forward * 990f, Frame);
            Assert.That(Alive(), Is.EqualTo(4));
            Kill("wolf", 4);
            Assert.That(_homes["wolf"].Count, Is.Zero);
            Assert.That(_herds.IsOut("wolf"), Is.False);
            _herds.Step(Vector3.zero, Frame);
            _herds.Step(Vector3.forward * 990f, Frame);
            Assert.That(Alive(), Is.Zero);
        }
        #endregion

        #region NothingAppearsBeforeTheirEyes - 눈앞에서 그 자리의 수가 늘어도 멀어졌다 올 때까지 안 나오고, 줄었으면 남은 것보다 많이 잡을 때부터 셈
        [Test]
        public void NothingAppearsBeforeTheirEyes()
        {
            LogAssert.ignoreFailingMessages = true;
            _herds.Open(Vector3.left * 990f);
            _homes["rabbit"] = new HabitatSpec(HerdKind.Rabbit, 5);
            for (int i = 0; i < 20; i++) _herds.Step(Vector3.left * 990f, Frame);
            Assert.That(Alive(), Is.Zero);
            _herds.Step(Vector3.zero, Frame);
            _herds.Step(Vector3.left * 990f, Frame);
            Assert.That(Alive(), Is.EqualTo(5));
            _homes["rabbit"] = new HabitatSpec(HerdKind.Rabbit, 3);
            Kill("rabbit", 2);
            Assert.That(_homes["rabbit"].Count, Is.EqualTo(3));
            Kill("rabbit", 1);
            Assert.That(_homes["rabbit"].Count, Is.EqualTo(2));
        }
        #endregion

        #region MergedOnesGoWithTheLast - 쓰러지지 않고 없어진 것(합쳐진 슬라임)이 있어도, 남은 것을 다 잡으면 그 자리는 빔
        [Test]
        public void MergedOnesGoWithTheLast()
        {
            _herds.Open(Vector3.right * 990f);
            // 합쳐져 없어진 둘
            foreach (EnemyController merged in _bodies.Take(2).ToArray())
            {
                _field.RemoveEnemy(merged);
                Object.DestroyImmediate(merged.gameObject);
            }
            Kill("slime", 1);
            Assert.That(_homes["slime"].Count, Is.EqualTo(3));
            Kill("slime", 1);
            Assert.That(_homes["slime"].Count, Is.Zero);
        }
        #endregion

        #region ChiefFallsAndHalfScatters - 족장이 쓰러지면 우두머리가 쓰러졌다고만 알리고, 이제 거기 안 사는 만큼은 무리에서 빠져 잡아도 안 셈. 남은 것은 잡은 만큼 줄고, 갔다 오면 족장 없이 남은 수만큼
        [Test]
        public void ChiefFallsAndHalfScatters()
        {
            LogAssert.ignoreFailingMessages = true;
            _homes["wolf"] = new HabitatSpec(HerdKind.Goblin, 20, 2, true);
            _herds = Create(new[] { Point("wolf", Vector3.forward * 1000f) });
            _herds.Open(Vector3.forward * 990f);
            Assert.That(Alive(), Is.EqualTo(20));
            // 조의 수 (족장의 조와 나머지 열다섯)
            Assert.That(_bodies.Select(body => body.Pack).Distinct().Count(), Is.EqualTo(5));
            // 첫 번째로 놓은 것이 족장
            EnemyController chief = _bodies[0];
            Assert.That(chief.Monster.name, Is.EqualTo("GoblinChief"));
            Kill("wolf", 1);
            Assert.That(chief.Unit.IsAlive, Is.False);
            Assert.That(_homes["wolf"].Count, Is.EqualTo(10));
            Assert.That(Alive(), Is.EqualTo(19));
            // 흩어진 아홉과 남은 열
            Kill("wolf", 19);
            Assert.That(_homes["wolf"].Count, Is.Zero);
            Assert.That(_herds.IsOut("wolf"), Is.False);
            _homes["wolf"] = new HabitatSpec(HerdKind.Goblin, 10, 1);
            _day = 2;
            _herds.Step(Vector3.zero, Frame);
            _herds.Step(Vector3.forward * 990f, Frame);
            Assert.That(Alive(), Is.EqualTo(10));
            Assert.That(_bodies.Any(body => body != null && body.Unit.IsAlive && _field.PackOf(body).Total > 0 && body.Monster.name == "GoblinChief"), Is.False);
        }
        #endregion

        #region ScatteredOnesAreNotCounted - 족장이 쓰러진 뒤 흩어진 아홉을 다 잡아도 남은 열은 그대로
        [Test]
        public void ScatteredOnesAreNotCounted()
        {
            LogAssert.ignoreFailingMessages = true;
            _homes["wolf"] = new HabitatSpec(HerdKind.Goblin, 20, 2, true);
            _herds = Create(new[] { Point("wolf", Vector3.forward * 1000f) });
            _herds.Open(Vector3.forward * 990f);
            Kill("wolf", 1);
            // 흩어지라는 말을 들은 것
            EnemyController[] scattered = _bodies.Where(body => body.Unit.IsAlive && body.TryGetComponent(out FleeGimmick flee) && flee.IsLost).ToArray();
            Assert.That(scattered.Length, Is.EqualTo(9));
            foreach (EnemyController body in scattered) body.Unit.TakeDamage(float.MaxValue, null);
            Assert.That(_homes["wolf"].Count, Is.EqualTo(10));
            Assert.That(_herds.IsOut("wolf"), Is.True);
        }
        #endregion

        #region QueenFallsAndSwampEmpties - 퀸이 쓰러져 늪이 비면 남은 슬라임은 안 세고, 파티가 멀어지면 다 사라져 다시 안 나옴
        [Test]
        public void QueenFallsAndSwampEmpties()
        {
            LogAssert.ignoreFailingMessages = true;
            _homes["slime"] = new HabitatSpec(HerdKind.Swarm, 24, 0, true);
            _herds = Create(new[] { Point("slime", Vector3.right * 1000f) });
            _emptied = true;
            _herds.Open(Vector3.right * 990f);
            Assert.That(_bodies[0].Monster.name, Is.EqualTo("SlimeQueen"));
            Kill("slime", 1);
            Assert.That(_homes["slime"].Count, Is.Zero);
            Assert.That(_herds.IsOut("slime"), Is.False);
            Assert.That(Alive(), Is.EqualTo(23));
            Kill("slime", 5);
            Assert.That(_homes["slime"].Count, Is.Zero);
            _herds.Step(Vector3.zero, Frame);
            Assert.That(Registered(), Is.Zero);
            _herds.Step(Vector3.right * 990f, Frame);
            Assert.That(Alive(), Is.Zero);
        }
        #endregion

        #region FightingOnesStay - 파티를 쫓는 무리는 자리에서 멀어져도 안 사라지고, 싸우다가 태어난 것은 무리와 같이 사라짐
        [Test]
        public void FightingOnesStay()
        {
            LogAssert.ignoreFailingMessages = true;
            _herds.Open(Vector3.forward * 990f);
            // 싸우다가 태어난 하나
            EnemyController born = Object.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyController>("Assets/Prefabs/World/Monsters/Wolf.prefab"), Vector3.forward * 995f, Quaternion.identity);
            born.Init(AssetDatabase.LoadAssetAtPath<MonsterSO>("Assets/Data/Monsters/Island/Wolf.asset"), _field, string.Empty, 5);
            _bodies[0].Wake(_field.Player);
            Assert.That(_bodies[0].IsBusy, Is.True);
            _herds.Step(Vector3.zero, Frame);
            Assert.That(_herds.IsOut("wolf"), Is.True);
            _bodies[0].GiveUp();
            _herds.Step(Vector3.zero, 1f);
            Assert.That(_herds.IsOut("wolf"), Is.False);
            Assert.That(Registered(), Is.Zero);
        }
        #endregion

        #region CorpsesStayForDays - 시체는 쓰러진 곳에 남아 있다가(갔다 와도, 현장을 나갔다 와도) 사흘 뒤 안 보일 때 없어짐
        [Test]
        public void CorpsesStayForDays()
        {
            LogAssert.ignoreFailingMessages = true;
            _herds.Open(Vector3.forward * 990f);
            Kill("wolf", 6);
            Assert.That(_data.Corpses.Count, Is.EqualTo(6));
            // 다시 놓인 시체 수
            int spawned = 0;
            _herds = Create(Object.FindObjectsByType<SpawnPointView>(FindObjectsSortMode.None).Where(point => _homes.ContainsKey(point.Id)).ToArray());
            _herds.CorpseSpawned += body =>
            {
                spawned++;
                _made.Add(body.gameObject);
            };
            _herds.Open(Vector3.zero);
            Assert.That(spawned, Is.Zero);
            _day = 3;
            _herds.Open(Vector3.forward * 990f);
            Assert.That(spawned, Is.EqualTo(6));
            _day = 4;
            _herds.Open(Vector3.forward * 990f);
            Assert.That(_data.Corpses.Count, Is.EqualTo(6));
            _herds.Open(Vector3.zero);
            Assert.That(_data.Corpses, Is.Empty);
        }
        #endregion

        #region ClearEmptiesTheCave - 자리를 비우면 산 것이 바로 없어지고 시체도 알림도 없음
        [Test]
        public void ClearEmptiesTheCave()
        {
            LogAssert.ignoreFailingMessages = true;
            _herds.Open(Vector3.forward * 990f);
            _homes["wolf"] = new HabitatSpec(HerdKind.Wolf, 0);
            _herds.Clear("wolf");
            Assert.That(_herds.IsOut("wolf"), Is.False);
            Assert.That(Registered(), Is.Zero);
            Assert.That(_data.Corpses, Is.Empty);
        }
        #endregion

        #region RestsWhereTheSpotsAre - 정해 둔 쉴 곳이 있는 자리(거미굴)는 거기부터 하나씩 쉬고, 다 차면 둘레에 퍼짐. 갔다 와도 같음
        [Test]
        public void RestsWhereTheSpotsAre()
        {
            LogAssert.ignoreFailingMessages = true;
            SpawnPointView den = Point("wolf", Vector3.forward * 1000f);
            // 쉴 곳 둘
            Transform[] spots = { Make("Lair 1").transform, Make("Lair 2").transform };
            spots[0].position = new Vector3(20f, 0f, 1000f);
            spots[1].position = new Vector3(-20f, 0f, 1000f);
            // 인스펙터 칸
            var fields = new SerializedObject(den);
            SerializedProperty lairs = fields.FindProperty("_lairs");
            lairs.arraySize = 2;
            for (int i = 0; i < 2; i++) lairs.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
            fields.ApplyModifiedPropertiesWithoutUndo();
            _homes["wolf"] = new HabitatSpec(HerdKind.Spider, 4);
            _herds = Create(new[] { den });
            for (int visit = 0; visit < 2; visit++)
            {
                _herds.Open(Vector3.forward * 990f);
                EnemyController[] spiders = _bodies.Where(body => body != null && _field.PackOf(body).Total > 0).ToArray();
                Assert.That(spiders.Length, Is.EqualTo(4));
                Assert.That(spiders.Take(2).Select(spider => spider.Lair), Is.EqualTo(spots.Select(spot => FieldService.Sample(spot.position))));
                Assert.That(spiders.Skip(2).Select(spider => HerdCalculator.FlatDistance(spider.Lair, den.transform.position)), Is.All.LessThan(10f));
                _herds.Step(Vector3.zero, Frame);
            }
        }
        #endregion

        #region Create - 무리 캡슐을 만들고, 하나가 쓰러졌거나 다른 종에게 잡혔다는 알림이 오면 사는 수를 하나 줄이고, 우두머리면 절반(또는 다) 줄임
        /// <param name="points">사는 자리</param>
        HerdService Create(SpawnPointView[] points)
        {
            HerdSO[] kinds = AssetDatabase.FindAssets("t:HerdSO").Select(guid => AssetDatabase.LoadAssetAtPath<HerdSO>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            var herds = new HerdService(_data, points, kinds, AssetDatabase.LoadAssetAtPath<EnemyController>("Assets/Prefabs/World/Enemy.prefab"), _field, id => _homes[id], () => _day, () => _part);
            herds.Killed += id => _homes[id] = new HabitatSpec(_homes[id].Kind, _homes[id].Count - 1, _homes[id].Stage, _homes[id].HasLeader);
            herds.Slain += (id, _) => _homes[id] = new HabitatSpec(_homes[id].Kind, _homes[id].Count - 1, _homes[id].Stage, _homes[id].HasLeader);
            herds.LeaderKilled += id => _homes[id] = new HabitatSpec(_homes[id].Kind, _emptied ? 0 : _homes[id].Count / 2);
            return herds;
        }
        #endregion

        #region Point - 사는 자리 하나를 만듦
        /// <param name="id">자리 id</param>
        /// <param name="at">자리</param>
        SpawnPointView Point(string id, Vector3 at)
        {
            GameObject made = Make(id);
            made.transform.position = at;
            var point = made.AddComponent<SpawnPointView>();
            // 인스펙터 칸
            var fields = new SerializedObject(point);
            fields.FindProperty("_id").stringValue = id;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return point;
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

        #region Walk - 파티가 한 프레임에 10m씩 걸어감 (끝에서 넉넉히 머묾)
        /// <param name="from">떠나는 곳</param>
        /// <param name="to">가는 곳</param>
        void Walk(Vector3 from, Vector3 to)
        {
            for (Vector3 at = from; at != to; at = Vector3.MoveTowards(at, to, 10f)) _herds.Step(at, Frame);
            for (int i = 0; i < 20; i++) _herds.Step(to, Frame);
        }
        #endregion

        #region Kill - 그 자리에서 나온 산 것을 앞에서부터 쓰러뜨림
        /// <param name="id">자리 id</param>
        /// <param name="count">쓰러뜨릴 수</param>
        void Kill(string id, int count)
        {
            foreach (EnemyController body in _bodies.Where(body => body != null && body.SpawnKey == id && body.Unit.IsAlive && _field.PackOf(body).Total > 0).Take(count).ToArray()) body.Unit.TakeDamage(float.MaxValue, null);
        }
        #endregion

        #region Alive - 등록된 산 것의 수
        int Alive() => _bodies.Count(body => body != null && body.Unit.IsAlive && _field.PackOf(body).Total > 0);
        #endregion

        #region Registered - 등록이 남은 것의 수 (치운 것은 시험에서 바로 안 지워져서 등록으로 셈)
        int Registered() => _bodies.Count(body => body != null && _field.PackOf(body).Total > 0);
        #endregion
    }
}
