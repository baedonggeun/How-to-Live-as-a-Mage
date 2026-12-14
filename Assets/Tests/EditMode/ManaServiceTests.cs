using NUnit.Framework;

namespace Mage.Tests
{
    /// <summary>마나 확인: 새 판은 가득, 쓰면 0까지만, 채우면 최대까지만, 마나가 안 드는 주문은 0에서도 됨, 자고 일어나면 가득</summary>
    public sealed class ManaServiceTests
    {
        #region NewRunIsFull - 새 판 마나는 가득 (100)
        [Test]
        public void NewRunIsFull()
        {
            // 새 판 마나
            var mana = new ManaService(new ManaEntry());
            Assert.That(mana.Value, Is.EqualTo(100f));
            Assert.That(mana.Max, Is.EqualTo(100f));
            Assert.That(mana.IsFull, Is.True);
        }
        #endregion

        #region SpendAndGainClamp - 쓰면 0 밑으로 안 내려가고, 채우면 최대 위로 안 올라감
        [Test]
        public void SpendAndGainClamp()
        {
            // 마나
            var mana = new ManaService(new ManaEntry());
            mana.Spend(30f);
            Assert.That(mana.Value, Is.EqualTo(70f));
            mana.Spend(500f);
            Assert.That(mana.Value, Is.EqualTo(0f));
            mana.Gain(25f);
            Assert.That(mana.Value, Is.EqualTo(25f));
            mana.Gain(500f);
            Assert.That(mana.Value, Is.EqualTo(100f));
        }
        #endregion

        #region FreeSpellWorksAtZero - 마나 0: 마나가 드는 주문은 못 쓰고, 안 드는 주문(마나 회복)은 됨
        [Test]
        public void FreeSpellWorksAtZero()
        {
            // 마나 0
            var mana = new ManaService(new ManaEntry { Value = 0f });
            Assert.That(mana.CanAfford(5f), Is.False);
            Assert.That(mana.CanAfford(0f), Is.True);
        }
        #endregion

        #region RefillFills - 자고 일어나면 가득
        [Test]
        public void RefillFills()
        {
            // 마나 12
            var mana = new ManaService(new ManaEntry { Value = 12f });
            Assert.That(mana.CanAfford(14f), Is.False);
            mana.Refill();
            Assert.That(mana.Value, Is.EqualTo(100f));
        }
        #endregion
    }
}
