using System;
using NUnit.Framework;
using UnityEngine;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 표범: 숨어 있기, 보고 있으면 멈추기, 웅크렸다 덮치기, 걷는 사람 덮치기, 들키면 기본 행동, 바위에 가려지기, 화면으로 보기, 맨 뒤 사람, 다치면 달아나기
    public sealed partial class EnemyGimmickTests
    {
        #region LeopardFreezesWhileWatched - 표범이 앞에 보이면 멈추고, 등을 돌리면 다가옴. 그동안은 전투 상황이 아니고 모험가가 상대하지 않지만 플레이어는 겨눌 수 있음
        [Test]
        public void LeopardFreezesWhileWatched() => OnTestGround(() =>
        {
            // 앞에 선 표범
            EnemyController leopard = SpawnLeopard(Vector3.forward * 10f);
            RunUntil(leopard, "몰래 다가가기 · 멈추기", Notice);
            Look(_person, Vector3.back);
            RunUntil(leopard, "몰래 다가가기 · 다가가기", Notice);
            Look(_person, Vector3.forward);
            RunUntil(leopard, "몰래 다가가기 · 멈추기", Notice);
            Run(5f);
            Assert.That(leopard.DebugDoing, Is.EqualTo("몰래 다가가기 · 멈추기"));
            Assert.That(_field.InCombat, Is.False);
            Assert.That(leopard.Target, Is.Null);
            Assert.That(_field.Nearest(FieldTeam.Enemy, High, 100f), Is.Null);
            Assert.That(_field.AimTarget(new Ray(_person.AimPoint, Vector3.forward), 100f, 1f), Is.EqualTo(leopard.Unit));
        });
        #endregion

        #region LeopardPouncesOnTheBack - 등 뒤의 표범은 0.5초 웅크렸다가 덮쳐서 한 번 때리고(14), 덮치는 순간부터 전투 상황. 다 내려선 다음에는 기본 행동으로 싸움
        [Test]
        public void LeopardPouncesOnTheBack() => OnTestGround(() =>
        {
            // 등 뒤에 바짝 선 표범 (걷지 않는 시험이라 제자리에서 닿는 거리)
            EnemyController leopard = SpawnLeopard(Vector3.back * 1.1f);
            RunUntil(leopard, "몰래 다가가기 · 웅크리기", Notice + Frame);
            Run(0.4f);
            Assert.That(leopard.DebugDoing, Is.EqualTo("몰래 다가가기 · 웅크리기"));
            Assert.That(_field.InCombat, Is.False);
            RunUntil(leopard, "몰래 다가가기 · 덮치기", 0.2f);
            Assert.That(_field.InCombat, Is.True);
            Assert.That(_field.Nearest(FieldTeam.Enemy, High, 100f), Is.EqualTo(leopard.Unit));
            RunUntil(leopard, "몰래 다가가기 · 땅에 내려서기", Frame);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - leopard.Monster.Damage));
            Run(0.4f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - leopard.Monster.Damage));
            RunUntil(leopard, "기본 행동 · 때릴 준비", 0.5f);
            Assert.That(_field.InCombat, Is.True);
        });
        #endregion

        #region LeopardComesCloserToAWalker - 4m 앞에 선 사람에게는 바로 웅크리지만, 걸어서 멀어지는 사람에게는 뛰어서 닿을 만큼(2m) 더 다가가서 웅크림
        /// <param name="gap">표범과 그 사람 사이 (m)</param>
        /// <param name="speed">그 사람이 앞으로 걷는 속도 (m/s)</param>
        /// <param name="crouches">웅크리는지</param>
        [TestCase(4f, 0f, true)]
        [TestCase(4f, 5.6f, false)]
        [TestCase(2f, 5.6f, true)]
        public void LeopardComesCloserToAWalker(float gap, float speed, bool crouches) => OnTestGround(() =>
        {
            // 알아챌 때까지는 멀리 있다가, 그다음부터 같은 거리로 따라가는 표범
            EnemyController leopard = SpawnLeopard(Vector3.back * 15f);
            RunUntil(leopard, "몰래 다가가기 · 다가가기", Notice);
            WalkPerson(Vector3.forward * speed, Notice, () => leopard.transform.position = _person.transform.position + Vector3.back * 15f);
            // 그 거리에서 웅크린 적이 있는지
            bool crouched = false;
            WalkPerson(Vector3.forward * speed, 1f, () =>
            {
                if (leopard.DebugDoing.EndsWith("웅크리기", StringComparison.Ordinal)) crouched = true;
                else leopard.transform.position = _person.transform.position + Vector3.back * gap;
            });
            Assert.That(crouched, Is.EqualTo(crouches));
        });
        #endregion

        #region LeopardLeapsAheadOfAWalker - 옆으로 걷는 사람은 지금 자리가 아니라 걸어갈 곳을 보고 뜀 (3m 앞을 초속 5.6m로 지나면 15도쯤). 서 있으면 그 사람을 봄
        /// <param name="speed">그 사람이 오른쪽으로 걷는 속도 (m/s)</param>
        /// <param name="min">앞질러 보는 각도의 최소 (도)</param>
        /// <param name="max">최대 (도)</param>
        [TestCase(0f, -1f, 1f)]
        [TestCase(5.6f, 10f, 25f)]
        public void LeopardLeapsAheadOfAWalker(float speed, float min, float max) => OnTestGround(() =>
        {
            // 등 뒤 3m에서 같이 옮겨 가는 표범
            EnemyController leopard = SpawnLeopard(Vector3.back * 3f);
            // 뛰기 시작한 프레임에, 그때 그 사람이 있던 쪽에서 오른쪽으로 벗어난 각도 (도)
            float ahead = float.NaN;
            WalkPerson(Vector3.right * speed, 1.5f, () =>
            {
                if (!leopard.DebugDoing.EndsWith("덮치기", StringComparison.Ordinal) && !leopard.DebugDoing.EndsWith("내려서기", StringComparison.Ordinal)) leopard.transform.position = _person.transform.position + Vector3.back * 3f;
                else if (float.IsNaN(ahead)) ahead = Vector3.SignedAngle(_person.transform.position - Vector3.right * (speed * Frame) - leopard.transform.position, leopard.transform.forward, Vector3.up);
            });
            Assert.That(ahead, Is.InRange(min, max));
        });
        #endregion

        #region CrouchHoldsWhileWatched - 웅크린 표범을 돌아보면 안 덮치고 기다렸다가, 다시 등을 돌리면 덮침
        [Test]
        public void CrouchHoldsWhileWatched() => OnTestGround(() =>
        {
            // 등 뒤의 표범
            EnemyController leopard = SpawnLeopard(Vector3.back * 3f);
            RunUntil(leopard, "몰래 다가가기 · 웅크리기", Notice + Frame);
            Look(_person, Vector3.back);
            Run(4f);
            Assert.That(leopard.DebugDoing, Is.EqualTo("몰래 다가가기 · 웅크리기"));
            Look(_person, Vector3.forward);
            RunUntil(leopard, "몰래 다가가기 · 덮치기", Notice + 0.5f);
        });
        #endregion

        #region LeopardIsFoundWhenHit - 다가오다가 맞으면 (피해가 없는 주문이어도) 들켜서 기본 행동으로 덤비고, 그때부터 모험가도 상대함
        /// <param name="damage">맞은 주문의 피해</param>
        [TestCase(10f)]
        [TestCase(0f)]
        public void LeopardIsFoundWhenHit(float damage) => OnTestGround(() =>
        {
            // 앞에 선 표범
            EnemyController leopard = SpawnLeopard(Vector3.forward * 10f);
            RunUntil(leopard, "몰래 다가가기 · 멈추기", Notice);
            leopard.Unit.TakeSpell(damage, FieldStatus.Mud, SpellElement.None, _person);
            Run(Notice);
            Assert.That(leopard.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            Assert.That(_field.InCombat, Is.True);
            Assert.That(_field.Nearest(FieldTeam.Enemy, High, 100f), Is.EqualTo(leopard.Unit));
            Look(_person, Vector3.back);
            Run(3f);
            Assert.That(leopard.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
        });
        #endregion

        #region RockHidesTheLeopard - 앞에 있어도 바위 뒤면 못 본 것이라 다가오고, 바위가 없어지면 멈춤. 사이에 선 다른 몸은 안 가림
        [Test]
        public void RockHidesTheLeopard() => OnTestGround(() =>
        {
            // 사이의 바위와 그 뒤의 표범
            Transform rock = AddRock(High + Vector3.forward * 5f);
            EnemyController leopard = SpawnLeopard(Vector3.forward * 10f);
            RunUntil(leopard, "몰래 다가가기 · 다가가기", Notice);
            Run(1f);
            Assert.That(leopard.DebugDoing, Is.EqualTo("몰래 다가가기 · 다가가기"));
            rock.position += Vector3.right * 10f;
            Spawn(Prefabs + "Boar", Data + "Boar", High + Vector3.forward * 5f, 2);
            Physics.SyncTransforms();
            RunUntil(leopard, "몰래 다가가기 · 멈추기", Notice);
        });
        #endregion

        #region PlayerSeesWithTheScreen - 플레이어는 화면에 보이는 것만 본 것: 몸이 앞을 향해도 화면이 다른 쪽이면 못 본 것
        [Test]
        public void PlayerSeesWithTheScreen() => OnTestGround(() =>
        {
            // 앞에 선 표범과 화면 카메라
            EnemyController leopard = SpawnLeopard(Vector3.forward * 10f);
            Camera eye = AddEye();
            Assert.That(_field.IsWatched(leopard.Unit), Is.True);
            eye.transform.rotation = Quaternion.Euler(0f, 40f, 0f);
            Assert.That(_field.IsWatched(leopard.Unit), Is.True);
            eye.transform.rotation = Quaternion.Euler(0f, 70f, 0f);
            Assert.That(_field.IsWatched(leopard.Unit), Is.False);
            // 표범을 보고 있는 모험가
            AddPerson(High + Vector3.left * 3f);
            Assert.That(_field.IsWatched(leopard.Unit), Is.True);
        });
        #endregion

        #region RearmostIsBehindThePlayer - 맨 뒤 사람은 플레이어가 보는 쪽에서 가장 뒤에 있는 살아 있는 사람. 너무 멀면 뺌
        [Test]
        public void RearmostIsBehindThePlayer()
        {
            // 앞사람과 뒷사람
            FieldUnitController front = AddPerson(Vector3.forward * 5f);
            FieldUnitController rear = AddPerson(Vector3.back * 4f);
            Assert.That(_field.Rearmost(Vector3.right * 20f, 46f), Is.EqualTo(rear));
            Look(_person, Vector3.back);
            Assert.That(_field.Rearmost(Vector3.right * 20f, 46f), Is.EqualTo(front));
            Look(_person, Vector3.forward);
            rear.TakeDamage(float.MaxValue, null);
            Assert.That(_field.Rearmost(Vector3.right * 20f, 46f), Is.EqualTo(_person));
            Assert.That(_field.Rearmost(Vector3.right * 60f, 46f), Is.Null);
        }
        #endregion

        #region LeopardPouncesOnTheRearmost - 플레이어가 더 가까워도 맨 뒤의 모험가를 덮침
        [Test]
        public void LeopardPouncesOnTheRearmost() => OnTestGround(() =>
        {
            // 맨 뒤의 모험가, 그 옆이면서 플레이어와도 닿는 표범
            FieldUnitController rear = AddPerson(High + new Vector3(1.4f, 0f, -0.6f));
            EnemyController leopard = SpawnLeopard(new Vector3(0.6f, 0f, -0.6f));
            RunUntil(leopard, "몰래 다가가기 · 땅에 내려서기", 1.5f);
            Assert.That(rear.Hp, Is.EqualTo(PersonHp - leopard.Monster.Damage));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        });
        #endregion

        #region WoundedLeopardFlees - 들킨 표범은 체력이 1/4보다 많으면 덤비고, 1/4까지 줄면 달아남 (전투 상황이 끝남)
        [Test]
        public void WoundedLeopardFlees() => OnTestGround(() =>
        {
            // 앞에 선 표범
            EnemyController leopard = SpawnLeopard(Vector3.forward * 10f);
            Run(Notice);
            leopard.Unit.TakeDamage(leopard.Unit.MaxHp * 0.75f - 1f, _person);
            Run(Notice);
            Assert.That(leopard.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            leopard.Unit.TakeDamage(1f, _person);
            Run(Notice);
            Assert.That(leopard.DebugDoing, Does.StartWith("달아나기"));
            Assert.That(_field.InCombat, Is.False);
        });
        #endregion

        #region LeopardLiesInWait - 아직 못 알아챈 표범은 안 돌아다니고 숨어 있음 (늑대는 돌아다님)
        [Test]
        public void LeopardLiesInWait() => OnTestGround(() =>
        {
            // 알아채는 거리 밖의 표범과 늑대
            EnemyController leopard = SpawnLeopard(Vector3.forward * 21f);
            EnemyController wolf = Spawn(Prefabs + "Wolf", Data + "Wolf", High + Vector3.back * 21f, 2);
            Run(6f);
            Assert.That(leopard.DebugDoing, Is.EqualTo("기본 행동 · 숨어 있기"));
            Assert.That(wolf.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
        });
        #endregion

        #region WalkPerson - 사람을 그 속도로 걷게 하면서 적을 돌림. 사람을 한 걸음 옮길 때마다 적을 돌리기 전에 할 일을 함
        /// <param name="velocity">걷는 속도 (m/s, 방향 포함)</param>
        /// <param name="seconds">걷는 시간 (초)</param>
        /// <param name="stepped">한 걸음마다 할 일</param>
        void WalkPerson(Vector3 velocity, float seconds, System.Action stepped)
        {
            for (float time = 0f; time < seconds - Frame * 0.5f; time += Frame)
            {
                _person.transform.position += velocity * Frame;
                stepped();
                Run(Frame);
            }
        }
        #endregion

        #region SpawnLeopard - 사람을 평지 가운데(+z를 봄)에 세우고, 거기서 그만큼 떨어진 자리에 표범을 놓음
        /// <param name="offset">사람에게서 떨어진 거리·방향</param>
        EnemyController SpawnLeopard(Vector3 offset)
        {
            _person.transform.SetPositionAndRotation(High, Quaternion.identity);
            // 놓은 표범
            EnemyController leopard = Spawn(Prefabs + "Leopard", Data + "Leopard", High + offset, 1);
            Physics.SyncTransforms();
            return leopard;
        }
        #endregion
    }
}
