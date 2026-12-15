using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>조준 단계 확인: 대상 룬 없음 = 방향, 특정 물체 = 목표, 좌표 = 자리, 범위 = 범위 자리, 둘이면 물체 먼저, 자신뿐이면 조준 없음, 결합 룬 재료 안의 대상 룬은 안 셈 (방호막 = 필드·속도·감소·자신은 바로 나감). 손으로 던지는 탄 = 원소가 있고 대상·속도 룬이 없음</summary>
    public sealed class SpellAimCalculatorTests
    {
        /// <summary>테스트가 만든 룬 (끝나면 지움)</summary>
        readonly List<RuneSO> _made = new();

        /// <summary>불 룬</summary>
        RuneSO _fire;

        /// <summary>속도 룬</summary>
        RuneSO _velocity;

        /// <summary>자신 룬</summary>
        RuneSO _self;

        /// <summary>좌표 룬</summary>
        RuneSO _coordinate;

        /// <summary>특정 물체 룬</summary>
        RuneSO _target;

        /// <summary>범위 룬</summary>
        RuneSO _area;

        /// <summary>필드 룬 (좌표 + 확산 결합)</summary>
        RuneSO _field;

        #region SetUp - 시험에 드는 룬을 만듦 (id·카테고리만)
        [SetUp]
        public void SetUp()
        {
            _fire = MakeRune("fire", RuneCategory.Element);
            _velocity = MakeRune("velocity", RuneCategory.Physics);
            _self = MakeRune("self", RuneCategory.Target);
            _coordinate = MakeRune("coordinate", RuneCategory.Target);
            _target = MakeRune("target", RuneCategory.Target);
            _area = MakeRune("area", RuneCategory.Target);
            // 필드 재료 (확산)
            RuneSO spread = MakeRune("spread", RuneCategory.Operation);
            _field = MakeRune("field", RuneCategory.Shape, _coordinate, spread);
        }
        #endregion

        #region TearDown - 만든 룬을 지움
        [TearDown]
        public void TearDown()
        {
            foreach (RuneSO rune in _made) Object.DestroyImmediate(rune);
            _made.Clear();
        }
        #endregion

        #region NoTargetRuneAimsDirection - 화염탄(불·속도): 방향 조준 하나
        [Test]
        public void NoTargetRuneAimsDirection()
        {
            Assert.That(SpellAimCalculator.Steps(new[] { _fire, _velocity }), Is.EqualTo(new[] { SpellAimStep.Direction }));
        }
        #endregion

        #region SelfOnlyHasNoAim - 대상 룬이 자신뿐: 조준 없음 (바로 나감)
        [Test]
        public void SelfOnlyHasNoAim()
        {
            Assert.That(SpellAimCalculator.Steps(new[] { _fire, _self }), Is.Empty);
        }
        #endregion

        #region CombinedRuneMaterialsAreNotCounted - 방호막(필드·속도·자신): 필드 재료의 좌표는 안 셈, 자신뿐이라 조준 없음
        [Test]
        public void CombinedRuneMaterialsAreNotCounted()
        {
            Assert.That(SpellAimCalculator.Steps(new[] { _field, _velocity, _self }), Is.Empty);
        }
        #endregion

        #region EachTargetRuneHasItsStep - 특정 물체 = 목표, 좌표 = 자리, 범위 = 범위 자리
        [Test]
        public void EachTargetRuneHasItsStep()
        {
            Assert.That(SpellAimCalculator.Steps(new[] { _fire, _target }), Is.EqualTo(new[] { SpellAimStep.Target }));
            Assert.That(SpellAimCalculator.Steps(new[] { _fire, _coordinate }), Is.EqualTo(new[] { SpellAimStep.Point }));
            Assert.That(SpellAimCalculator.Steps(new[] { _fire, _area }), Is.EqualTo(new[] { SpellAimStep.Area }));
        }
        #endregion

        #region ObjectComesFirst - 대상 룬이 둘이면 넣은 순서와 상관없이 물체를 먼저 고르고 자리 (자신은 다른 대상 룬이 있으면 무시)
        [Test]
        public void ObjectComesFirst()
        {
            Assert.That(SpellAimCalculator.Steps(new[] { _coordinate, _fire, _target }), Is.EqualTo(new[] { SpellAimStep.Target, SpellAimStep.Point }));
            Assert.That(SpellAimCalculator.Steps(new[] { _self, _target }), Is.EqualTo(new[] { SpellAimStep.Target }));
        }
        #endregion

        #region ThrownNeedsElementWithoutTargetOrVelocity - 손으로 던지는 탄: 불 룬 주문은 던짐, 속도·대상 룬이 있거나 원소가 없으면 안 던짐 (곧게 날림), 룬 목록이 없으면 예외
        [Test]
        public void ThrownNeedsElementWithoutTargetOrVelocity()
        {
            Assert.That(SpellAimCalculator.IsThrown(new[] { _fire }), Is.True);
            Assert.That(SpellAimCalculator.IsThrown(new[] { _fire, _velocity }), Is.False);
            Assert.That(SpellAimCalculator.IsThrown(new[] { _fire, _target }), Is.False);
            Assert.That(SpellAimCalculator.IsThrown(new[] { _fire, _self }), Is.False);
            Assert.That(SpellAimCalculator.IsThrown(new[] { _velocity }), Is.False);
            Assert.Throws<ArgumentNullException>(() => SpellAimCalculator.IsThrown(null));
        }
        #endregion

        #region NullRunesThrow - 룬 목록이 없으면 예외
        [Test]
        public void NullRunesThrow()
        {
            Assert.Throws<ArgumentNullException>(() => SpellAimCalculator.Steps(null));
        }
        #endregion

        #region MakeRune - 시험용 룬을 만듦 (id·카테고리·결합 재료, 나머지는 기본값)
        /// <param name="id">룬 id</param>
        /// <param name="category">카테고리</param>
        /// <param name="materials">결합 재료 (없으면 낱개 룬)</param>
        RuneSO MakeRune(string id, RuneCategory category, params RuneSO[] materials)
        {
            // 만든 룬
            var rune = ScriptableObject.CreateInstance<RuneSO>();
            _made.Add(rune);
            // 룬 직렬화 값
            var data = new SerializedObject(rune);
            data.FindProperty("_id").stringValue = id;
            data.FindProperty("_category").intValue = (int)category;
            // 결합 재료 목록
            SerializedProperty list = data.FindProperty("_materials");
            list.arraySize = materials.Length;
            for (int i = 0; i < materials.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = materials[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            return rune;
        }
        #endregion
    }
}
