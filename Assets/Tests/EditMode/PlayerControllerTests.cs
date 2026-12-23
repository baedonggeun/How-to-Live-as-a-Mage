using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>물가에서 걷기: 동쪽이 물이면 물 쪽으로는 안 가고 물가를 따라감, 모퉁이에 몰리면 멈춤, 물이 없으면 그대로</summary>
    public sealed class PlayerControllerTests
    {
        #region ShoreKeepsTheStepOnLand - 동쪽(x 0부터)과, 켜면 북쪽(z 0부터)도 물일 때 남는 걸음
        /// <param name="x">걸음 동쪽 (m)</param>
        /// <param name="z">걸음 북쪽 (m)</param>
        /// <param name="corner">북쪽도 물인지</param>
        /// <param name="leftX">남는 걸음 동쪽 (m)</param>
        /// <param name="leftZ">남는 걸음 북쪽 (m)</param>
        [TestCase(0.1f, 0f, false, 0f, 0f)]
        [TestCase(0.1f, 0.05f, false, 0f, 0.05f)]
        [TestCase(0.05f, 0.1f, false, 0f, 0.1f)]
        [TestCase(-0.1f, 0.05f, false, -0.1f, 0.05f)]
        [TestCase(0.1f, 0.1f, true, 0f, 0f)]
        [TestCase(0.1f, -0.1f, true, 0f, -0.1f)]
        public void ShoreKeepsTheStepOnLand(float x, float z, bool corner, float leftX, float leftZ)
        {
            // 물가 바로 안쪽에 서서 걸은 걸음
            Vector3 left = PlayerController.KeepOut(new Vector3(-0.01f, 0f, -0.01f), new Vector3(x, 0f, z), at => at.x >= 0f || (corner && at.z >= 0f));
            Assert.That(left, Is.EqualTo(new Vector3(leftX, 0f, leftZ)));
        }
        #endregion

        #region NothingToAskMeansOpenGround - 묻는 법이 없으면 걸음 그대로
        [Test]
        public void NothingToAskMeansOpenGround()
        {
            Assert.That(PlayerController.KeepOut(Vector3.zero, Vector3.forward, null), Is.EqualTo(Vector3.forward));
        }
        #endregion
    }
}
