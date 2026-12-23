using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>날씨 확인: 추첨 확률(맑음이 가장 많음), 같은 날엔 다시 안 뽑고 다음 날엔 뽑음, 비에 불은 약해지고 전기는 둘레의 적에게 번짐, 안개에 알아채는 거리가 짧아져 진짜 적이 늦게 알아챔</summary>
    public sealed class WeatherServiceTests
    {
        /// <summary>피해 비교 허용 오차</summary>
        const float Tolerance = 0.001f;

        /// <summary>시험 몸 최대 체력</summary>
        const float MaxHp = 100f;

        /// <summary>테스트가 만든 오브젝트 (끝나면 지움)</summary>
        readonly List<GameObject> _made = new();

        #region TearDown - 만든 오브젝트를 지움
        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made) Object.DestroyImmediate(go);
            _made.Clear();
        }
        #endregion

        #region DrawPicksByChance - 뽑은 값의 자리로 날씨를 고름: 비 20%, 안개 20%, 나머지 맑음
        /// <param name="roll">뽑은 값 (0~1)</param>
        /// <param name="expected">날씨</param>
        [TestCase(0f, Weather.Rain)]
        [TestCase(0.19f, Weather.Rain)]
        [TestCase(0.21f, Weather.Fog)]
        [TestCase(0.39f, Weather.Fog)]
        [TestCase(0.41f, Weather.Clear)]
        [TestCase(1f, Weather.Clear)]
        public void DrawPicksByChance(float roll, Weather expected) =>
            Assert.That(WeatherPool.Draw(roll), Is.EqualTo(expected));
        #endregion

        #region SameDayKeepsWeather - 같은 날 다시 나가도 그 날씨, 새 서비스(씬을 다시 들어옴)도 같은 날씨
        [Test]
        public void SameDayKeepsWeather([Values] Weather weather)
        {
            // 3일째에 이미 뽑은 날씨
            var data = new WeatherEntry { Day = 3, Now = weather };
            for (int i = 0; i < 20; i++) new WeatherService(data).Refresh(3);
            Assert.That(data.Now, Is.EqualTo(weather));
            Assert.That(data.Day, Is.EqualTo(3));
        }
        #endregion

        #region NewDayDrawsAgain - 날마다 다시 뽑아 세 날씨가 다 나오고 맑은 날이 가장 많음
        [Test]
        public void NewDayDrawsAgain()
        {
            // 원래 무작위 상태 (끝나면 되돌림)
            Random.State state = Random.state;
            Random.InitState(1);
            // 날씨 데이터와 날씨마다 나온 날 수
            var data = new WeatherEntry();
            var service = new WeatherService(data);
            var days = new Dictionary<Weather, int> { { Weather.Clear, 0 }, { Weather.Rain, 0 }, { Weather.Fog, 0 } };
            for (int day = 1; day <= 200; day++)
            {
                service.Refresh(day);
                Assert.That(data.Day, Is.EqualTo(day));
                days[service.Now]++;
            }
            Random.state = state;
            Assert.That(days[Weather.Rain], Is.GreaterThan(0));
            Assert.That(days[Weather.Fog], Is.GreaterThan(0));
            Assert.That(days[Weather.Clear], Is.GreaterThan(days[Weather.Rain] + days[Weather.Fog]));
        }
        #endregion

        #region RainWeakensOnlyFire - 비에 불이 든 주문만 0.75배 (섞인 원소도), 다른 날씨엔 그대로
        [Test]
        public void RainWeakensOnlyFire()
        {
            Assert.That(WeatherCalculator.PowerScale(Weather.Rain, SpellElement.Fire), Is.EqualTo(0.75f));
            Assert.That(WeatherCalculator.PowerScale(Weather.Rain, SpellElement.Fire | SpellElement.Air), Is.EqualTo(0.75f));
            Assert.That(WeatherCalculator.PowerScale(Weather.Rain, SpellElement.Water), Is.EqualTo(1f));
            Assert.That(WeatherCalculator.PowerScale(Weather.Clear, SpellElement.Fire), Is.EqualTo(1f));
            Assert.That(WeatherCalculator.PowerScale(Weather.Fog, SpellElement.Fire), Is.EqualTo(1f));
        }
        #endregion

        #region FogShortensNotice - 안개에서만 적이 알아채는 거리가 짧아짐
        [Test]
        public void FogShortensNotice()
        {
            Assert.That(WeatherCalculator.NoticeScale(Weather.Fog), Is.LessThan(1f).And.GreaterThan(0f));
            Assert.That(WeatherCalculator.NoticeScale(Weather.Clear), Is.EqualTo(1f));
            Assert.That(WeatherCalculator.NoticeScale(Weather.Rain), Is.EqualTo(1f));
        }
        #endregion

        #region EnemyNoticesLateInFog - 진짜 고블린: 맑으면 알아채는 거리의 0.75배에서 알아채고, 안개면 못 알아채다가 0.4배까지 가야 알아챔
        /// <param name="weather">날씨</param>
        /// <param name="away">사람까지 거리 (알아채는 거리의 몇 배)</param>
        /// <param name="notices">알아채야 하는지</param>
        [TestCase(Weather.Clear, 0.75f, true)]
        [TestCase(Weather.Rain, 0.75f, true)]
        [TestCase(Weather.Fog, 0.75f, false)]
        [TestCase(Weather.Fog, 0.4f, true)]
        public void EnemyNoticesLateInFog(Weather weather, float away, bool notices)
        {
            // 고블린 데이터
            MonsterSO goblin = AssetDatabase.LoadAssetAtPath<MonsterSO>("Assets/Data/Monsters/Goblin.asset");
            // 고블린 앞에 선 사람
            FieldUnitController person = Unit(FieldTeam.Party, Vector3.forward * (goblin.AggroRange * away));
            // 그 날씨의 현장
            var service = new FieldService(person) { WeatherNow = () => weather };
            // 원점에 놓은 고블린
            EnemyController enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyController>("Assets/Prefabs/World/Enemy.prefab"));
            _made.Add(enemy.gameObject);
            enemy.Init(goblin, service, string.Empty, 1);
            // 둘레를 살피는 간격(0.2초)보다 긴 한 프레임
            enemy.DebugTick(0.3f);
            Assert.That(enemy.Target == person, Is.EqualTo(notices));
        }
        #endregion

        #region ShockSpreadsInRain - 비 오는 날 전기에 맞은 적 둘레의 적이 절반 피해를 한 번 받음. 번진 적에게서 또 번지지 않고, 우리 편·먼 적은 그대로
        [Test]
        public void ShockSpreadsInRain()
        {
            // 마법사와 맞은 적 둘, 두 적 모두에 가까운 적, 가까운 적에게만 가까운 적
            FieldUnitController mage = Unit(FieldTeam.Party, new Vector3(0f, 0f, 1f));
            FieldUnitController hitA = Unit(FieldTeam.Enemy, Vector3.zero);
            FieldUnitController hitB = Unit(FieldTeam.Enemy, new Vector3(2f, 0f, 0f));
            FieldUnitController near = Unit(FieldTeam.Enemy, new Vector3(4f, 0f, 0f));
            FieldUnitController far = Unit(FieldTeam.Enemy, new Vector3(8f, 0f, 0f));
            // 비 오는 현장
            var service = new FieldService(mage) { WeatherNow = () => Weather.Rain };
            foreach (FieldUnitController enemy in new[] { hitA, hitB, near, far }) service.Register(enemy);
            // 번진 몸
            var spread = new List<FieldUnitController>();
            service.ShockSpread += spread.Add;
            service.SpreadShock(new List<FieldUnitController> { hitA, hitB }, 20f, SpellElement.Electric, mage);
            Assert.That(spread, Is.EqualTo(new[] { near }));
            Assert.That(near.Hp, Is.EqualTo(MaxHp - 10f).Within(Tolerance));
            foreach (FieldUnitController other in new[] { mage, hitA, hitB, far }) Assert.That(other.Hp, Is.EqualTo(MaxHp));
        }
        #endregion

        #region ShockStaysWithoutRain - 맑은 날의 전기, 비 오는 날의 다른 원소는 안 번짐
        /// <param name="weather">날씨</param>
        /// <param name="element">주문 원소</param>
        [TestCase(Weather.Clear, SpellElement.Electric)]
        [TestCase(Weather.Fog, SpellElement.Electric)]
        [TestCase(Weather.Rain, SpellElement.Fire)]
        [TestCase(Weather.Rain, SpellElement.None)]
        public void ShockStaysWithoutRain(Weather weather, SpellElement element)
        {
            // 마법사, 맞은 적, 바로 옆 적
            FieldUnitController mage = Unit(FieldTeam.Party, Vector3.back);
            FieldUnitController hit = Unit(FieldTeam.Enemy, Vector3.zero);
            FieldUnitController near = Unit(FieldTeam.Enemy, Vector3.right);
            var service = new FieldService(mage) { WeatherNow = () => weather };
            service.Register(hit);
            service.Register(near);
            service.SpreadShock(new List<FieldUnitController> { hit }, 20f, element, mage);
            Assert.That(near.Hp, Is.EqualTo(MaxHp));
        }
        #endregion

        #region ShockBoltSpreadsFromTheHitEnemy - 비 오는 날 전기 탄이 적 하나에 맞으면 옆의 적은 절반 피해. 화살처럼 주문이 아닌 탄은 안 번짐
        /// <param name="isSpell">주문 탄인지</param>
        /// <param name="nearHp">옆의 적에게 남을 체력</param>
        [TestCase(true, 90f)]
        [TestCase(false, 100f)]
        public void ShockBoltSpreadsFromTheHitEnemy(bool isSpell, float nearHp)
        {
            // 마법사, 맞을 적, 옆의 적
            FieldUnitController mage = Unit(FieldTeam.Party, Vector3.back * 5f);
            FieldUnitController hit = Unit(FieldTeam.Enemy, Vector3.zero);
            FieldUnitController near = Unit(FieldTeam.Enemy, Vector3.right * 3f);
            var service = new FieldService(mage) { WeatherNow = () => Weather.Rain };
            service.Register(hit);
            service.Register(near);
            // 폭발 범위 없는 탄
            var go = new GameObject("Shot");
            _made.Add(go);
            SpellProjectileController shot = go.AddComponent<SpellProjectileController>();
            shot.Launch(Vector3.forward, 0f, 0f, 20f, 0f, 0f, FieldTeam.Enemy, mage, service, Color.white, element: isSpell ? SpellElement.Electric : null);
            shot.HitNow(hit);
            Assert.That(hit.Hp, Is.EqualTo(MaxHp - 20f).Within(Tolerance));
            Assert.That(near.Hp, Is.EqualTo(nearHp).Within(Tolerance));
        }
        #endregion

        #region Unit - 시험 몸을 만듦 (체력 가득)
        /// <param name="team">편</param>
        /// <param name="position">자리</param>
        FieldUnitController Unit(FieldTeam team, Vector3 position)
        {
            // 몸 오브젝트
            var go = new GameObject("Unit");
            _made.Add(go);
            go.transform.position = position;
            FieldUnitController unit = go.AddComponent<FieldUnitController>();
            // 인스펙터 값 (편)
            var serialized = new SerializedObject(unit);
            serialized.FindProperty("_team").enumValueIndex = (int)team;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            unit.Init(MaxHp);
            return unit;
        }
        #endregion
    }
}
