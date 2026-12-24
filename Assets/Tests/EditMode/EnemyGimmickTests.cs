using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    /// <summary>적 기믹 확인 (진짜 몬스터 프리팹·데이터로 한 프레임씩 돌림. Play가 아니라 걷지는 않음): 위에서부터 고르기, 늑대(울기 → 둘레 돌기 → 틈 보기 → 달려들기 → 물기 → 빠지기, 앞을 보면 안 덤빔, 바위가 막으면 틈이 아님), 절반이나 부모가 쓰러지면 달아나기, 멧돼지 돌진과 새끼, 기믹 없는 적은 전과 같음, 프레임마다 새로 할당하는 메모리 없음. 표범·변이 짐승·초식 동물은 주제마다 다른 파일</summary>
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>한 프레임으로 치는 시간 (초)</summary>
        const float Frame = 0.05f;

        /// <summary>적이 둘레를 다시 살피기까지 넉넉한 시간 (초. 살피는 간격 0.2초 + 두 프레임)</summary>
        const float Notice = 0.3f;

        /// <summary>사람 체력 (안 쓰러지게 넉넉히)</summary>
        const float PersonHp = 1000f;

        /// <summary>새 몬스터 프리팹 폴더</summary>
        const string Prefabs = "Assets/Prefabs/World/Monsters/";

        /// <summary>새 몬스터 데이터 폴더</summary>
        const string Data = "Assets/Data/Monsters/Island/";

        /// <summary>시험용 평지 길찾기 자료를 까는 높이 (m). 열려 있는 씬의 바닥과 안 겹치게</summary>
        const float GroundHeight = 200f;

        /// <summary>시험용 평지의 가운데</summary>
        static readonly Vector3 High = Vector3.up * GroundHeight;

        /// <summary>불러낸 적 (쓰러진 것 포함)</summary>
        readonly List<EnemyController> _enemies = new();

        /// <summary>시험이 더 만든 것 (모험가·바위·카메라·숨는 곳)</summary>
        readonly List<GameObject> _extras = new();

        /// <summary>사람 (원점에서 +z를 봄)</summary>
        FieldUnitController _person;

        /// <summary>현장 규칙</summary>
        FieldService _field;

        #region SetUp - 사람 하나와 현장 규칙을 만듦
        [SetUp]
        public void SetUp()
        {
            Random.InitState(7);
            _person = new GameObject("Person").AddComponent<FieldUnitController>();
            _person.Init(PersonHp);
            _field = new FieldService(_person);
        }
        #endregion

        #region TearDown - 만든 것을 지움
        [TearDown]
        public void TearDown()
        {
            foreach (EnemyController enemy in _enemies)
                if (enemy != null) Object.DestroyImmediate(enemy.gameObject);
            _enemies.Clear();
            foreach (GameObject extra in _extras) Object.DestroyImmediate(extra);
            _extras.Clear();
            Object.DestroyImmediate(_person.gameObject);
        }
        #endregion

        #region WolvesCircleWhileFaced - 늑대 무리: 알아채면 서서 2.5초 울고, 1~2.5초 둘레를 돌고 틈을 봄. 앞을 보고 있으면 안 달려듦
        [Test]
        public void WolvesCircleWhileFaced()
        {
            SpawnWolves(6, Vector3.forward * 10f);
            Run(Notice);
            Assert.That(Doings(), Is.All.EqualTo("둘러싸기 · 울기"));
            Assert.That(_field.InCombat, Is.True);
            Run(2.2f);
            Assert.That(Doings(), Is.All.EqualTo("둘러싸기 · 울기"));
            Run(0.5f);
            Assert.That(Doings(), Is.All.EqualTo("둘러싸기 · 둘레 돌기"));
            Run(2.5f);
            Assert.That(Doings(), Is.All.EqualTo("둘러싸기 · 틈 보기"));
            Run(5f);
            Assert.That(Doings(), Is.All.EqualTo("둘러싸기 · 틈 보기"));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region WolfBitesTheBack - 등 뒤에 있는 늑대는 달려들어 0.5초 뒤 한 번 물고(6) 빠진 다음 다시 돎
        [Test]
        public void WolfBitesTheBack()
        {
            // 등 뒤에 바짝 선 늑대
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.back * 1.5f, 1);
            RunUntil(wolf, "둘러싸기 · 달려들기", 6f);
            Run(0.4f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            RunUntil(wolf, "둘러싸기 · 물기", 0.2f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - wolf.Monster.Damage));
            RunUntil(wolf, "둘러싸기 · 빠지기", 0.3f);
            RunUntil(wolf, "둘러싸기 · 둘레 돌기", 0.6f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - wolf.Monster.Damage));
        }
        #endregion

        #region TurningAroundStopsTheBite - 달려드는 중에 그 사람이 돌아보면 안 물고 빠짐
        [Test]
        public void TurningAroundStopsTheBite()
        {
            // 등 뒤에 바짝 선 늑대
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.back * 1.5f, 1);
            RunUntil(wolf, "둘러싸기 · 달려들기", 6f);
            _person.transform.rotation = Quaternion.LookRotation(Vector3.back);
            Run(Frame);
            Assert.That(wolf.DebugDoing, Is.EqualTo("둘러싸기 · 빠지기"));
            Run(4f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region RockBehindIsNotAnOpening - 바위를 등지면 바위 너머의 늑대는 등 뒤여도 안 달려들고, 같은 거리라도 트인 곳이면 달려듦 (시험용 평지의 첫 바위로)
        [Test]
        public void RockBehindIsNotAnOpening() => OnTestGround(() =>
        {
            // 평지의 첫 바위, 바위 앞뒤 절반 깊이
            Transform rock = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/TestGround.prefab").transform.Find("Rocks").GetChild(0);
            float half = rock.localScale.z * 0.5f;
            // 바위 자리 (평지 높이), 사람과 늑대 사이 거리
            Vector3 at = new(rock.localPosition.x, GroundHeight, rock.localPosition.z);
            float gap = rock.localScale.z + 1.6f;
            _person.transform.SetPositionAndRotation(at + rock.forward * (half + 0.6f), rock.rotation);
            // 바위 너머의 늑대
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", _person.transform.position - rock.forward * gap, 1);
            RunUntil(wolf, "둘러싸기 · 틈 보기", 6f);
            Run(3f);
            Assert.That(wolf.DebugDoing, Is.EqualTo("둘러싸기 · 틈 보기"));
            _person.transform.SetPositionAndRotation(Vector3.up * GroundHeight, Quaternion.identity);
            wolf.transform.position = _person.transform.position + Vector3.back * gap;
            RunUntil(wolf, "둘러싸기 · 달려들기", Notice);
        });
        #endregion

        #region CorneredWolfComesOut - 구석을 등진 사람: 그 뒤에 낀 늑대는 옆에 서 있지 않고 둘레(8m)의 트인 쪽으로 나옴
        [Test]
        public void CorneredWolfComesOut() => OnTestGround(() =>
        {
            // 그 사람과 구석 사이에 낀 늑대들
            List<EnemyController> wolves = SpawnAtCorner(new Vector3(1.2f, 0f, 1.2f));
            Run(Notice + 2.5f);
            Assert.That(Doings(), Is.All.EqualTo("둘러싸기 · 둘레 돌기"));
            foreach (EnemyController wolf in wolves)
                Assert.That(Vector3.Distance(Goal(wolf), _person.transform.position), Is.EqualTo(8f).Within(1.5f));
        });
        #endregion

        #region WaitingWolfFacesThePerson - 둘레의 트인 쪽 끝에서 더 갈 곳이 없는 늑대는 서서 그 사람을 봄
        [Test]
        public void WaitingWolfFacesThePerson() => OnTestGround(() =>
        {
            // 벽을 따라 8m 떨어진 늑대들
            List<EnemyController> wolves = SpawnAtCorner(Vector3.back * 8f);
            Run(Notice + 2.5f);
            foreach (EnemyController wolf in wolves) wolf.transform.rotation = Quaternion.LookRotation(Vector3.back);
            Run(0.5f);
            // 갈 곳이 지금 자리인 늑대들
            List<EnemyController> waiting = wolves.Where(wolf => Vector3.Distance(Goal(wolf), wolf.transform.position) < 0.5f).ToList();
            Assert.That(waiting, Is.Not.Empty);
            foreach (EnemyController wolf in waiting)
                Assert.That(Vector3.Angle(wolf.transform.forward, _person.transform.position - wolf.transform.position), Is.LessThan(1f));
        });
        #endregion

        #region WolvesFleeWhenHalved - 여섯 중 둘이 쓰러질 때까지는 싸우고, 셋이 쓰러지면 바로 다 달아남 (싸우는 적에 안 셈)
        [Test]
        public void WolvesFleeWhenHalved()
        {
            // 앞의 둘이 부모인 무리
            List<EnemyController> pack = SpawnWolves(6, Vector3.forward * 10f);
            Run(Notice);
            Kill(pack[2]);
            Kill(pack[3]);
            Run(Notice);
            Assert.That(Doings(), Is.All.StartsWith("둘러싸기"));
            Kill(pack[4]);
            Run(Notice);
            Assert.That(Doings(), Is.All.StartsWith("달아나기"));
            Assert.That(pack[0].Target, Is.Null);
            Assert.That(_field.InCombat, Is.False);
        }
        #endregion

        #region WolvesFleeWhenParentsDown - 여섯 중 부모 하나만 쓰러지면 싸우고, 둘 다 쓰러지면 다 달아남
        [Test]
        public void WolvesFleeWhenParentsDown()
        {
            // 앞의 둘이 부모인 무리
            List<EnemyController> pack = SpawnWolves(6, Vector3.forward * 10f);
            Run(Notice);
            Kill(pack[0]);
            Run(Notice);
            Assert.That(Doings(), Is.All.StartsWith("둘러싸기"));
            Kill(pack[1]);
            Run(Notice);
            Assert.That(Doings(), Is.All.StartsWith("달아나기"));
        }
        #endregion

        #region BoarScrapesThenHitsOnce - 멧돼지: 1초 땅을 긁고 달리면서 스친 사람을 한 번만 받고(12), 막혔으면 3초 박혔다가 돌아서서 다시 땅을 긁음 (걷지 않는 시험이라 달리자마자 막힘)
        [Test]
        public void BoarScrapesThenHitsOnce()
        {
            // 사람과 거의 닿은 멧돼지
            EnemyController boar = Spawn(Prefabs + "Boar", Data + "Boar", Vector3.forward * 0.9f, 1);
            RunUntil(boar, "돌진 · 땅 긁기", Notice);
            Run(0.9f);
            Assert.That(boar.DebugDoing, Is.EqualTo("돌진 · 땅 긁기"));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            RunUntil(boar, "돌진 · 나무에 박히기", 0.3f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - boar.Monster.Damage));
            Run(2.8f);
            Assert.That(boar.DebugDoing, Is.EqualTo("돌진 · 나무에 박히기"));
            RunUntil(boar, "돌진 · 땅 긁기", 1.2f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - boar.Monster.Damage));
        }
        #endregion

        #region CalfRamsThenFlees - 새끼 멧돼지: 어른이 있으면 기본 행동으로 들이받고(4), 어른이 다 쓰러지면 달아남
        [Test]
        public void CalfRamsThenFlees()
        {
            // 멀리 선 어른과 사람에 붙은 새끼
            EnemyController boar = Spawn(Prefabs + "Boar", Data + "Boar", Vector3.forward * 12f, 1);
            EnemyController calf = Spawn(Prefabs + "BoarCalf", Data + "BoarCalf", Vector3.forward * 0.9f, 1);
            Run(0.6f);
            Assert.That(calf.DebugGimmick == null, Is.True);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - calf.Monster.Damage));
            Kill(boar);
            Run(Notice);
            Assert.That(calf.DebugDoing, Does.StartWith("달아나기"));
        }
        #endregion

        #region RunningChargeIsNotInterrupted - 달아나기 아래에 돌진이 붙은 몸: 달리는 중에는 달아날 일이 생겨도 안 넘어가고, 멈춘 다음에 넘어감
        [Test]
        public void RunningChargeIsNotInterrupted()
        {
            // 어른과, 새끼 프리팹 아래에 돌진을 더 붙인 몸
            EnemyController boar = Spawn(Prefabs + "Boar", Data + "Boar", Vector3.forward * 12f, 1);
            EnemyController both = Spawn(Prefabs + "BoarCalf", Data + "BoarCalf", Vector3.forward * 5f, 1, typeof(ChargeGimmick));
            RunUntil(both, "돌진 · 곧게 달리기", 1.5f);
            Kill(boar);
            // 살필 차례가 꼭 오게 0.2초를 한 번에
            both.DebugTick(0.2f);
            Assert.That(both.DebugDoing, Is.EqualTo("돌진 · 나무에 박히기"));
            Run(Notice);
            Assert.That(both.DebugDoing, Does.StartWith("달아나기"));
        }
        #endregion

        #region FreezeHoldsTheStep - 빙결이면 기믹의 시간이 안 흐름 (울던 늑대는 계속 우는 중)
        [Test]
        public void FreezeHoldsTheStep()
        {
            // 앞에 선 늑대
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.forward * 10f, 1);
            RunUntil(wolf, "둘러싸기 · 울기", Notice);
            wolf.Unit.ApplyStatus(FieldStatus.Freeze, _person);
            Run(6f);
            Assert.That(wolf.DebugDoing, Is.EqualTo("둘러싸기 · 울기"));
        }
        #endregion

        #region EnemyWithoutGimmickIsAsBefore - 기믹이 없는 적(던전의 고블린): 알아채면 바로 쫓아와 0.26초 준비 뒤 때리고 1.2초 쉬었다가 다시 때림
        [Test]
        public void EnemyWithoutGimmickIsAsBefore()
        {
            // 사람과 붙은 던전 고블린
            EnemyController goblin = Spawn("Assets/Prefabs/World/Enemy", "Assets/Data/Monsters/Goblin", Vector3.back * 1.2f, 1);
            RunUntil(goblin, "기본 행동 · 때릴 준비", Notice);
            Assert.That(_field.InCombat, Is.True);
            Assert.That(goblin.Target, Is.EqualTo(_person));
            Run(0.3f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - goblin.Monster.Damage));
            Run(1.7f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - goblin.Monster.Damage * 2f));
            Assert.That(goblin.DebugGimmick == null, Is.True);
        }
        #endregion

        #region NothingIsAllocatedPerFrame - 늑대 무리·멧돼지 가족·기믹 없는 적이 싸우고 달아나는 동안 새로 할당하는 메모리가 없음 (처음 한 바퀴는 준비로 뺌)
        [Test]
        public void NothingIsAllocatedPerFrame()
        {
            // 등 뒤의 늑대 무리, 멧돼지 가족, 던전 고블린
            List<EnemyController> pack = SpawnWolves(6, Vector3.back * 2f);
            Spawn(Prefabs + "Boar", Data + "Boar", Vector3.right * 0.9f, 2);
            Spawn(Prefabs + "BoarCalf", Data + "BoarCalf", Vector3.left * 0.9f, 2);
            Spawn("Assets/Prefabs/World/Enemy", "Assets/Data/Monsters/Goblin", Vector3.forward, 3);
            Run(12f);
            Assert.That(() => Run(12f), Is.Not.AllocatingGCMemory());
            Kill(pack[0]);
            Kill(pack[1]);
            Run(1f);
            Assert.That(() => Run(2f), Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region PackKnowsItsOwn - 무리 모습: 산 수·어른 수·차례·가운데, 다른 무리는 안 셈. 혼자인 무리는 줄어든 게 아님
        [Test]
        public void PackKnowsItsOwn()
        {
            // 넷인 무리와 혼자인 무리
            List<EnemyController> pack = SpawnWolves(4, Vector3.zero);
            for (int i = 0; i < pack.Count; i++) pack[i].transform.position = new Vector3(i * 2f, 0f, 0f);
            EnemyController alone = Spawn(Prefabs + "Wolf", Data + "Wolf", Vector3.forward * 5f, 2);
            Kill(pack[1]);
            // 마지막 늑대가 본 무리
            PackSpec spec = _field.PackOf(pack[3]);
            Assert.That((spec.Total, spec.Alive, spec.Leaders, spec.AliveLeaders, spec.Rank), Is.EqualTo((4, 3, 2, 1, 2)));
            Assert.That(spec.Center.x, Is.EqualTo(10f / 3f).Within(0.001f));
            Assert.That(spec.IsHalved || spec.LostLeaders, Is.False);
            Assert.That(_field.PackOf(alone).IsHalved, Is.False);
        }
        #endregion

        #region OnTestGround - 시험용 평지의 길찾기 자료를 깐 채로 돌리고 걷어 냄
        /// <param name="test">돌릴 것</param>
        static void OnTestGround(System.Action test)
        {
            // 깐 길찾기 자료
            NavMeshDataInstance ground = NavMesh.AddNavMeshData(AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Prefabs/World/NavMesh-TestGround.asset"), Vector3.up * GroundHeight, Quaternion.identity);
            try
            {
                test();
            }
            finally
            {
                ground.Remove();
            }
        }
        #endregion

        #region Look - 그 사람을 그쪽으로 돌려세움
        /// <param name="person">사람</param>
        /// <param name="direction">볼 방향</param>
        static void Look(FieldUnitController person, Vector3 direction) => person.transform.rotation = Quaternion.LookRotation(direction);
        #endregion

        #region AddPerson - 모험가 하나를 더함 (+z를 봄)
        /// <param name="at">자리</param>
        FieldUnitController AddPerson(Vector3 at)
        {
            // 더한 모험가
            FieldUnitController person = new GameObject("Mercenary").AddComponent<FieldUnitController>();
            _extras.Add(person.gameObject);
            person.transform.position = at;
            person.Init(PersonHp);
            _field.Register(person);
            return person;
        }
        #endregion

        #region AddRock - 시선을 가리는 바위 하나를 놓음 (한 변 3m)
        /// <param name="at">바위 밑 가운데</param>
        Transform AddRock(Vector3 at)
        {
            // 놓은 바위
            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _extras.Add(rock);
            rock.transform.position = at + Vector3.up * 1.5f;
            rock.transform.localScale = Vector3.one * 3f;
            Physics.SyncTransforms();
            return rock.transform;
        }
        #endregion

        #region AddEye - 플레이어 화면 카메라를 사람 눈높이에 두고 현장 규칙에 넣음 (+z를 봄)
        Camera AddEye()
        {
            // 화면 카메라
            Camera eye = new GameObject("Eye").AddComponent<Camera>();
            _extras.Add(eye.gameObject);
            eye.transform.position = _person.AimPoint;
            eye.fieldOfView = 70f;
            eye.aspect = 16f / 9f;
            _field.Eye = eye;
            return eye;
        }
        #endregion

        #region SpawnAtCorner - 사람을 시험용 평지 구석에 등지고 세우고(벽에서 2.5m), 거기서 그만큼 떨어진 자리에 혼자인 늑대 열둘을 놓음 (무리 번호가 달라서 둘레에서 맡은 각도가 저마다 다름)
        /// <param name="offset">사람에게서 떨어진 거리·방향</param>
        List<EnemyController> SpawnAtCorner(Vector3 offset)
        {
            _person.transform.SetPositionAndRotation(new Vector3(77.5f, GroundHeight, 77.5f), Quaternion.LookRotation(new Vector3(-1f, 0f, -1f)));
            return Enumerable.Range(1, 12).Select(pack => Spawn(Prefabs + "Wolf", Data + "Wolf", _person.transform.position + offset, pack)).ToList();
        }
        #endregion

        #region Goal - 그 늑대가 둘레에서 갈 곳
        /// <param name="wolf">늑대</param>
        static Vector3 Goal(EnemyController wolf) => ((EncircleGimmick)wolf.DebugGimmick).DebugGoal;
        #endregion

        #region SpawnWolves - 앞의 둘이 부모인 늑대 무리(번호 1)를 그 자리에 나란히
        /// <param name="count">수</param>
        /// <param name="center">가운데</param>
        List<EnemyController> SpawnWolves(int count, Vector3 center)
        {
            // 불러낸 무리
            var pack = new List<EnemyController>();
            for (int i = 0; i < count; i++)
                pack.Add(Spawn(Prefabs + (i < 2 ? "WolfParent" : "Wolf"), Data + "Wolf", center + Vector3.right * ((i - (count - 1) * 0.5f) * 0.3f), 1));
            return pack;
        }
        #endregion

        #region Spawn - 적 하나를 놓고 시작시킴
        /// <param name="prefab">프리팹 경로 (확장자 뺌)</param>
        /// <param name="data">데이터 경로 (확장자 뺌)</param>
        /// <param name="at">자리</param>
        /// <param name="pack">무리 번호</param>
        /// <param name="extra">맨 아래에 더 붙일 기믹 (없으면 null)</param>
        EnemyController Spawn(string prefab, string data, Vector3 at, int pack, System.Type extra = null)
        {
            // 놓은 적
            EnemyController enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyController>(prefab + ".prefab"), at, Quaternion.identity);
            if (extra != null) enemy.gameObject.AddComponent(extra);
            enemy.Init(AssetDatabase.LoadAssetAtPath<MonsterSO>(data + ".asset"), _field, string.Empty, pack);
            _enemies.Add(enemy);
            return enemy;
        }
        #endregion

        #region Kill - 적을 쓰러뜨림
        /// <param name="enemy">쓰러뜨릴 적</param>
        static void Kill(EnemyController enemy) => enemy.Unit.TakeDamage(float.MaxValue, null);
        #endregion

        #region Run - 불러낸 적과 사람 몸에 감긴 거미줄과 드라이어드 숲을 다 그 시간만큼 돌림. 잡힌 사람은 잡은 몸을 따라감 (게임에서는 사람이 스스로 따라감)
        /// <param name="seconds">시간 (초)</param>
        void Run(float seconds)
        {
            // 돌릴 프레임 수
            int frames = Mathf.RoundToInt(seconds / Frame);
            for (int i = 0; i < frames; i++)
            {
                foreach (EnemyController enemy in _enemies) enemy.DebugTick(Frame);
                if (_person.IsHeld) _person.transform.position = _person.Seat.position;
                if (_person.IsWebbed) _person.Cocoon.DebugStep(Frame);
                if (_grove != null) _grove.DebugStep(Frame);
            }
        }
        #endregion

        #region RunUntil - 그 적이 그 일을 할 때까지 돌림 (시간 안에 안 하면 실패)
        /// <param name="enemy">볼 적</param>
        /// <param name="doing">기다릴 일 (기믹 · 단계)</param>
        /// <param name="limit">최대 시간 (초)</param>
        void RunUntil(EnemyController enemy, string doing, float limit)
        {
            for (float time = 0f; time < limit + Frame * 0.5f; time += Frame)
            {
                Run(Frame);
                if (enemy.DebugDoing == doing) return;
            }
            Assert.Fail($"{limit}초 안에 '{doing}'을 안 함 (지금: {enemy.DebugDoing})");
        }
        #endregion

        #region Doings - 살아 있는 적마다 지금 하는 일
        List<string> Doings() => _enemies.Where(enemy => enemy.Unit.IsAlive).Select(enemy => enemy.DebugDoing).ToList();
        #endregion
    }
}
