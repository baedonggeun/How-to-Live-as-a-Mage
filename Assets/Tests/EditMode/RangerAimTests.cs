using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Mage.Tests
{
    /// <summary>레인저가 쏠 적 고르기 확인 (진짜 모험가·고블린·화살 프리팹으로 봄): 화살이 닿는 적 중 가장 가까운 적을 고르고, 다 가려졌으면 싸울 적이 없는 것으로 침. 고른 적에게 쏜 화살은 맞고 안 고른 적에게 쏜 화살은 막힘. 붙어서 싸우는 모험가는 가려진 적도 고름</summary>
    public sealed class RangerAimTests
    {
        /// <summary>시험용 땅을 놓는 높이 (m). 열려 있는 씬의 바닥과 안 겹치게</summary>
        const float GroundHeight = 200f;

        /// <summary>적 체력 (안 쓰러지게 넉넉히)</summary>
        const float FoeHp = 1000f;

        /// <summary>화살이 한 걸음 나아가는 시간 (초)</summary>
        const float FlyStep = 0.02f;

        /// <summary>화살이 사라지고도 남는 시간 (초)</summary>
        const float FlySeconds = 2f;

        /// <summary>싸울 적을 고르는 것 (Play에서는 Update가 부름)</summary>
        static readonly Func<MercenaryController, FieldUnitController> Pick = (Func<MercenaryController, FieldUnitController>)Hidden<MercenaryController>("PickFoe").CreateDelegate(typeof(Func<MercenaryController, FieldUnitController>));

        /// <summary>화살을 쏘는 것</summary>
        static readonly MethodInfo Shoot = Hidden<MercenaryController>("Shoot");

        /// <summary>싸우는 적</summary>
        static readonly FieldInfo Foe = typeof(MercenaryController).GetField("_foe", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>화살을 한 걸음 나아가게 하는 것 (Play에서는 Update가 부름)</summary>
        static readonly MethodInfo StepShot = Hidden<SpellProjectileController>("Step");

        /// <summary>화살이 터졌거나 사라졌는지</summary>
        static readonly FieldInfo ShotDone = typeof(SpellProjectileController).GetField("_done", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>시험이 놓은 것을 담는 곳</summary>
        GameObject _root;

        /// <summary>마법사 (첫 몸)</summary>
        FieldUnitController _leader;

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>레인저 (원점에서 +z를 봄)</summary>
        MercenaryController _ranger;

        #region SetUp - 60m 평지에 마법사와 레인저를 놓음
        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Ranger Ground");
            AddBox(Vector3.down * 0.5f, new Vector3(60f, 1f, 60f));
            _leader = new GameObject("Leader").AddComponent<FieldUnitController>();
            _leader.transform.SetParent(_root.transform);
            _leader.transform.position = At(0f, 0f, -3f);
            _leader.Init(100f);
            _field = new FieldService(_leader);
            _ranger = AddMercenary("Ranger", At(0f, 0f, 0f));
        }
        #endregion

        #region TearDown - 놓은 것과 쏜 화살을 지움
        [TearDown]
        public void TearDown()
        {
            foreach (SpellProjectileController shot in Object.FindObjectsByType<SpellProjectileController>(FindObjectsSortMode.None)) Object.DestroyImmediate(shot.gameObject);
            Object.DestroyImmediate(_root);
        }
        #endregion

        #region NearestInTheOpen - 트인 곳이면 전처럼 가장 가까운 적. 13m 밖은 안 봄
        [Test]
        public void NearestInTheOpen()
        {
            AddFoe(At(0f, 0f, 14f));
            Assert.That(Pick(_ranger), Is.Null);
            AddFoe(At(4f, 0f, 9f));
            FieldUnitController near = AddFoe(At(0f, 0f, 6f));
            Assert.That(Pick(_ranger), Is.EqualTo(near));
        }
        #endregion

        #region HiddenOneIsSkipped - 가장 가까운 적이 나무에 가렸으면 보이는 다른 적을 고름. 붙어서 싸우는 모험가는 가려져도 가장 가까운 적
        [Test]
        public void HiddenOneIsSkipped()
        {
            FieldUnitController hidden = AddFoe(At(0f, 0f, 6f));
            FieldUnitController seen = AddFoe(At(5f, 0f, 8f));
            AddTrunk(At(0f, 0f, 3f), 0.3f);
            Assert.That(Pick(_ranger), Is.EqualTo(seen));
            Assert.That(Pick(AddMercenary("SpearGuard", At(0f, 0f, 0f))), Is.EqualTo(hidden));
        }
        #endregion

        #region AllHiddenIsNoFoe - 다 벽에 가렸으면 싸울 적이 없는 것. 벽이 없어지면 바로 고름
        [Test]
        public void AllHiddenIsNoFoe()
        {
            FieldUnitController foe = AddFoe(At(0f, 0f, 6f));
            AddFoe(At(3f, 0f, 8f));
            GameObject wall = AddBox(new Vector3(0f, 1.5f, 3f), new Vector3(20f, 3f, 0.3f));
            Assert.That(Pick(_ranger), Is.Null);
            Object.DestroyImmediate(wall);
            Assert.That(Pick(_ranger), Is.EqualTo(foe));
        }
        #endregion

        #region LedgeHidesTheFoot - 턱에서 물러서 있으면 턱 바로 밑의 적은 안 보이고, 턱 끝에 서거나 적이 턱에서 멀어지면 보임
        [Test]
        public void LedgeHidesTheFoot()
        {
            AddBox(new Vector3(-10f, 2f, 0f), new Vector3(20f, 4f, 20f));
            FieldUnitController foe = AddFoe(At(0.8f, 0f, 0f));
            _ranger.transform.position = At(-2f, 4f, 0f);
            Assert.That(Pick(_ranger), Is.Null);
            _ranger.transform.position = At(-0.3f, 4f, 0f);
            Assert.That(Pick(_ranger), Is.EqualTo(foe));
            _ranger.transform.position = At(-2f, 4f, 0f);
            foe.transform.position = At(9f, 0f, 0f);
            Assert.That(Pick(_ranger), Is.EqualTo(foe));
        }
        #endregion

        #region PickedMeansHit - 나무를 이리저리 놓고 진짜로 쏴 봄: 고른 적은 맞고, 안 고른 적은 나무에 막힘
        [Test]
        public void PickedMeansHit()
        {
            Random.InitState(11);
            FieldUnitController foe = AddFoe(At(0f, 0f, 9f));
            // 고른 수와 안 고른 수
            int picked = 0, skipped = 0;
            for (int i = 0; i < 80; i++)
            {
                // 이번 나무
                Vector3 at = At(Random.Range(-0.9f, 0.9f), 0f, Random.Range(1f, 7.5f));
                GameObject trunk = AddTrunk(at, 0.3f);
                bool pick = Pick(_ranger) == foe;
                if (pick) picked++;
                else skipped++;
                Assert.That(Hits(foe), Is.EqualTo(pick), $"나무 {at}");
                Object.DestroyImmediate(trunk);
            }
            Assert.That(picked, Is.GreaterThan(15));
            Assert.That(skipped, Is.GreaterThan(15));
        }
        #endregion

        #region PickingAllocatesNothing - 가린 적과 보이는 적이 섞여 있어도 고를 때마다 새로 할당하는 메모리가 없음
        [Test]
        public void PickingAllocatesNothing()
        {
            AddFoe(At(0f, 0f, 6f));
            AddFoe(At(5f, 0f, 8f));
            AddTrunk(At(0f, 0f, 3f), 0.3f);
            Pick(_ranger);
            Assert.That(() => { Pick(_ranger); }, Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region Hidden - 밖에서 못 부르는 메서드를 찾음
        /// <param name="name">이름</param>
        static MethodInfo Hidden<T>(string name) => typeof(T).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
        #endregion

        #region Hits - 그 적을 보고 화살 하나를 쏴서 끝까지 날림. 맞았으면 true
        /// <param name="foe">쏠 적</param>
        bool Hits(FieldUnitController foe)
        {
            // 쏘기 전 체력
            float before = foe.Hp;
            Foe.SetValue(_ranger, foe);
            _ranger.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(foe.transform.position - _ranger.transform.position, Vector3.up));
            Shoot.Invoke(_ranger, new object[] { 1f });
            // 쏜 화살
            SpellProjectileController shot = Object.FindAnyObjectByType<SpellProjectileController>();
            for (float time = 0f; time < FlySeconds && !(bool)ShotDone.GetValue(shot); time += FlyStep) StepShot.Invoke(shot, new object[] { FlyStep });
            Object.DestroyImmediate(shot.gameObject);
            return foe.Hp < before;
        }
        #endregion

        #region At - 시험용 땅의 자리
        /// <param name="x">x (m)</param>
        /// <param name="y">땅에서 높이 (m)</param>
        /// <param name="z">z (m)</param>
        static Vector3 At(float x, float y, float z) => new(x, GroundHeight + y, z);
        #endregion

        #region AddMercenary - 그 직업의 모험가를 놓음 (+z를 봄)
        /// <param name="job">직업 데이터 이름</param>
        /// <param name="at">자리</param>
        MercenaryController AddMercenary(string job, Vector3 at)
        {
            // 이름은 안 쓰니 빈 것 (시험 쪽에서는 다국어 형식을 바로 못 만듦)
            ConstructorInfo make = typeof(MercenaryEntry).GetConstructors()[0];
            object name = Activator.CreateInstance(make.GetParameters()[0].ParameterType);
            // 놓은 모험가
            MercenaryController mercenary = Object.Instantiate(AssetDatabase.LoadAssetAtPath<MercenaryController>("Assets/Prefabs/World/Mercenary.prefab"), at, Quaternion.identity, _root.transform);
            mercenary.Init((MercenaryEntry)make.Invoke(new[] { name, AssetDatabase.LoadAssetAtPath<JobSO>($"Assets/Data/Jobs/{job}.asset"), 1 }), _field, _leader.transform, 0);
            Physics.SyncTransforms();
            return mercenary;
        }
        #endregion

        #region AddFoe - 고블린 몸을 놓음 (움직이지 않음)
        /// <param name="at">자리</param>
        FieldUnitController AddFoe(Vector3 at)
        {
            // 놓은 몸
            FieldUnitController foe = Object.Instantiate(AssetDatabase.LoadAssetAtPath<FieldUnitController>("Assets/Prefabs/World/Monsters/Goblin.prefab"), at, Quaternion.identity, _root.transform);
            foe.Init(FoeHp);
            _field.Register(foe);
            Physics.SyncTransforms();
            return foe;
        }
        #endregion

        #region AddTrunk - 키 큰 나무 줄기를 놓음
        /// <param name="at">자리</param>
        /// <param name="radius">반지름 (m)</param>
        GameObject AddTrunk(Vector3 at, float radius)
        {
            // 놓은 줄기
            var trunk = new GameObject("Trunk", typeof(CapsuleCollider));
            trunk.transform.SetParent(_root.transform);
            trunk.transform.position = at;
            CapsuleCollider shape = trunk.GetComponent<CapsuleCollider>();
            shape.radius = radius;
            shape.height = 12f;
            Physics.SyncTransforms();
            return trunk;
        }
        #endregion

        #region AddBox - 상자 하나를 놓음
        /// <param name="center">가운데 (평지 윗면이 0m)</param>
        /// <param name="size">크기 (m)</param>
        GameObject AddBox(Vector3 center, Vector3 size)
        {
            // 놓은 상자
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(_root.transform);
            box.transform.position = center + Vector3.up * GroundHeight;
            box.transform.localScale = size;
            Physics.SyncTransforms();
            return box;
        }
        #endregion
    }
}
