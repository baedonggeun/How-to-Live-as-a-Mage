using System.Runtime.Serialization;
using NUnit.Framework;

namespace Mage.Tests
{
    /// <summary>남은 체력 확인: 새 판은 가득, 적어 둔 만큼 남고, 적어 두지 않은 모험가는 가득, 자고 일어나면 모두 가득</summary>
    public sealed class HealthServiceTests
    {
        #region NewRunIsFull - 새 판은 마법사도 모험가도 가득
        [Test]
        public void NewRunIsFull()
        {
            // 새 판의 남은 체력
            var health = new HealthService(new HealthEntry());
            Assert.That(health.Player, Is.EqualTo(1f));
            Assert.That(health.Of(MakeMember()), Is.EqualTo(1f));
        }
        #endregion

        #region KeptHealthSurvivesTheScene - 적어 둔 체력은 같은 판 데이터로 새로 만든 캡슐(다음 씬)에서도 그대로
        [Test]
        public void KeptHealthSurvivesTheScene()
        {
            // 판 데이터
            var data = new HealthEntry();
            // 다친 모험가와 안 다친 모험가
            MercenaryEntry hurt = MakeMember(), fine = MakeMember();
            // 밖에서 나갈 때
            var leaving = new HealthService(data);
            leaving.KeepPlayer(0.4f);
            leaving.KeepMember(hurt, 0.25f);
            // 다음에 들어올 때
            var entering = new HealthService(data);
            Assert.That(entering.Player, Is.EqualTo(0.4f));
            Assert.That(entering.Of(hurt), Is.EqualTo(0.25f));
            Assert.That(entering.Of(fine), Is.EqualTo(1f));
        }
        #endregion

        #region RefillFillsEveryone - 자고 일어나면 마법사도 모험가도 가득
        [Test]
        public void RefillFillsEveryone()
        {
            // 다친 채
            var health = new HealthService(new HealthEntry());
            // 다친 모험가
            MercenaryEntry hurt = MakeMember();
            health.KeepPlayer(0.1f);
            health.KeepMember(hurt, 0.1f);
            health.Refill();
            Assert.That(health.Player, Is.EqualTo(1f));
            Assert.That(health.Of(hurt), Is.EqualTo(1f));
        }
        #endregion

        #region KeptHealthClamps - 0~1 밖은 잘라서 적음
        [Test]
        public void KeptHealthClamps()
        {
            // 남은 체력
            var health = new HealthService(new HealthEntry());
            health.KeepPlayer(1.7f);
            Assert.That(health.Player, Is.EqualTo(1f));
            health.KeepPlayer(-0.2f);
            Assert.That(health.Player, Is.EqualTo(0f));
        }
        #endregion

        #region MakeMember - 시험용 모험가 (이름·직업 없이. 남은 체력은 누구인지만 봄)
        static MercenaryEntry MakeMember() => (MercenaryEntry)FormatterServices.GetUninitializedObject(typeof(MercenaryEntry));
        #endregion
    }
}
