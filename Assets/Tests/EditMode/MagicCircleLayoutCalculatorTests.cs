using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>마법진 배치 확인: 룬 그림 읽기(y 뒤집기·획 나누기), 룬 주문은 가운데 크게, 다중 룬 마법은 핵심·확장 띠, 결합 룬 재료는 맞붙은 원, 원소가 둘이면 같은 카테고리 안을 거꾸로, 시험 마법은 룬 그림이 자기 틀 안·서로 안 닿음, 장식 (룬 그림·차례·띠 자리는 Assets/Data/Runes와 같음)</summary>
    public sealed class MagicCircleLayoutCalculatorTests
    {
        /// <summary>좌표 비교 허용 오차 (마법진 단위)</summary>
        const float Tolerance = 0.01f;

        /// <summary>장식 획 수 (룬 그림 없이): 원 셋 + 마름모 23 + 톱니 안 원·톱니·톱니 바깥 원·맨 바깥 원 + 보석 8개 × 원 둘</summary>
        const int BareDecorationCount = 3 + 23 + 4 + 16;

        /// <summary>테스트가 만든 룬 (끝나면 지움)</summary>
        readonly List<RuneSO> _made = new();

        /// <summary>마나 룬</summary>
        RuneSO _mana;

        /// <summary>흙 룬</summary>
        RuneSO _earth;

        /// <summary>물 룬</summary>
        RuneSO _water;

        /// <summary>불 룬</summary>
        RuneSO _fire;

        /// <summary>속도 룬</summary>
        RuneSO _velocity;

        /// <summary>밀도 룬</summary>
        RuneSO _density;

        /// <summary>원 룬</summary>
        RuneSO _circle;

        /// <summary>구 룬 (원 + 밀도)</summary>
        RuneSO _sphere;

        /// <summary>필드 룬 (좌표 + 확산)</summary>
        RuneSO _field;

        /// <summary>자신 룬</summary>
        RuneSO _self;

        /// <summary>특정 물체 룬</summary>
        RuneSO _target;

        /// <summary>감소 룬</summary>
        RuneSO _decrease;

        #region SetUp - 시험 마법에 드는 룬을 만듦
        [SetUp]
        public void SetUp()
        {
            _mana = MakeRune("mana", RuneCategory.Element, 1, 0, 13, "M-.65,-.9L0,.9L.65,-.9M-.4,-.2L.4,-.2");
            _earth = MakeRune("earth", RuneCategory.Element, 2, 1, 3, "M0,.8L.85,-.65L-.85,-.65ZM-.9,.05L.9,.05");
            _water = MakeRune("water", RuneCategory.Element, 2, 2, 21, "M-.2,.9L-.2,-.9L.3,-.5M-.2,-.45L.3,-.05");
            _fire = MakeRune("fire", RuneCategory.Element, 2, 4, 16, "M-.7,-.85L0,0L-.7,.85M0,-.9L0,.9M.7,-.85L0,0L.7,.85");
            _velocity = MakeRune("velocity", RuneCategory.Physics, 1, 10, 10, "M-.35,.9L-.35,-.9L.35,-.45L-.35,0L.4,.9");
            _density = MakeRune("density", RuneCategory.Physics, 2, 11, 8, "M-.3,-.9L-.3,.9M-.3,-.45L.35,0L-.3,.45");
            _circle = MakeRune("circle", RuneCategory.Shape, 2, 17, 2, "M0,-.85L.85,0L0,.85L-.85,0Z");
            _sphere = MakeRune("sphere", RuneCategory.Shape, 3, 19, -1, string.Empty, _circle, _density);
            // 필드 재료 (좌표, 확산)
            RuneSO coordinate = MakeRune("coordinate", RuneCategory.Target, 2, 21, 17, "M-.75,-.85L0,.45L.75,-.85M-.5,.8L.5,.8");
            RuneSO spread = MakeRune("spread", RuneCategory.Operation, 3, 29, 12, "M-.45,-.5L-.95,0L-.45,.5M-.95,0L.95,0M.45,-.5L.95,0L.45,.5");
            _field = MakeRune("field", RuneCategory.Shape, 4, 20, -1, string.Empty, coordinate, spread);
            _self = MakeRune("self", RuneCategory.Target, 1, 22, 6, "M-.45,.9L-.45,-.9L.45,.25M.45,.9L.45,-.9L-.45,.25");
            _target = MakeRune("target", RuneCategory.Target, 2, 23, 0, "M0,.9L0,-.9M-.5,-.35L0,-.9L.5,-.35");
            _decrease = MakeRune("decrease", RuneCategory.Operation, 2, 27, 14, "M-.9,-.67L0,.23L.9,-.67M-.9,-.23L0,.67L.9,-.23");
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

        #region ParseGlyphFlipsYAndSplitsStrokes - 흙 그림: Z로 닫은 세모와 가로선 둘, y는 위가 +
        [Test]
        public void ParseGlyphFlipsYAndSplitsStrokes()
        {
            // 읽은 획
            Vector2[][] strokes = MagicCircleLayoutCalculator.ParseGlyph("M0,.8L.85,-.65L-.85,-.65ZM-.9,.05L.9,.05");
            Assert.That(strokes.Length, Is.EqualTo(2));
            Assert.That(strokes[0], Is.EqualTo(new[] { new Vector2(0f, -0.8f), new Vector2(0.85f, 0.65f), new Vector2(-0.85f, 0.65f), new Vector2(0f, -0.8f) }));
            Assert.That(strokes[1], Is.EqualTo(new[] { new Vector2(-0.9f, -0.05f), new Vector2(0.9f, -0.05f) }));
        }
        #endregion

        #region ParseGlyphEmptyHasNoStrokes - 빈 글자는 획 없음
        [Test]
        public void ParseGlyphEmptyHasNoStrokes()
        {
            Assert.That(MagicCircleLayoutCalculator.ParseGlyph(string.Empty), Is.Empty);
            Assert.That(MagicCircleLayoutCalculator.ParseGlyph(null), Is.Empty);
        }
        #endregion

        #region SingleRuneIsLargeInTheCore - 룬 주문은 가운데에 크게 (그림 배율 30 × 1.55 × 0.8, 틀 = 가운데 겹원 43 × 1.55), 바탕은 가운데 겹원 둘뿐
        [Test]
        public void SingleRuneIsLargeInTheCore()
        {
            // 불 룬 주문 배치
            MagicCircleSpec spec = MagicCircleLayoutCalculator.Build(new[] { _fire });
            Assert.That(spec.Slots.Count, Is.EqualTo(1));
            // 하나뿐인 칸
            MagicCircleSlotSpec slot = spec.Slots[0];
            Assert.That(slot.Rune, Is.SameAs(_fire));
            Assert.That(slot.Center.magnitude, Is.LessThan(Tolerance));
            Assert.That(slot.Scale, Is.EqualTo(37.2f).Within(Tolerance));
            Assert.That(slot.FrameInner, Is.EqualTo(0f));
            Assert.That(slot.FrameOuter, Is.EqualTo(66.65f).Within(Tolerance));
            Assert.That(slot.Template.Count, Is.EqualTo(_fire.Strokes.Count));
            Assert.That(spec.Frame.Count, Is.EqualTo(2));
        }
        #endregion

        #region FlameShotPutsFireInTheCoreAndVelocityOnTop - 화염 투사: 순서와 상관없이 불이 가운데, 속도가 맨 위 확장 띠 (틀은 안쪽 원 65 ~ 장식 안쪽 원 142)
        [Test]
        public void FlameShotPutsFireInTheCoreAndVelocityOnTop()
        {
            // 화염 투사 배치 (속도를 먼저 넣음)
            MagicCircleSpec spec = MagicCircleLayoutCalculator.Build(new[] { _velocity, _fire });
            Assert.That(spec.Slots.Count, Is.EqualTo(2));
            Assert.That(spec.Slots[0].Rune, Is.SameAs(_fire));
            Assert.That(spec.Slots[1].Rune, Is.SameAs(_velocity));
            Assert.That(Vector2.Distance(spec.Slots[1].Center, new Vector2(0f, 102f)), Is.LessThan(Tolerance));
            Assert.That(spec.Slots[1].FrameInner, Is.EqualTo(65f));
            Assert.That(spec.Slots[1].FrameOuter, Is.EqualTo(142f));
        }
        #endregion

        #region CombinedRuneMembersTouch - 화염구의 구(원 + 밀도): 재료마다 칸, 재료 원(반지름 20)이 맞붙음, 틀은 자기 원
        [Test]
        public void CombinedRuneMembersTouch()
        {
            // 화염구 배치
            MagicCircleSpec spec = MagicCircleLayoutCalculator.Build(new[] { _fire, _density, _velocity, _target, _sphere });
            Assert.That(spec.Slots.Count, Is.EqualTo(6));
            // 구 재료 칸 (불 → 특정 물체 → 구 차례)
            MagicCircleSlotSpec circle = spec.Slots[2], density = spec.Slots[3];
            Assert.That(circle.Rune, Is.SameAs(_circle));
            Assert.That(density.Rune, Is.SameAs(_density));
            Assert.That(Vector2.Distance(circle.Center, density.Center), Is.EqualTo(40f).Within(Tolerance));
            Assert.That(circle.FrameOuter, Is.EqualTo(20f));
            Assert.That(Vector2.Distance(circle.FrameCenter, circle.Center), Is.LessThan(Tolerance));
        }
        #endregion

        #region TwoElementsReverseInsideTheCategory - 마나 탄에 물을 더하면 원소가 둘이라 높은 단계 먼저: 물이 가운데, 마나가 확장 띠
        [Test]
        public void TwoElementsReverseInsideTheCategory()
        {
            // 물 + 마나 배치
            MagicCircleSpec spec = MagicCircleLayoutCalculator.Build(new[] { _mana, _water });
            Assert.That(spec.Slots[0].Rune, Is.SameAs(_water));
            Assert.That(spec.Slots[1].Rune, Is.SameAs(_mana));
        }
        #endregion

        #region TestSpellGlyphsStayInsideTheirFrames - 시험 마법(화염 투사·화염구·방호막·마나 탄): 모든 칸의 룬 그림이 자기 틀 안
        [Test]
        public void TestSpellGlyphsStayInsideTheirFrames()
        {
            foreach (RuneSO[] runes in TestSpells())
                foreach (MagicCircleSlotSpec slot in MagicCircleLayoutCalculator.Build(runes).Slots)
                    foreach (Vector2[] stroke in slot.Template)
                        foreach (Vector2 point in stroke)
                            Assert.That(slot.IsInside(point, 0f), Is.True, $"{slot.Rune.Id} {point}");
        }
        #endregion

        #region TestSpellGlyphsDoNotTouch - 시험 마법: 서로 다른 칸의 룬 그림 점은 2보다 멂
        [Test]
        public void TestSpellGlyphsDoNotTouch()
        {
            foreach (RuneSO[] runes in TestSpells())
            {
                // 이 마법 칸
                IReadOnlyList<MagicCircleSlotSpec> slots = MagicCircleLayoutCalculator.Build(runes).Slots;
                for (int i = 0; i < slots.Count; i++)
                    for (int j = i + 1; j < slots.Count; j++)
                        Assert.That(MinDistance(slots[i], slots[j]), Is.GreaterThan(2f), $"{slots[i].Rune.Id} - {slots[j].Rune.Id}");
            }
        }
        #endregion

        #region DecorationIsFixedAndAddsBandGlyphs - 장식: 룬 없이 46획, 띠 자리 있는 그림 룬마다 그 그림 획이 더해짐 (결합 룬은 안 들어감), 맨 바깥은 반지름 198
        [Test]
        public void DecorationIsFixedAndAddsBandGlyphs()
        {
            Assert.That(MagicCircleLayoutCalculator.Decoration(null).Count, Is.EqualTo(BareDecorationCount));
            // 불·흙·구가 든 장식
            List<Vector2[]> decoration = MagicCircleLayoutCalculator.Decoration(new[] { _fire, _earth, _sphere });
            Assert.That(decoration.Count, Is.EqualTo(BareDecorationCount + _fire.Strokes.Count + _earth.Strokes.Count));
            // 가장 먼 점 거리
            float farthest = 0f;
            foreach (Vector2[] stroke in decoration)
                foreach (Vector2 point in stroke) farthest = Mathf.Max(farthest, point.magnitude);
            Assert.That(farthest, Is.EqualTo(MagicCircleLayoutCalculator.Radius).Within(Tolerance));
        }
        #endregion

        #region TestSpells - 시험 마법 룬 (화염 투사, 화염구, 방호막, 마나 탄)
        IEnumerable<RuneSO[]> TestSpells()
        {
            yield return new[] { _fire, _velocity };
            yield return new[] { _fire, _density, _velocity, _target, _sphere };
            yield return new[] { _field, _velocity, _decrease, _self };
            yield return new[] { _mana, _velocity };
        }
        #endregion

        #region MinDistance - 두 칸 룬 그림 점 사이 가장 가까운 거리
        /// <param name="a">칸</param>
        /// <param name="b">칸</param>
        static float MinDistance(MagicCircleSlotSpec a, MagicCircleSlotSpec b)
        {
            // 지금까지 가장 가까운 거리
            float best = float.PositiveInfinity;
            foreach (Vector2[] sa in a.Template)
                foreach (Vector2 pa in sa)
                    foreach (Vector2[] sb in b.Template)
                        foreach (Vector2 pb in sb) best = Mathf.Min(best, Vector2.Distance(pa, pb));
            return best;
        }
        #endregion

        #region MakeRune - 룬 SO를 만들어 직렬화 필드를 넣음 (끝나면 지움)
        /// <param name="id">id</param>
        /// <param name="category">카테고리</param>
        /// <param name="tier">단계</param>
        /// <param name="order">룬 그림 차례</param>
        /// <param name="band">장식 띠 자리 (결합 룬은 -1)</param>
        /// <param name="glyph">룬 그림 경로 글자 (결합 룬은 빔)</param>
        /// <param name="materials">결합 재료 (그림 룬은 없음)</param>
        RuneSO MakeRune(string id, RuneCategory category, int tier, int order, int band, string glyph, params RuneSO[] materials)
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
            data.FindProperty("_band").intValue = band;
            data.FindProperty("_glyph").stringValue = glyph;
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