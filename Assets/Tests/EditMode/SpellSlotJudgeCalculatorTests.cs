using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>마법진 칸 판정 확인 (불 룬 주문 칸, 그림 배율 37.2, 틀 반지름 66.65): 룬 그림을 그대로 그리면 켜짐, 덜 그리면 그대로, 불은 판정 획 셋이라 X만 그으면 그대로, 틀을 넘으면 지움, 먼 선이면 지움, 획은 가장 가까운 칸으로</summary>
    public sealed class SpellSlotJudgeCalculatorTests
    {
        /// <summary>테스트가 만든 룬 (끝나면 지움)</summary>
        readonly List<RuneSO> _made = new();

        /// <summary>불 룬 (획 셋)</summary>
        RuneSO _fire;

        /// <summary>속도 룬</summary>
        RuneSO _velocity;

        /// <summary>불 룬 주문 칸</summary>
        MagicCircleSlotSpec _slot;

        #region SetUp - 불·속도 룬을 만들고 불 룬 주문 칸을 잡음
        [SetUp]
        public void SetUp()
        {
            _fire = MakeRune("fire", RuneCategory.Element, 2, 4, "M-.7,-.85L0,0L-.7,.85M0,-.9L0,.9M.7,-.85L0,0L.7,.85");
            _velocity = MakeRune("velocity", RuneCategory.Physics, 1, 10, "M-.35,.9L-.35,-.9L.35,-.45L-.35,0L.4,.9");
            _slot = MagicCircleLayoutCalculator.Build(new[] { _fire }).Slots[0];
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

        #region TemplateIsLit - 룬 그림을 그대로 그리면 켜짐
        [Test]
        public void TemplateIsLit() =>
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, _slot.Template), Is.EqualTo(SpellSlotJudge.Lit));
        #endregion

        #region OneStrokeOfThreeIsPending - 불 그림 경로 셋 중 '>' 하나만 그리면 아직 (대각선 둘이 반씩만 덮임, 선은 남음)
        [Test]
        public void OneStrokeOfThreeIsPending() =>
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, new[] { _slot.Template[0] }), Is.EqualTo(SpellSlotJudge.Pending));
        #endregion

        #region NothingIsPending - 선이 없으면 아직
        [Test]
        public void NothingIsPending() =>
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, Array.Empty<Vector2[]>()), Is.EqualTo(SpellSlotJudge.Pending));
        #endregion

        #region FireIsThreeLines - 불 그림은 판정 획이 셋 (가운데에서 꺾인 '>'·'<' 경로를 일직선끼리 이어 대각선 둘 + 세로선)
        [Test]
        public void FireIsThreeLines() =>
            Assert.That(SpellSlotJudgeCalculator.Lines(_slot).Count, Is.EqualTo(3));
        #endregion

        #region XWithoutVerticalIsPending - 불 그림에서 대각선 둘(X)만 그으면 세로선이 안 덮여서 아직
        [Test]
        public void XWithoutVerticalIsPending()
        {
            // 대각선 둘 (가로로도 움직이는 선)
            Vector2[][] x = SpellSlotJudgeCalculator.Lines(_slot).Where(line => Mathf.Abs(line[1].x - line[0].x) > 1f).ToArray();
            Assert.That(x.Length, Is.EqualTo(2));
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, x), Is.EqualTo(SpellSlotJudge.Pending));
        }
        #endregion

        #region StrokeOutsideTheFrameIsCrossed - 룬 그림을 다 그려도 틀(66.65 + 여유 3)을 넘은 선이 있으면 틀 넘음
        [Test]
        public void StrokeOutsideTheFrameIsCrossed()
        {
            // 룬 그림 + 틀 밖까지 그은 선
            var strokes = new List<Vector2[]>(_slot.Template) { new[] { Vector2.zero, new Vector2(0f, 80f) } };
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, strokes), Is.EqualTo(SpellSlotJudge.Crossed));
        }
        #endregion

        #region FarLineIsStray - 틀 안이어도 룬 그림에서 먼(배율 × 0.35 넘게) 가로선이면 남는 선
        [Test]
        public void FarLineIsStray() =>
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, new[] { new[] { new Vector2(-40f, -50f), new Vector2(40f, -50f) } }), Is.EqualTo(SpellSlotJudge.Stray));
        #endregion

        #region NearestPicksTheClosestSlot - 화염 투사(불 가운데, 속도 맨 위): 위쪽 획은 속도 칸, 가운데 획은 불 칸, 빈 획·빈 배치는 -1
        [Test]
        public void NearestPicksTheClosestSlot()
        {
            // 화염 투사 배치
            MagicCircleSpec spec = MagicCircleLayoutCalculator.Build(new[] { _fire, _velocity });
            Assert.That(SpellSlotJudgeCalculator.Nearest(spec, new[] { new Vector2(-5f, 95f), new Vector2(5f, 105f) }), Is.EqualTo(1));
            Assert.That(SpellSlotJudgeCalculator.Nearest(spec, new[] { new Vector2(-5f, 0f), new Vector2(5f, 10f) }), Is.EqualTo(0));
            Assert.That(SpellSlotJudgeCalculator.Nearest(spec, Array.Empty<Vector2>()), Is.EqualTo(-1));
            Assert.That(SpellSlotJudgeCalculator.Nearest(default, new[] { Vector2.zero }), Is.EqualTo(-1));
        }
        #endregion

        #region MakeRune - 그림 룬 SO를 만들어 직렬화 필드를 넣음 (끝나면 지움)
        /// <param name="id">id</param>
        /// <param name="category">카테고리</param>
        /// <param name="tier">단계</param>
        /// <param name="order">룬 그림 차례</param>
        /// <param name="glyph">룬 그림 경로 글자</param>
        RuneSO MakeRune(string id, RuneCategory category, int tier, int order, string glyph)
        {
            // 만든 룬
            var rune = ScriptableObject.CreateInstance<RuneSO>();
            _made.Add(rune);
            // 룬 직렬화 값
            var data = new SerializedObject(rune);
            data.FindProperty("_id").stringValue = id;
            data.FindProperty("_category").intValue = (int)category;
            data.FindProperty("_tier").intValue = tier;
            data.FindProperty("_order").intValue = order;
            data.FindProperty("_glyph").stringValue = glyph;
            data.ApplyModifiedPropertiesWithoutUndo();
            return rune;
        }
        #endregion
    }
}