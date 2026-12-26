using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Mage.Tests
{
    /// <summary>턱 확인 (평지와 높은 단을 놓고 그 자리에서 길찾기 땅을 만들어서 봄): 마법사가 걸어서는 한참 도는 턱을 내려갔을 때만 알아챔, 용병이 5m가 안 되는 턱 끝에서 뛰어내려 설 자리를 찾음 (사람이 서 있거나 나무가 막은 데는 피함)</summary>
    public sealed class LedgeTests
    {
        /// <summary>시험용 땅을 놓는 높이 (m). 열려 있는 씬의 바닥과 안 겹치게</summary>
        const float GroundHeight = 200f;

        /// <summary>길찾기 땅의 끝은 진짜 끝에서 이만큼 안쪽 (m, 몸 반지름)</summary>
        const float Edge = 0.5f;

        /// <summary>자리를 견줄 때 허용 오차 (m, 길찾기 땅을 나누는 칸 크기쯤)</summary>
        const float Tolerance = 0.3f;

        /// <summary>시험이 놓은 땅을 담는 곳</summary>
        GameObject _root;

        /// <summary>마법사 (첫 몸)</summary>
        FieldUnitController _leader;

        /// <summary>뛰어내릴 용병의 몸</summary>
        FieldUnitController _follower;

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>깐 길찾기 땅</summary>
        NavMeshDataInstance _ground;

        #region SetUp - 60m 평지와 마법사·용병 몸을 놓음
        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Ledge Ground");
            AddBox(Vector3.down * 0.5f, new Vector3(60f, 1f, 60f), 0f);
            _leader = Body("Leader");
            _follower = Body("Follower");
            _field = new FieldService(_leader);
            _field.Register(_follower);
        }
        #endregion

        #region TearDown - 놓은 것과 깐 길찾기 땅을 지움
        [TearDown]
        public void TearDown()
        {
            _ground.Remove();
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_leader.gameObject);
            Object.DestroyImmediate(_follower.gameObject);
        }
        #endregion

        #region LeaderGoesDown - 돌아갈 길이 없는 단에서 뛰어내려 땅에 닿으면 턱을 알아챔 (떠 있는 동안은 아님). 따라 뛰어도 되는 높이인지는 안 가림
        /// <param name="height">단 높이 (m)</param>
        [TestCase(1.5f)]
        [TestCase(4.8f)]
        [TestCase(6f)]
        public void LeaderGoesDown(float height)
        {
            AddPlateau(height);
            Bake();
            var detector = new LedgeDetector();
            Assert.That(detector.Watch(At(-3f, height, 0f), out _), Is.False);
            Assert.That(detector.Watch(At(-0.6f, height, 0f), out _), Is.False);
            Assert.That(detector.Watch(At(1f, height + 0.4f, 0f), out _), Is.False);
            Assert.That(detector.Watch(At(2f, 0f, 0f), out LedgeSpec ledge), Is.True);
            Assert.That(Vector3.Distance(ledge.Top, At(-0.6f, height, 0f)), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(ledge.Foot, At(2f, 0f, 0f)), Is.LessThan(Tolerance));
            Assert.That(Vector3.Angle(ledge.Way, Vector3.right), Is.LessThan(1f));
        }
        #endregion

        #region StandingAgainstTheWallCounts - 단 바로 밑에 바짝 붙어 서도 내려간 것 (길찾기 땅의 끝은 벽에서 0.5m 떨어져 있음)
        [Test]
        public void StandingAgainstTheWallCounts()
        {
            AddPlateau(3f);
            Bake();
            var detector = new LedgeDetector();
            detector.Watch(At(-0.6f, 3f, 0f), out _);
            Assert.That(detector.Watch(At(0f, 0f, 0f), out _), Is.True);
        }
        #endregion

        #region NearbySlopeIsNoLedge - 바로 옆에 걸어 내려갈 비탈이 있으면 뛰어내려도 턱으로 안 침 (용병은 걸어옴)
        [Test]
        public void NearbySlopeIsNoLedge()
        {
            AddPlateau(1.5f);
            // 옆에 붙은 비탈 (30도, 3m)
            AddSlope(1.5f, 30f, 3f);
            Bake();
            var detector = new LedgeDetector();
            detector.Watch(At(-0.6f, 1.5f, 0f), out _);
            Assert.That(detector.Watch(At(2f, 0f, 0f), out _), Is.False);
        }
        #endregion

        #region CarriedIsNoLedge - 멀리 옮겨졌으면 (던전 드나들기) 낮은 데 서도 턱이 아님
        [Test]
        public void CarriedIsNoLedge()
        {
            AddPlateau(3f);
            Bake();
            var detector = new LedgeDetector();
            detector.Watch(At(-0.6f, 3f, 0f), out _);
            Assert.That(detector.Watch(At(20f, 0f, 0f), out _), Is.False);
        }
        #endregion

        #region WayLengthIsTheWalk - 걸어가는 거리: 평지에서는 곧은 거리, 비탈로 돌아가면 그 길이, 이어진 길이 없으면 무한대
        [Test]
        public void WayLengthIsTheWalk()
        {
            AddPlateau(1.5f);
            Bake();
            Assert.That(FieldService.WayLength(At(5f, 0f, 0f), At(15f, 0f, 0f)), Is.EqualTo(10f).Within(Tolerance));
            Assert.That(FieldService.WayLength(At(-0.6f, 1.5f, 0f), At(2f, 0f, 0f)), Is.EqualTo(float.PositiveInfinity));
            _ground.Remove();
            AddSlope(1.5f, 30f, 3f);
            Bake();
            Assert.That(FieldService.WayLength(At(-0.6f, 1.5f, 0f), At(2f, 0f, 0f)), Is.InRange(4f, 10f));
        }
        #endregion

        #region LandsBelowTheEdge - 턱 뒤쪽에서 걷기 시작해도 끝까지 나가서, 그 앞의 낮은 땅에 내려섬
        [Test]
        public void LandsBelowTheEdge()
        {
            AddPlateau(3f);
            Bake();
            Assert.That(_field.FindLanding(At(-2f, 3f, 1f), Ledge(3f), _follower, out Vector3 brink, out Vector3 landing), Is.True);
            Assert.That(Vector3.Distance(brink, At(-Edge, 3f, 1f)), Is.LessThan(Tolerance));
            Assert.That(landing.y, Is.EqualTo(GroundHeight).Within(Tolerance));
            Assert.That(landing.x, Is.InRange(Edge - Tolerance, 2f));
            Assert.That(landing.z, Is.EqualTo(1f).Within(Tolerance));
        }
        #endregion

        #region NoLanding - 5m가 넘는 벼랑이거나, 턱 끝까지 4m가 넘으면 안 뛰어내림
        /// <param name="height">단 높이 (m)</param>
        /// <param name="back">끝에서 떨어진 거리 (m)</param>
        [TestCase(6f, 1f)]
        [TestCase(3f, 7f)]
        public void NoLanding(float height, float back)
        {
            AddPlateau(height);
            Bake();
            Assert.That(_field.FindLanding(At(-back, height, 0f), Ledge(height), _follower, out _, out _), Is.False);
        }
        #endregion

        #region SomeoneBelowIsAvoided - 내려설 자리에 마법사가 서 있으면 안 겹치게 더 나가서 섬
        [Test]
        public void SomeoneBelowIsAvoided()
        {
            AddPlateau(3f);
            Bake();
            _field.FindLanding(At(-1f, 3f, 0f), Ledge(3f), _follower, out _, out Vector3 first);
            _leader.transform.position = first;
            Assert.That(_field.FindLanding(At(-1f, 3f, 0f), Ledge(3f), _follower, out _, out Vector3 second), Is.True);
            Assert.That(Vector3.Distance(first, second), Is.GreaterThanOrEqualTo(_leader.Radius + _follower.Radius));
        }
        #endregion

        #region TrunkInTheWayStopsTheJump - 뛰어내리는 앞을 나무가 막고 있으면 그 줄에서는 안 뜀
        [Test]
        public void TrunkInTheWayStopsTheJump()
        {
            AddPlateau(3f);
            // 턱 바로 앞에 선 나무 줄기
            AddBox(new Vector3(0.6f, 5f, 0f), new Vector3(0.6f, 10f, 0.6f), 0f);
            Bake();
            Assert.That(_field.FindLanding(At(-1f, 3f, 0f), Ledge(3f), _follower, out _, out _), Is.False);
            Assert.That(_field.FindLanding(At(-1f, 3f, 2f), Ledge(3f), _follower, out _, out _), Is.True);
        }
        #endregion

        #region Ledge - 단 끝에서 +x로 내려간 턱
        /// <param name="height">단 높이 (m)</param>
        static LedgeSpec Ledge(float height) => new(At(-Edge, height, 0f), At(2f, 0f, 0f), Vector3.right);
        #endregion

        #region At - 시험용 땅의 자리 (평지 윗면이 0m)
        /// <param name="x">x</param>
        /// <param name="y">평지에서 높이</param>
        /// <param name="z">z</param>
        static Vector3 At(float x, float y, float z) => new(x, GroundHeight + y, z);
        #endregion

        #region AddPlateau - 10m 단을 놓음 (+x 쪽 끝이 x = 0)
        /// <param name="height">높이 (m)</param>
        void AddPlateau(float height) => AddBox(new Vector3(-5f, height * 0.5f, 0f), new Vector3(10f, height, 10f), 0f);
        #endregion

        #region AddSlope - 단 끝에서 +x로 내려가는 비탈을 놓음 (z = 1.5에서 시작)
        /// <param name="height">단 높이 (m)</param>
        /// <param name="angle">기울기 (도)</param>
        /// <param name="width">너비 (m)</param>
        void AddSlope(float height, float angle, float width)
        {
            // 비탈 길이, 비탈 윗면의 가운데, 두께
            float length = height / Mathf.Sin(angle * Mathf.Deg2Rad);
            var middle = new Vector3(height / Mathf.Tan(angle * Mathf.Deg2Rad) * 0.5f, height * 0.5f, 1.5f + width * 0.5f);
            const float thick = 0.2f;
            AddBox(middle - Quaternion.Euler(0f, 0f, -angle) * Vector3.up * (thick * 0.5f), new Vector3(length, thick, width), -angle);
        }
        #endregion

        #region AddBox - 상자 하나를 놓음
        /// <param name="center">가운데 (평지 윗면이 0m)</param>
        /// <param name="size">크기 (m)</param>
        /// <param name="tilt">z축으로 기울인 각도 (도)</param>
        void AddBox(Vector3 center, Vector3 size, float tilt)
        {
            // 놓은 상자
            Transform box = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            box.SetParent(_root.transform);
            box.SetPositionAndRotation(center + Vector3.up * GroundHeight, Quaternion.Euler(0f, 0f, tilt));
            box.localScale = size;
        }
        #endregion

        #region Bake - 놓은 상자로 길찾기 땅을 만들어 깜
        void Bake()
        {
            Physics.SyncTransforms();
            // 놓은 상자
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(_root.transform, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            // 만들 범위
            var bounds = new Bounds(Vector3.up * GroundHeight, new Vector3(70f, 40f, 70f));
            _ground = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources, bounds, Vector3.zero, Quaternion.identity));
        }
        #endregion

        #region Body - 산 몸 하나를 멀리 놓음 (파티 편)
        /// <param name="name">이름</param>
        static FieldUnitController Body(string name)
        {
            // 놓은 몸
            FieldUnitController body = new GameObject(name).AddComponent<FieldUnitController>();
            body.transform.position = At(-25f, 0f, 25f);
            body.Init(100f);
            return body;
        }
        #endregion
    }
}
