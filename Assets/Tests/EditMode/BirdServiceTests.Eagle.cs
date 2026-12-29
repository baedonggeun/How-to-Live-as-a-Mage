using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    // 독수리: 둥지에 앉아 있는 동안은 모험가가 안 건드리고, 다가온 사람에게는 덤빔. 비가 오거나 밤이면 안 덤빔. 잡으면 고기가 되고 사흘 뒤에 옴
    public sealed partial class BirdServiceTests
    {
        #region EagleIsLeftAloneUntilItComes - 둥지에 앉은 독수리는 모험가 눈에 안 걸리고, 날아올라 덤비면 걸림
        [Test]
        public void EagleIsLeftAloneUntilItComes()
        {
            Open(60f, Nest(2));
            Assert.That(Eagles(), Has.Length.EqualTo(2));
            Assert.That(Eagles().All(eagle => eagle.Unit.Cover == FieldCover.Unnoticed && !eagle.IsAloft), Is.True);
            Walk(25f);
            Hunt(3f);
            Assert.That(Eagles().All(eagle => eagle.Unit.Cover == FieldCover.Open && eagle.IsAloft), Is.True);
        }
        #endregion

        #region RainAndNightKeepItIn - 비가 오거나 밤이면 바로 앞에 가도 안 날아오름
        /// <param name="part">때</param>
        /// <param name="isRaining">비가 오는지</param>
        [TestCase(DayPart.Day, true)]
        [TestCase(DayPart.Night, false)]
        public void RainAndNightKeepItIn(DayPart part, bool isRaining)
        {
            Open(60f, Nest(1));
            (_part, _raining) = (part, isRaining);
            Walk(4f);
            Hunt(4f);
            Assert.That(Eagles().Single().IsAloft, Is.False);
            Assert.That(_field.InCombat, Is.False);
        }
        #endregion

        #region NightNestIsEmptyWhenUnseen - 밤에는 안 보일 만큼 멀어지면 없고, 밤에 가도 없음. 새벽에 오면 있음
        [Test]
        public void NightNestIsEmptyWhenUnseen()
        {
            Open(60f, Nest(1));
            _part = DayPart.Night;
            Walk(75f);
            Assert.That(Eagles(), Has.Length.EqualTo(1));
            Walk(90f);
            Assert.That(Eagles(), Is.Empty);
            Move(30f);
            Assert.That(Eagles(), Is.Empty);
            Move(300f);
            _part = DayPart.Dawn;
            Move(110f);
            Assert.That(Eagles(), Has.Length.EqualTo(1));
        }
        #endregion

        #region CaughtEagleComesBackInThreeDays - 한 번에 떨어져 고기가 되고, 그 자리는 사흘 비어 있음. 같은 둥지의 다른 하나는 그대로
        [Test]
        public void CaughtEagleComesBackInThreeDays()
        {
            Open(60f, Nest(2));
            Eagles()[0].Unit.TakeDamage(1f, _person);
            Assert.That(Eagles(), Has.Length.EqualTo(1));
            Wait(1f);
            Assert.That(Meats().Single().Id, Is.EqualTo("bird_meat"));
            Assert.That(_birds.Pick(Meats().Single()), Is.True);
            foreach ((int day, int eagles) in new[] { (1, 1), (3, 1), (4, 2) })
            {
                _day = day;
                Move(400f);
                Move(60f);
                Assert.That(Eagles(), Has.Length.EqualTo(eagles), $"{day}일째");
            }
        }
        #endregion

        #region ForgettingBringsTheEagleBack - 디버그로 잡은 기록을 지우면 잡은 독수리가 둥지에 바로 다시 앉아 있음
        [Test]
        public void ForgettingBringsTheEagleBack()
        {
            Open(60f, Nest(2));
            Eagles()[0].Unit.TakeDamage(1f, _person);
            Wait(5f);
            Assert.That(Eagles(), Has.Length.EqualTo(1));
            _birds.DebugForget();
            Assert.That(Eagles().Count(eagle => eagle.Unit.Cover == FieldCover.Unnoticed && !eagle.IsAloft), Is.EqualTo(2));
        }
        #endregion

        #region Nest - 독수리 둥지 하나 (가운데)
        /// <param name="seats">앉는 자리 수</param>
        EagleNestView Nest(int seats)
        {
            var nest = Make("Nest").AddComponent<EagleNestView>();
            nest.transform.position = At;
            // 앉는 자리
            Component[] places = Enumerable.Range(0, seats).Select(i =>
            {
                Transform seat = Make("Seat").transform;
                seat.position = At + Vector3.right * i;
                return (Component)seat;
            }).ToArray();
            var fields = new SerializedObject(nest);
            Fill(fields.FindProperty("_seats"), places);
            fields.ApplyModifiedPropertiesWithoutUndo();
            return nest;
        }
        #endregion

        #region Eagles - 나와 있는 산 독수리
        EnemyController[] Eagles()
        {
            _field.FindInRadius(FieldTeam.Enemy, At, 2000f, _near);
            return _near.Select(unit => unit.GetComponent<EnemyController>()).Where(body => body != null).ToArray();
        }
        #endregion

        #region Hunt - 파티는 가만히 있고 새와 독수리를 그만큼 돌림
        /// <param name="seconds">시간 (초)</param>
        void Hunt(float seconds)
        {
            for (float time = 0f; time < seconds; time += 0.05f)
            {
                foreach (EnemyController eagle in Eagles()) eagle.DebugTick(0.05f);
                _birds.Step(_person.transform.position, 0.05f);
            }
        }
        #endregion
    }
}
