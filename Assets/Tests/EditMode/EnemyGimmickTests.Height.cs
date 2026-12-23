using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    // 높이: 평면으로 바짝 붙어도 벼랑 위아래로는 못 때리고, 사람 키 안의 턱에서는 때림
    public sealed partial class EnemyGimmickTests
    {
        #region CliffStopsTheSwing - 고블린이 평면으로 1.2m 앞에 있을 때, 사람이 그만큼 높은 데 서 있으면 맞는지
        /// <param name="height">사람이 선 높이 (m, 고블린 기준)</param>
        /// <param name="hits">맞는지</param>
        [TestCase(0f, true)]
        [TestCase(1.9f, true)]
        [TestCase(6f, false)]
        public void CliffStopsTheSwing(float height, bool hits)
        {
            _person.transform.position = Vector3.up * height;
            SpawnGoblin("Goblin", Vector3.forward * 1.2f);
            Run(5f);
            Assert.That(_person.Hp < PersonHp, Is.EqualTo(hits));
        }
        #endregion
    }
}
