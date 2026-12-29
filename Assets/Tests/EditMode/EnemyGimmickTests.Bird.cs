using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    // 독수리의 몸 (다른 나는 몬스터와 같은 기믹): 30m 안이면 덤비고, 4초에 한 번 내리꽂고, 둥지에서 40m 넘게는 안 쫓아감. 한 둥지의 둘은 번갈아 내리꽂음
    public sealed partial class EnemyGimmickTests
    {
        #region EagleComesAtThirtyMeters - 30m 안에 들어온 사람에게만 날아오름
        /// <param name="distance">사람까지 (m)</param>
        /// <param name="comes">덤비는지</param>
        [TestCase(29f, true)]
        [TestCase(32f, false)]
        public void EagleComesAtThirtyMeters(float distance, bool comes)
        {
            EnemyController eagle = NestedEagle(distance);
            Run(2f);
            Assert.That(eagle.IsAloft, Is.EqualTo(comes));
        }
        #endregion

        #region EagleDivesEveryFourSeconds - 서 있는 사람을 4초에 한 번 내리꽂아 할큄 (한 번에 6, 안 밀어냄)
        [Test]
        public void EagleDivesEveryFourSeconds()
        {
            NestedEagle(12f);
            // 맞은 때 (초)
            var hits = new List<float>();
            float hp = _person.Hp, time = 0f;
            for (; time < 30f && hits.Count < 5; time += Frame)
            {
                Run(Frame);
                if (_person.Hp == hp) continue;
                Assert.That(hp - _person.Hp, Is.EqualTo(6f));
                hp = _person.Hp;
                hits.Add(time);
            }
            Assert.That(hits, Has.Count.EqualTo(5));
            Assert.That(hits[0], Is.LessThan(5f));
            for (int i = 1; i < hits.Count; i++) Assert.That(hits[i] - hits[i - 1], Is.EqualTo(4f).Within(0.5f));
            Assert.That(_person.transform.position, Is.EqualTo(Vector3.zero));
        }
        #endregion

        #region TwoEaglesTakeTurns - 한 둥지의 둘은 번갈아 내리꽂아서 한꺼번에 둘이 때리지 않고, 둘 다 4초에 한 번씩 때림. 맴도는 동안 겹쳐 날지 않음. 하나가 떨어지면 남은 하나는 4초에 한 번 때림
        [Test]
        public void TwoEaglesTakeTurns()
        {
            // 한 둥지에 나란히 앉은 둘
            EnemyController first = NestedEagle(12f);
            EnemyController second = NestedEagle(12f, 1.2f);
            // 맞은 때 (초), 둘 다 떠 있는 프레임 수, 그 가운데 날개가 닿을 만큼 겹친 프레임 수
            var hits = new List<float>();
            int aloft = 0, overlapped = 0;
            float hp = _person.Hp;
            for (float time = 0f; time < 30f; time += Frame)
            {
                Run(Frame);
                if (first.transform.position.y > 6f && second.transform.position.y > 6f)
                {
                    aloft++;
                    if (Vector3.Distance(first.transform.position, second.transform.position) < 2f) overlapped++;
                }
                if (_person.Hp == hp) continue;
                Assert.That(hp - _person.Hp, Is.EqualTo(6f), $"{time}초");
                hp = _person.Hp;
                hits.Add(time);
            }
            Assert.That(hits, Has.Count.InRange(12, 14));
            for (int i = 1; i < hits.Count; i++) Assert.That(hits[i] - hits[i - 1], Is.GreaterThan(1f));
            for (int i = 2; i < hits.Count; i++) Assert.That(hits[i] - hits[i - 2], Is.EqualTo(4f).Within(0.5f));
            Assert.That(overlapped, Is.LessThan(aloft * 0.1f));
            Kill(first);
            Run(5f);
            hits.Clear();
            hp = _person.Hp;
            for (float time = 0f; time < 12f; time += Frame)
            {
                Run(Frame);
                if (_person.Hp == hp) continue;
                hp = _person.Hp;
                hits.Add(time);
            }
            Assert.That(hits, Has.Count.EqualTo(3));
        }
        #endregion

        #region EagleGoesBackToTheNest - 둥지에서 40m 넘게 멀어진 사람은 그만 쫓고 둥지로 돌아가 앉음. 그 거리 안이면 계속 쫓음
        [Test]
        public void EagleGoesBackToTheNest()
        {
            EnemyController eagle = NestedEagle(12f);
            Run(4f);
            Assert.That(eagle.Noticed, Is.EqualTo(_person));
            _person.transform.position = eagle.Lair + Vector3.back * 38f;
            Run(4f);
            Assert.That(eagle.Noticed, Is.EqualTo(_person));
            _person.transform.position = eagle.Lair + Vector3.back * 42f;
            Run(1f);
            Assert.That(eagle.Noticed, Is.Null);
            Run(20f);
            Assert.That(eagle.IsAloft, Is.False);
            Assert.That(eagle.FlatDistance(eagle.Lair), Is.LessThan(1.5f));
        }
        #endregion

        #region EagleFallsInOneHit - 체력이 1이라 한 번 맞으면 하늘에서 떨어짐
        [Test]
        public void EagleFallsInOneHit()
        {
            EnemyController eagle = NestedEagle(12f);
            Run(3f);
            Assert.That(eagle.IsAloft, Is.True);
            eagle.Unit.TakeDamage(1f, _person);
            Assert.That(eagle.Unit.IsAlive, Is.False);
            Run(3f);
            Assert.That(eagle.IsAloft, Is.False);
        }
        #endregion

        #region NestedEagle - 사람에게서 그만큼 떨어진 둥지를 지키는 독수리 (진짜 데이터)
        /// <param name="distance">사람까지 (m)</param>
        /// <param name="aside">둥지에서 옆으로 비켜 앉은 거리 (m)</param>
        EnemyController NestedEagle(float distance, float aside = 0f)
        {
            AddFloor();
            EnemyController eagle = Spawn("Assets/Prefabs/World/Bird/Eagle", Data + "Eagle", Vector3.forward * distance + Vector3.right * aside, 1);
            HauntEntry guard = AssetDatabase.LoadAssetAtPath<EagleSO>("Assets/Data/Birds/Eagle.asset").Guard;
            eagle.Settle(eagle.transform.position, eagle.transform.position, Vector3.zero, guard, guard.Pace);
            return eagle;
        }
        #endregion
    }
}
