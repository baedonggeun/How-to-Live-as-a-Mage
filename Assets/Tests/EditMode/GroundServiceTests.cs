using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>밟은 땅 확인: 진흙이면 느려지고 뜨거운 땅이면 화상, 단단한 땅이면 아무 일 없음. 산에서만 오르막이 느려짐. 깊은 물 바닥에 닿으면 서 있던 땅을 알리고, 물 위로 지나가기만 하면 안 알림. 던전 안에서는 바깥 바닥을 안 봄</summary>
    public sealed class GroundServiceTests
    {
        /// <summary>비교 허용 오차</summary>
        const float Tolerance = 0.001f;

        /// <summary>마법사 몸</summary>
        FieldUnitController _player;

        /// <summary>물 바닥으로 쓰는 판 (없으면 null)</summary>
        GameObject _bed;

        #region SetUp - 마법사 몸을 만듦
        [SetUp]
        public void SetUp()
        {
            _player = new GameObject("Player").AddComponent<FieldUnitController>();
            _player.Init(100f);
        }
        #endregion

        #region TearDown - 만든 것을 지움
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_player.gameObject);
            if (_bed != null) Object.DestroyImmediate(_bed);
        }
        #endregion

        #region GroundPutsItsStatus - 바닥마다 걸리는 상태 이상
        /// <param name="kind">바닥</param>
        /// <param name="status">걸려야 하는 상태 이상 (None이면 아무것도)</param>
        [TestCase(GroundKind.Solid, FieldStatus.None)]
        [TestCase(GroundKind.ShallowWater, FieldStatus.None)]
        [TestCase(GroundKind.Mud, FieldStatus.Mud)]
        [TestCase(GroundKind.Hot, FieldStatus.Burn)]
        [TestCase(GroundKind.Lava, FieldStatus.Burn)]
        public void GroundPutsItsStatus(GroundKind kind, FieldStatus status)
        {
            Ground(kind, false).Check();
            foreach (FieldStatus each in System.Enum.GetValues(typeof(FieldStatus)))
                if (each != FieldStatus.None) Assert.That(_player.HasStatus(each), Is.EqualTo(each == status), each.ToString());
        }
        #endregion

        #region DungeonIgnoresTheGroundAbove - 진흙 밑의 던전 안에서는 안 느려짐
        [Test]
        public void DungeonIgnoresTheGroundAbove()
        {
            _player.transform.position = Vector3.down * 60f;
            Ground(GroundKind.Mud, false).Check();
            Assert.That(_player.HasStatus(FieldStatus.Mud), Is.False);
        }
        #endregion

        #region ClimbingSlowsOnlyOnTheMountain - 35도를 오르면 산에서는 반으로 느려지고, 다른 땅에서는 그대로. 내려가면 산에서도 그대로
        /// <param name="mountain">산인지</param>
        /// <param name="degrees">오르는 각도 (도, 내려가면 -)</param>
        /// <param name="scale">이동 빠르기 배율</param>
        [TestCase(true, 35f, 0.5f)]
        [TestCase(true, 0f, 1f)]
        [TestCase(true, -35f, 1f)]
        [TestCase(false, 35f, 1f)]
        public void ClimbingSlowsOnlyOnTheMountain(bool mountain, float degrees, float scale)
        {
            // 밟은 땅 캡슐, 한 번 보는 사이 움직이는 만큼
            GroundService ground = Ground(GroundKind.Solid, mountain);
            var step = new Vector3(0f, Mathf.Tan(degrees * Mathf.Deg2Rad), 1f);
            for (int i = 0; i < 4; i++)
            {
                _player.transform.position += step;
                ground.Check();
            }
            Assert.That(_player.MoveScale, Is.EqualTo(scale).Within(Tolerance));
        }
        #endregion

        #region DeepWaterSendsBack - 물 바닥에 닿으면 처음 서 있던 땅을 알리고, 물 위 3m로 지나가면 안 알림
        /// <param name="height">물 바닥에서 발까지 (m)</param>
        /// <param name="sinks">빠진 것으로 치는지</param>
        [TestCase(0.05f, true)]
        [TestCase(3f, false)]
        public void DeepWaterSendsBack(float height, bool sinks)
        {
            _player.transform.position = new Vector3(5000f, 0f, 5000f);
            GroundService ground = Ground(GroundKind.DeepWater, false);
            // 물 바닥 (다른 씬 물건과 안 겹치게 멀리)
            _bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _bed.transform.position = new Vector3(5010f, -0.5f, 5000f);
            _bed.transform.localScale = new Vector3(4f, 1f, 4f);
            Physics.SyncTransforms();
            // 알린 땅 (안 알렸으면 null)
            Vector3? back = null;
            ground.Sank += stood => back = stood;
            _player.transform.position = new Vector3(5010f, height, 5000f);
            ground.Check();
            Assert.That(back, Is.EqualTo(sinks ? new Vector3(5000f, 0f, 5000f) : (Vector3?)null));
        }
        #endregion

        #region Ground - 어디나 그 바닥인 밟은 땅 캡슐을 만듦
        /// <param name="kind">바닥</param>
        /// <param name="mountain">산인지</param>
        GroundService Ground(GroundKind kind, bool mountain) => new(_player, _ => kind, _ => mountain);
        #endregion
    }
}
