using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>룬 목록 → 효과 규칙 확인 (실제 룬·주문 데이터 Assets/Data로): 주문마다 하는 일·날아가는 법·만든 것, 날아가는 법 표 10칸, 원소 룬만 혼자 던짐, 규칙이 없는 조합은 효과 없음, 모든 주문에 규칙이 있음</summary>
    public sealed class SpellEffectCalculatorTests
    {
        /// <summary>id로 찾는 룬 (Assets/Data/Runes)</summary>
        Dictionary<string, RuneSO> _runes;

        #region LoadRunes - 룬 데이터를 id로 모음
        [OneTimeSetUp]
        public void LoadRunes() => _runes = LoadAll<RuneSO>("Assets/Data/Runes").ToDictionary(rune => rune.Id, StringComparer.Ordinal);
        #endregion

        #region SpellHasItsEffect - 주문 룬(+로 이음)마다 하는 일·날아가는 법·만든 것
        /// <param name="runes">룬 id (+로 이음)</param>
        /// <param name="work">하는 일</param>
        /// <param name="flight">날아가는 법</param>
        /// <param name="matter">만든 것</param>
        [TestCase("air+density", SpellWork.Hit, SpellFlight.Throw, SpellMatter.PressedGas, TestName = "air_bolt")]
        [TestCase("velocity+annihilate+target", SpellWork.Hit, SpellFlight.OnTarget, SpellMatter.None, TestName = "bind")]
        [TestCase("electric+area", SpellWork.Hit, SpellFlight.InArea, SpellMatter.Plain, TestName = "discharge")]
        [TestCase("fire+density+velocity+target+sphere", SpellWork.Hit, SpellFlight.Homing, SpellMatter.PressedGas, TestName = "fireball")]
        [TestCase("fire+velocity", SpellWork.Hit, SpellFlight.Straight, SpellMatter.Plain, TestName = "flame_bolt")]
        [TestCase("fire+line+velocity", SpellWork.Hit, SpellFlight.Straight, SpellMatter.Plain, TestName = "flame_lance")]
        [TestCase("fire+velocity+spread", SpellWork.Hit, SpellFlight.Straight, SpellMatter.Plain, TestName = "flame_spray")]
        [TestCase("temperature+decrease+area", SpellWork.Hit, SpellFlight.InArea, SpellMatter.None, TestName = "frost")]
        [TestCase("mana+self+increase", SpellWork.ManaRecovery, SpellFlight.AroundSelf, SpellMatter.Mana, TestName = "greater_mana_recovery")]
        [TestCase("water+temperature+decrease", SpellWork.Hit, SpellFlight.Throw, SpellMatter.Ice, TestName = "ice_chunk")]
        [TestCase("electric+line+target", SpellWork.Hit, SpellFlight.OnTarget, SpellMatter.Plain, TestName = "lightning_stream")]
        [TestCase("mana+velocity", SpellWork.Hit, SpellFlight.Straight, SpellMatter.Mana, TestName = "mana_bolt")]
        [TestCase("mana+self", SpellWork.ManaRecovery, SpellFlight.AroundSelf, SpellMatter.Mana, TestName = "mana_recovery")]
        [TestCase("mana+square+self", SpellWork.Shield, SpellFlight.AroundSelf, SpellMatter.Mana, TestName = "mana_shield")]
        [TestCase("earth+water+area", SpellWork.Hit, SpellFlight.InArea, SpellMatter.Mud, TestName = "mud_swamp")]
        [TestCase("field+velocity+decrease+self", SpellWork.Shield, SpellFlight.AroundSelf, SpellMatter.None, TestName = "shield")]
        [TestCase("electric+velocity", SpellWork.Hit, SpellFlight.Straight, SpellMatter.Plain, TestName = "shock_bolt")]
        [TestCase("earth+density+target", SpellWork.Guard, SpellFlight.OnTarget, SpellMatter.Stone, TestName = "stone_skin")]
        [TestCase("earth+density", SpellWork.Hit, SpellFlight.Throw, SpellMatter.Stone, TestName = "stone_sling")]
        [TestCase("water+velocity", SpellWork.Hit, SpellFlight.Straight, SpellMatter.Water, TestName = "water_bolt")]
        [TestCase("mana+target", SpellWork.Enhance, SpellFlight.OnTarget, SpellMatter.Mana, TestName = "weapon_enhance")]
        [TestCase("air+density+rotation", SpellWork.Hit, SpellFlight.Throw, SpellMatter.PressedGas, TestName = "whirl_blade")]
        [TestCase("air+density+line", SpellWork.Hit, SpellFlight.Throw, SpellMatter.PressedGas, TestName = "wind_blade")]
        [TestCase("self+coordinate+transfer", SpellWork.Teleport, SpellFlight.AtPoint, SpellMatter.None, TestName = "teleport")]
        [TestCase("mana+velocity+line", SpellWork.Hit, SpellFlight.Straight, SpellMatter.Mana, TestName = "magic_arrow")]
        [TestCase("mana+self+increase+duration", SpellWork.SustainedManaRecovery, SpellFlight.AroundSelf, SpellMatter.Mana, TestName = "sustained_mana_recovery")]
        [TestCase("fire+field+area+duration", SpellWork.Field, SpellFlight.InArea, SpellMatter.Plain, TestName = "flame_barrier")]
        public void SpellHasItsEffect(string runes, SpellWork work, SpellFlight flight, SpellMatter matter)
        {
            // 정한 효과
            SpellEffectSpec effect = Of(runes);
            Assert.That((effect.Work, effect.Flight, effect.Matter), Is.EqualTo((work, flight, matter)));
            Assert.That(effect.Spreads, Is.EqualTo(runes.Contains("spread", StringComparison.Ordinal)));
        }
        #endregion

        #region FlightTable - 날아가는 법 표 10칸: 대상 룬 × 속도 룬 (불로 시험, 다 적을 맞힘)
        /// <param name="runes">룬 id (+로 이음)</param>
        /// <param name="flight">날아가는 법</param>
        [TestCase("fire", SpellFlight.Throw)]
        [TestCase("fire+velocity", SpellFlight.Straight)]
        [TestCase("fire+coordinate", SpellFlight.AtPoint)]
        [TestCase("fire+coordinate+velocity", SpellFlight.Lob)]
        [TestCase("fire+target", SpellFlight.OnTarget)]
        [TestCase("fire+target+velocity", SpellFlight.Homing)]
        [TestCase("fire+area", SpellFlight.InArea)]
        [TestCase("fire+area+velocity", SpellFlight.HomingEach)]
        [TestCase("fire+self", SpellFlight.AroundSelf)]
        [TestCase("fire+self+velocity", SpellFlight.Spray)]
        public void FlightTable(string runes, SpellFlight flight)
        {
            // 정한 효과
            SpellEffectSpec effect = Of(runes);
            Assert.That((effect.Work, effect.Flight), Is.EqualTo((SpellWork.Hit, flight)));
        }
        #endregion

        #region ElementKeepsEveryElementRune - 원소는 든 원소 룬을 다 가짐 (섞은 원소), 원소 룬이 없으면 None
        [Test]
        public void ElementKeepsEveryElementRune()
        {
            Assert.That(Of("fire+density+velocity+target+sphere").Element, Is.EqualTo(SpellElement.Fire));
            Assert.That(Of("earth+water+area").Element, Is.EqualTo(SpellElement.Earth | SpellElement.Water));
            Assert.That(Of("temperature+decrease+area").Element, Is.EqualTo(SpellElement.None));
        }
        #endregion

        #region OnlyElementsAreThrownAlone - 룬 하나: 원소 10개는 던지고 피해가 있음, 나머지는 효과 없음·수치 0
        [Test]
        public void OnlyElementsAreThrownAlone()
        {
            foreach (RuneSO rune in _runes.Values)
            {
                // 이 룬 하나의 효과
                SpellEffectSpec effect = SpellEffectCalculator.Of(new[] { rune });
                // 원소 룬인지
                bool element = rune.Category == RuneCategory.Element;
                Assert.That(effect.Work, Is.EqualTo(element ? SpellWork.Hit : SpellWork.None), rune.Id);
                Assert.That(rune.SoloPower > 0f, Is.EqualTo(element), rune.Id);
                if (element) Assert.That(effect.Flight, Is.EqualTo(SpellFlight.Throw), rune.Id);
            }
            Assert.That(_runes.Values.Count(rune => rune.Category == RuneCategory.Element), Is.EqualTo(10));
        }
        #endregion

        #region ComboWithoutRuleDoesNothing - 아직 규칙이 없는 조합은 하는 일 없음 (다룰 것 없음·전이·물리량 없는 소멸과 감소·지속 말고 시간·대상 둘·생명을 대상에·앞으로 쏘지 않는 확산·모양이 다른 내 마나·필드 없는 지속)
        /// <param name="runes">룬 id (+로 이음)</param>
        [TestCase("temperature+line")]
        [TestCase("target")]
        [TestCase("fire+transfer+target")]
        [TestCase("fire+annihilate+target")]
        [TestCase("fire+decrease+area")]
        [TestCase("fire+delay+area")]
        [TestCase("fire+target+coordinate")]
        [TestCase("life+target")]
        [TestCase("fire+spread+area")]
        [TestCase("mana+self+circle")]
        [TestCase("fire+velocity+duration")]
        public void ComboWithoutRuleDoesNothing(string runes) => Assert.That(Of(runes).Work, Is.EqualTo(SpellWork.None));
        #endregion

        #region EverySpellAssetHasRule - 주문 데이터마다 규칙이 있음 (새 주문은 룬 목록·이름·수치만 넣으면 됨. 두루마리는 빼고)
        [Test]
        public void EverySpellAssetHasRule()
        {
            foreach (SpellSO spell in LoadAll<SpellSO>("Assets/Data/Spells"))
                if (spell.Kind == SpellKind.Combat) Assert.That(SpellEffectCalculator.Of(spell.Runes).Work, Is.Not.EqualTo(SpellWork.None), spell.Id);
        }
        #endregion

        #region BadInputThrows - 룬 목록이 없거나 모르는 룬 id면 예외
        [Test]
        public void BadInputThrows()
        {
            Assert.Throws<ArgumentNullException>(() => SpellEffectCalculator.Of(null));
            // id가 빈 룬
            RuneSO unknown = ScriptableObject.CreateInstance<RuneSO>();
            Assert.Throws<ArgumentException>(() => SpellEffectCalculator.Of(new[] { unknown }));
            Object.DestroyImmediate(unknown);
        }
        #endregion

        #region Of - 룬 id를 +로 이은 글로 효과를 정함
        /// <param name="runes">룬 id (+로 이음)</param>
        SpellEffectSpec Of(string runes) => SpellEffectCalculator.Of(runes.Split('+').Select(id => _runes[id]).ToList());
        #endregion

        #region LoadAll - 폴더 안 그 종류 데이터 전부
        /// <param name="folder">폴더 경로</param>
        static IEnumerable<T> LoadAll<T>(string folder) where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder }).Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)));
        #endregion
    }
}
