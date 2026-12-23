using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    // 아울베어: 켜진 횃불 앞에서 포효해 끄기, 밤에 불빛 찾아가기, 불 주문에 눈이 부셔 멈칫하기, 앞발 후려치기
    public sealed partial class EnemyGimmickTests
    {
        #region OwlbearRoarsTorchesOut - 켜진 횃불이 12m 안이면 0.7초 멈춰 섰다가 포효하고, 포효하는 순간 둘레의 횃불이 다 꺼짐. 다 포효하면 덤비고, 다시 붙이면 또 포효함
        [Test]
        public void OwlbearRoarsTorchesOut()
        {
            // 횃불 캡슐, 사람 옆의 횃불과 멀리 있는 횃불
            TorchHandler torches = OpenTorches();
            TorchView near = TakeTorch(torches);
            TorchView far = TakeTorch(torches);
            far.transform.position = Vector3.back * 30f;
            EnemyController owlbear = SpawnPortal("Owlbear", Vector3.forward * 11f);
            RunUntil(owlbear, "횃불 끄기 · 멈춰 서기", Notice);
            Assert.That(near.IsLit, Is.True);
            RunUntil(owlbear, "횃불 끄기 · 포효하기", 0.8f);
            Assert.That(near.IsLit, Is.False);
            Assert.That(far.IsLit, Is.True);
            Assert.That(torches.Lit, Has.Count.EqualTo(1));
            RunUntil(owlbear, "기본 행동 · 쫓기", 1.7f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            torches.Relight(near);
            Assert.That(near.IsLit, Is.True);
            RunUntil(owlbear, "횃불 끄기 · 멈춰 서기", Notice);
        }
        #endregion

        #region OwlbearSeeksTheLightAtNight - 알아채는 거리 밖의 횃불은 낮에는 그대로 두고, 밤이면 보고 찾아감. 불이 꺼지면 그만둠
        [Test]
        public void OwlbearSeeksTheLightAtNight()
        {
            // 횃불 캡슐, 사람 옆의 횃불, 40m 앞의 아울베어
            TorchHandler torches = OpenTorches();
            TakeTorch(torches);
            EnemyController owlbear = SpawnPortal("Owlbear", Vector3.forward * 40f);
            Run(1f);
            Assert.That(owlbear.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
            _field.NightNow = () => true;
            RunUntil(owlbear, "불빛 찾아가기 · 걸어가기", Notice);
            Assert.That(_field.InCombat, Is.False);
            torches.BlowOut(Vector3.zero, 5f);
            RunUntil(owlbear, "기본 행동 · 돌아다니기", Notice);
        }
        #endregion

        #region FirelightDazzlesOwlbear - 치켜들던 아울베어 가까이에 불 주문이 떨어지면 2.5초 동안 아무것도 못 함. 물 주문이나 먼 불 주문은 상관없음
        [Test]
        public void FirelightDazzlesOwlbear()
        {
            // 바로 앞의 아울베어
            EnemyController owlbear = SpawnPortal("Owlbear", Vector3.forward * 2f);
            RunUntil(owlbear, "후려치기 · 치켜들기", Notice);
            _field.ReportSpellLanded(Vector3.forward * 6f, SpellElement.Water);
            _field.ReportSpellLanded(Vector3.forward * 20f, SpellElement.Fire);
            Run(0.1f);
            Assert.That(owlbear.DebugDoing, Is.EqualTo("후려치기 · 치켜들기"));
            _field.ReportSpellLanded(Vector3.forward * 6f, SpellElement.Fire);
            Run(2.4f);
            Assert.That(owlbear.DebugDoing, Is.EqualTo("경직 · 눈이 부셔 멈칫"));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            RunUntil(owlbear, "후려치기 · 치켜들기", 0.5f);
        }
        #endregion

        #region OwlbearPawHitsTheFront - 앞발은 0.7초 치켜든 다음 앞쪽 100도 안의 사람을 다 때리고(28), 그사이 물러난 사람은 안 맞음
        [Test]
        public void OwlbearPawHitsTheFront()
        {
            // 바로 앞의 아울베어, 나란히 선 사람과 물러날 사람
            EnemyController owlbear = SpawnPortal("Owlbear", Vector3.forward * 2f);
            FieldUnitController beside = AddPerson(Vector3.right * 0.8f);
            FieldUnitController away = AddPerson(Vector3.left * 0.8f);
            RunUntil(owlbear, "후려치기 · 치켜들기", Notice);
            away.transform.position = Vector3.back * 4f;
            RunUntil(owlbear, "후려치기 · 휘두르기", 0.8f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - 28f));
            Assert.That(beside.Hp, Is.EqualTo(PersonHp - 28f));
            Assert.That(away.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region OpenTorches - 횃불 캡슐을 만들어 상태가 하듯 현장 규칙과 이음 (횃불 셋을 가지고 시작)
        TorchHandler OpenTorches()
        {
            // 횃불 캡슐
            var torches = new TorchHandler(new TorchEntry { Owned = 3 }, AssetDatabase.LoadAssetAtPath<TorchView>("Assets/Prefabs/World/Torch.prefab"));
            _field.LitTorches = () => torches.Lit;
            _field.TorchesBlownOut += torches.BlowOut;
            return torches;
        }
        #endregion

        #region TakeTorch - 횃불 하나를 켬 (사람 자리에 놓임. 시험이 끝나면 지움)
        /// <param name="torches">횃불 캡슐</param>
        TorchView TakeTorch(TorchHandler torches)
        {
            // 켠 횃불
            TorchView torch = torches.Take();
            _extras.Add(torch.gameObject);
            return torch;
        }
        #endregion
    }
}
