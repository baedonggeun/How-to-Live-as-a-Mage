using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 초식 동물: 사슴(알리고 달아나기, 주문에 놀라기), 토끼·비버(숨고 나오기, 안에서 못 겨눔, 사람이 입구에 더 가까우면 그냥 달아나기, 안에서 쓰러지면 입구로), 산양(안 알리고 절벽으로). 짐승이 다 같이 돌아도 새로 할당하는 메모리 없음
    public sealed partial class EnemyGimmickTests
    {
        #region DeerAlarmThenFlee - 사슴: 하나가 알아채면 다 같이 0.8초 알린 다음 달아남. 스스로 알아챈 것은 하나뿐. 전투 상황이 아니고 붙어 있어도 안 때림
        [Test]
        public void DeerAlarmThenFlee() => OnTestGround(() =>
        {
            // 가까이 있는 사슴 떼
            _person.transform.position = High;
            for (int i = 0; i < 5; i++) Spawn(Prefabs + "Deer", Data + "Deer", High + new Vector3(i * 0.5f - 1f, 0f, 1f), 1);
            Run(Notice);
            Assert.That(Doings(), Is.All.EqualTo("알리고 달아나기 · 알리기"));
            Assert.That(_enemies.Count(deer => deer.Spotted), Is.EqualTo(1));
            Run(0.8f);
            Assert.That(Doings(), Is.All.EqualTo("알리고 달아나기 · 달아나기"));
            Run(10f);
            Assert.That(Doings(), Is.All.EqualTo("알리고 달아나기 · 달아나기"));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            Assert.That(_field.InCombat, Is.False);
            Assert.That(_enemies.All(deer => deer.Target == null), Is.True);
        });
        #endregion

        #region SpellFrightensDeer - 못 알아챈 사슴도 25m 안에 주문이 떨어지면 놀라서 무리째 달아남. 그 밖이면 가만히 있음. 토끼는 주문에 안 놀람
        [Test]
        public void SpellFrightensDeer() => OnTestGround(() =>
        {
            // 알아채는 거리 밖의 사슴 둘과 토끼
            _person.transform.position = High;
            EnemyController deer = Spawn(Prefabs + "Deer", Data + "Deer", High + Vector3.forward * 30f, 1);
            EnemyController friend = Spawn(Prefabs + "Deer", Data + "Deer", High + Vector3.forward * 40f, 1);
            EnemyController rabbit = Spawn(Prefabs + "Rabbit", Data + "Rabbit", High + Vector3.forward * 30f, 2);
            _field.ReportSpellLanded(deer.transform.position + Vector3.right * 26f, SpellElement.None);
            Run(Notice);
            Assert.That(Doings(), Is.All.EqualTo("기본 행동 · 돌아다니기"));
            _field.ReportSpellLanded(deer.transform.position + Vector3.right * 20f, SpellElement.None);
            Run(Frame);
            Assert.That(deer.DebugDoing, Is.EqualTo("알리고 달아나기 · 알리기"));
            Assert.That(friend.DebugDoing, Is.EqualTo("알리고 달아나기 · 알리기"));
            Assert.That(rabbit.DebugDoing, Is.EqualTo("기본 행동 · 돌아다니기"));
        });
        #endregion

        #region PreyHidesAndComesOut - 토끼는 굴로, 비버는 물속으로 숨음: 안에서는 못 겨누고 못 맞힘. 둘레에 사람이 있으면 계속 숨고, 없어진 지 10초면 입구로 나와 다시 돌아다님
        /// <param name="prey">동물 프리팹 이름</param>
        /// <param name="kind">숨는 곳의 종류</param>
        [TestCase("Rabbit", HideoutKind.Burrow)]
        [TestCase("Beaver", HideoutKind.Pond)]
        public void PreyHidesAndComesOut(string prey, HideoutKind kind) => WithHideouts(() =>
        {
            // 입구, 입구에서 트인 쪽, 입구 앞의 동물
            (Vector3 mouth, Vector3 open) = Mouth(kind);
            _person.transform.position = mouth + open * 8f;
            EnemyController animal = Spawn(Prefabs + prey, Data + prey, mouth + open * 0.5f, 1);
            RunUntil(animal, "알리고 달아나기 · 알리기", Notice);
            RunUntil(animal, "알리고 달아나기 · 들어가기", 1.2f);
            Assert.That(_field.Nearest(FieldTeam.Enemy, mouth, 100f), Is.Null);
            RunUntil(animal, "알리고 달아나기 · 숨어 있기", 3f);
            Assert.That(animal.Unit.Cover, Is.EqualTo(FieldCover.Inside));
            Assert.That(animal.transform.Find("Visual").gameObject.activeSelf, Is.False);
            Assert.That(_field.AimTarget(new Ray(_person.AimPoint, animal.Unit.AimPoint - _person.AimPoint), 100f, 1f), Is.Null);
            // 입구 둘레에서 맞는 몸
            var hit = new List<FieldUnitController>();
            _field.FindInRadius(FieldTeam.Enemy, mouth, 10f, hit);
            Assert.That(hit, Is.Empty);
            Run(30f);
            Assert.That(animal.DebugDoing, Is.EqualTo("알리고 달아나기 · 숨어 있기"));
            _person.transform.position = mouth + open * 20f;
            Run(9.5f);
            Assert.That(animal.DebugDoing, Is.EqualTo("알리고 달아나기 · 숨어 있기"));
            RunUntil(animal, "알리고 달아나기 · 나오기", 1f);
            RunUntil(animal, "기본 행동 · 돌아다니기", 3f);
            Assert.That(animal.Unit.Cover, Is.EqualTo(FieldCover.Open));
            Assert.That(animal.transform.Find("Visual").gameObject.activeSelf, Is.True);
            Assert.That(animal.FlatDistance(mouth), Is.LessThan(0.6f));
        });
        #endregion

        #region RabbitAvoidsAGuardedBurrow - 사람이 굴 입구에 더 가까우면 굴로 안 들어가고 그냥 달아남. 사람이 비키면 굴로 들어감
        [Test]
        public void RabbitAvoidsAGuardedBurrow() => WithHideouts(() =>
        {
            // 굴 입구를 막고 선 사람과 그 앞의 토끼
            (Vector3 mouth, Vector3 open) = Mouth(HideoutKind.Burrow);
            _person.transform.position = mouth;
            EnemyController rabbit = Spawn(Prefabs + "Rabbit", Data + "Rabbit", mouth + open * 0.5f, 1);
            RunUntil(rabbit, "알리고 달아나기 · 달아나기", 1f);
            Run(5f);
            Assert.That(rabbit.DebugDoing, Is.EqualTo("알리고 달아나기 · 달아나기"));
            _person.transform.position = mouth + open * 11f;
            RunUntil(rabbit, "알리고 달아나기 · 들어가기", Frame);
        });
        #endregion

        #region DyingInsideLeavesTheBodyAtTheMouth - 굴 속에서 쓰러지면 시체가 입구에 보임
        [Test]
        public void DyingInsideLeavesTheBodyAtTheMouth() => WithHideouts(() =>
        {
            // 굴에 숨은 토끼
            (Vector3 mouth, Vector3 open) = Mouth(HideoutKind.Burrow);
            _person.transform.position = mouth + open * 8f;
            EnemyController rabbit = Spawn(Prefabs + "Rabbit", Data + "Rabbit", mouth + open * 0.5f, 1);
            RunUntil(rabbit, "알리고 달아나기 · 숨어 있기", 4f);
            Assert.That(rabbit.FlatDistance(mouth), Is.GreaterThan(1.5f));
            Kill(rabbit);
            Assert.That(rabbit.FlatDistance(mouth), Is.LessThan(0.6f));
            Assert.That(rabbit.transform.Find("Visual").gameObject.activeSelf, Is.True);
            Assert.That(rabbit.GetComponent<Collider>().enabled, Is.False);
        });
        #endregion

        #region GoatsClimbTheCliff - 산양: 안 알리고 바로 절벽으로 올라 저마다 다른 자리에 섬. 위에서도 보이고 플레이어는 겨눌 수 있지만 모험가는 상대하지 않음
        [Test]
        public void GoatsClimbTheCliff() => WithHideouts(() =>
        {
            // 절벽 앞의 산양 떼
            (Vector3 mouth, Vector3 open) = Mouth(HideoutKind.Cliff);
            _person.transform.position = mouth + open * 8f;
            List<EnemyController> goats = Enumerable.Range(0, 5).Select(i => Spawn(Prefabs + "Goat", Data + "Goat", mouth + open * 0.5f, 1)).ToList();
            RunUntil(goats[0], "알리고 달아나기 · 들어가기", Notice + Frame);
            Run(4f);
            Assert.That(Doings(), Is.All.EqualTo("알리고 달아나기 · 숨어 있기"));
            Assert.That(goats.Select(goat => goat.transform.position).Distinct().Count(), Is.EqualTo(5));
            Assert.That(goats.All(goat => Mathf.Abs(goat.transform.position.y - GroundHeight - 5.1f) < 0.01f), Is.True);
            Assert.That(goats.All(goat => goat.transform.Find("Visual").gameObject.activeSelf), Is.True);
            Assert.That(_field.Nearest(FieldTeam.Enemy, _person.transform.position, 100f), Is.Null);
            Assert.That(_field.AimTarget(new Ray(_person.AimPoint, goats[0].Unit.AimPoint - _person.AimPoint), 100f, 0.5f), Is.EqualTo(goats[0].Unit));
        });
        #endregion

        #region BeastsAllocateNothingPerFrame - 표범·변이 짐승·초식 동물이 다 같이 돌아도 새로 할당하는 메모리가 없음 (화면·바위로 시선을 보고, 주문을 쓰고 떨어뜨림. 처음 한 바퀴는 준비로 뺌)
        [Test]
        public void BeastsAllocateNothingPerFrame() => WithHideouts(() =>
        {
            // 화면과 바위
            AddEye().transform.position = High + Vector3.up;
            AddRock(High + new Vector3(4f, 0f, 6f));
            AddPerson(High + Vector3.back * 4f);
            // 보이는 표범, 바위 뒤의 표범, 등 뒤의 표범, 붙은 변이 짐승과 먼 변이 짐승
            SpawnLeopard(Vector3.forward * 10f);
            SpawnLeopard(new Vector3(8f, 0f, 12f));
            SpawnLeopard(Vector3.back * 8f);
            SpawnMutant(Vector3.right * 1.2f);
            // 먼 변이 짐승
            EnemyController far = Spawn(Prefabs + "Mutant", Data + "Mutant", High + Vector3.forward * 45f, 2);
            Spawn(Prefabs + "Deer", Data + "Deer", High + Vector3.left * 10f, 3);
            Spawn(Prefabs + "Deer", Data + "Deer", High + Vector3.left * 11f, 3);
            foreach ((string prey, HideoutKind kind) in new[] { ("Rabbit", HideoutKind.Burrow), ("Goat", HideoutKind.Cliff), ("Beaver", HideoutKind.Pond) })
            {
                // 입구, 입구에서 트인 쪽
                (Vector3 mouth, Vector3 open) = Mouth(kind);
                Spawn(Prefabs + prey, Data + prey, mouth + open * 0.5f, 10 + (int)kind).Wake(_person);
            }
            _casting = true;
            _field.ReportSpellLanded(far.transform.position + Vector3.right * 20f, SpellElement.None);
            Run(14f);
            Assert.That(() =>
            {
                _field.ReportSpellLanded(far.transform.position + Vector3.right * 20f, SpellElement.None);
                Run(14f);
            }, Is.Not.AllocatingGCMemory());
        });
        #endregion

        #region WithHideouts - 시험용 평지의 길찾기 자료와 굴·절벽·연못을 놓은 채로 돌림 (숨는 곳은 현장 규칙에 등록)
        /// <param name="test">돌릴 것</param>
        void WithHideouts(System.Action test) => OnTestGround(() =>
        {
            // 평지 프리팹에서 떼어 놓은 숨는 곳들
            GameObject hideouts = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/TestGround.prefab").transform.Find("Hideouts").gameObject, High, Quaternion.identity);
            _extras.Add(hideouts);
            foreach (HideoutView hideout in hideouts.GetComponentsInChildren<HideoutView>()) _field.RegisterHideout(hideout);
            Physics.SyncTransforms();
            test();
        });
        #endregion

        #region Mouth - 그 종류의 숨는 곳의 입구 자리와, 거기서 평지 가운데(트인 쪽)로 가는 방향
        /// <param name="kind">숨는 곳의 종류</param>
        (Vector3 mouth, Vector3 open) Mouth(HideoutKind kind)
        {
            // 입구 자리
            Vector3 mouth = _field.NearestHideout(kind, High).Mouth.position;
            return (mouth, Vector3.ProjectOnPlane(High - mouth, Vector3.up).normalized);
        }
        #endregion
    }
}
