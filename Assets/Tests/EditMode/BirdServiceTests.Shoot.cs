using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    // 새 쏘기: 곧게 날아가는 주문은 겨눈 새를 따라가서 앉은 새도 날고 있는 새도 맞히고, 넓게 터지는 주문은 앉은 떼에서 몇 마리만 떨어뜨림
    public sealed partial class BirdServiceTests
    {
        /// <summary>탄과 새를 같이 돌리는 간격 (초), 탄을 지켜보는 시간 (초)</summary>
        const float ShotStep = 0.02f;
        const float ShotSeconds = 2f;

        /// <summary>마법사의 눈높이 (m)</summary>
        const float EyeHeight = 1.6f;

        /// <summary>까마귀가 이만큼 가까이 지날 때 쏨 (m), 그때를 기다리는 시간 (초)</summary>
        const float CloseCrow = 22f;
        const float CrowPatience = 15f;

        /// <summary>앉는 자리 둘레에 깐 걸을 수 있는 땅의 한 변 (m)</summary>
        const float GroundSize = 40f;

        /// <summary>탄을 한 걸음 나아가게 하는 것 (Play에서는 Update가 부름)</summary>
        static readonly MethodInfo StepShot = typeof(SpellProjectileController).GetMethod("Step", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>탄이 맞거나 사라졌는지</summary>
        static readonly FieldInfo ShotDone = typeof(SpellProjectileController).GetField("_done", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>앉는 자리 둘레에 깐 걸을 수 있는 땅 (깐 시험만)</summary>
        NavMeshDataInstance _ground;

        #region ArrowHitsSittingBird - 놀라는 거리 밖에서 앉은 새를 곧은 주문으로 쏘면 탄이 앞 땅에 안 걸리고 그 새가 떨어짐. 나머지는 날아감
        /// <param name="bird">새</param>
        /// <param name="count">앉는 수</param>
        /// <param name="distance">쏘는 거리 (m)</param>
        [TestCase("Quail", 10, 16f)]
        [TestCase("Quail", 10, 26f)]
        [TestCase("Seagull", 5, 16f)]
        [TestCase("Pheasant", 3, 16f)]
        [TestCase("Crane", 4, 24f)]
        public void ArrowHitsSittingBird(string bird, int count, float distance)
        {
            LayGround();
            Open(60f, Spot(bird, count));
            Walk(distance);
            Assert.That(Shoot("MagicArrow", Nearest(bird)), Is.True);
            Assert.That(Birds(bird), Has.Count.EqualTo(count - 1));
            Wait(1f);
            Assert.That(Birds(bird).Count(IsSeated), Is.Zero);
        }
        #endregion

        #region ArrowHitsRisingBird - 다가가서 날아오른 떼에 곧은 주문을 쏘면 겨눈 한 마리만 떨어짐
        /// <param name="bird">새</param>
        /// <param name="count">앉는 수</param>
        /// <param name="distance">다가간 거리 (m)</param>
        [TestCase("Quail", 10, 11f)]
        [TestCase("Seagull", 5, 11f)]
        [TestCase("Pheasant", 3, 7f)]
        [TestCase("Crane", 4, 18f)]
        public void ArrowHitsRisingBird(string bird, int count, float distance)
        {
            Open(60f, Spot(bird, count));
            Walk(distance);
            Wait(0.5f);
            Assert.That(Shoot("MagicArrow", Nearest(bird)), Is.True);
            Assert.That(Birds(bird), Has.Count.EqualTo(count - 1));
        }
        #endregion

        #region ArrowHitsCirclingCrow - 까마귀가 흩어지기 전(26m)에 머리 위로 지나가는 것을 곧은 주문으로 떨어뜨림
        /// <param name="crows">맴도는 수</param>
        [TestCase(3)]
        [TestCase(6)]
        [TestCase(9)]
        public void ArrowHitsCirclingCrow(int crows)
        {
            OpenCrows(100f, new CarrionSpec(At, crows));
            Walk(26f);
            Wait(1f);
            for (float time = 0f; time < CrowPatience && Vector3.Distance(Nearest("Crow").transform.position, _person.transform.position) > CloseCrow; time += Beat) Wait(Beat);
            Assert.That(Shoot("MagicArrow", Nearest("Crow")), Is.True);
            Assert.That(Birds("Crow"), Has.Count.EqualTo(crows - 1));
        }
        #endregion

        #region ArrowsHitEveningBats - 저녁에 동굴 앞을 도는 박쥐를 밑에서 곧은 주문으로 하나씩 떨어뜨림
        [Test]
        public void ArrowsHitEveningBats()
        {
            _part = DayPart.Evening;
            OpenBats(60f, 14);
            _birds.BatDowned += _ => _bats--;
            Move(-16f);
            Wait(12f);
            for (int left = 13; left >= 9; left--)
            {
                Assert.That(Shoot("MagicArrow", Nearest("Bat")), Is.True, $"남은 {left}");
                Assert.That(Birds("Bat"), Has.Count.EqualTo(left));
                Wait(1f);
            }
        }
        #endregion

        #region AreaSpellTakesSome - 넓게 터지는 주문(파이어볼)이 앉은 떼에 맞으면 몇 마리만 떨어지고 나머지는 날아감. 바짝 앉는 메추라기가 가장 많이 떨어짐
        /// <param name="bird">새</param>
        /// <param name="count">앉는 수</param>
        /// <param name="least">적어도 떨어지는 수</param>
        /// <param name="most">많아야 떨어지는 수</param>
        [TestCase("Quail", 10, 3, 6)]
        [TestCase("Seagull", 5, 2, 3)]
        [TestCase("Pheasant", 3, 1, 2)]
        [TestCase("Crane", 4, 1, 2)]
        public void AreaSpellTakesSome(string bird, int count, int least, int most)
        {
            LayGround();
            Open(60f, Spot(bird, count));
            Walk(22f);
            // 가운데에 앉은 새
            Assert.That(Shoot("Fireball", Birds(bird).OrderBy(one => HerdCalculator.FlatDistance(one.transform.position, At)).First()), Is.True);
            Assert.That(count - Birds(bird).Count, Is.InRange(least, most));
            Wait(1f);
            Assert.That(Birds(bird).Count(IsSeated), Is.Zero);
        }
        #endregion

        #region LayGround - 앉는 자리 둘레에 걸을 수 있는 땅을 깖 (없으면 새가 다 가운데에 겹쳐 앉음)
        void LayGround()
        {
            // 윗면이 0m인 판
            var plate = new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(GroundSize, 1f, GroundSize), transform = Matrix4x4.Translate(At + Vector3.down * 0.5f) };
            _ground = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), new List<NavMeshBuildSource> { plate }, new Bounds(At, Vector3.one * GroundSize), Vector3.zero, Quaternion.identity));
        }
        #endregion

        #region Nearest - 마법사에게 가장 가까운 산 새
        /// <param name="bird">새 데이터 이름</param>
        BirdController Nearest(string bird) => Birds(bird).OrderBy(one => Vector3.Distance(one.transform.position, _person.transform.position)).First();
        #endregion

        #region Shoot - 그 새를 화면 가운데에 두고 주문을 씀. 탄이 맞거나 사라질 때까지 새와 같이 돌림. 그 새가 떨어졌으면 true
        /// <param name="spell">주문 데이터 이름</param>
        /// <param name="bird">겨눌 새</param>
        bool Shoot(string spell, BirdController bird)
        {
            // 그 새를 보는 눈
            Transform eye = Make("Eye").transform;
            eye.position = _person.transform.position + Vector3.up * EyeHeight;
            eye.rotation = Quaternion.LookRotation(bird.Unit.AimPoint - eye.position);
            var effects = new SpellEffectService(AssetDatabase.LoadAssetAtPath<SpellProjectileController>("Assets/Prefabs/World/SpellProjectile.prefab"),
                AssetDatabase.LoadAssetAtPath<SpellFieldController>("Assets/Prefabs/World/SpellField.prefab"), eye, _person, _field);
            SpellSO data = AssetDatabase.LoadAssetAtPath<SpellSO>($"Assets/Data/Spells/{spell}.asset");
            effects.Apply(FieldCastSpec.FromSpell(data, string.Empty, data.Runes.Count), new FieldAimSpec(null, null));
            // 나간 탄
            SpellProjectileController shot = Object.FindAnyObjectByType<SpellProjectileController>();
            for (float time = 0f; time < ShotSeconds && !(bool)ShotDone.GetValue(shot); time += ShotStep)
            {
                _birds.Step(_person.transform.position, ShotStep);
                Physics.SyncTransforms();
                StepShot.Invoke(shot, new object[] { ShotStep });
            }
            Object.DestroyImmediate(shot.gameObject);
            return !bird.Unit.IsAlive;
        }
        #endregion
    }
}
