using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>차원문 둘레의 변이한 지역 확인: 재어 둔 모양에서 거리 읽기, 열린 후보의 모양대로 안팎, 모양이 없으면 둥긂, 현장 규칙에 묻기</summary>
    public sealed class MutatedAreaTests
    {
        /// <summary>비교 허용 오차 (m)</summary>
        const float Tolerance = 0.011f;

        /// <summary>시험이 만든 것 (끝나면 지움)</summary>
        readonly List<Object> _made = new();

        #region CleanUp - 만든 것 지우기
        [TearDown]
        public void CleanUp()
        {
            foreach (Object made in _made) Object.DestroyImmediate(made);
            _made.Clear();
        }
        #endregion

        #region DistanceIsReadBetweenCells - 칸 가운데는 적힌 거리 그대로, 칸 사이는 곧게 이은 값, 모양 밖은 무한히 멂
        [Test]
        public void DistanceIsReadBetweenCells()
        {
            // 동쪽으로 1m에 2m, 북쪽으로 1m에 1m씩 멀어지는 모양
            ushort[] cells = Shape((east, north) => Mathf.Abs(east) * 2f + Mathf.Abs(north));
            Assert.That(MutatedAreaCalculator.DistanceAt(cells, 0f, 0f), Is.Zero);
            Assert.That(MutatedAreaCalculator.DistanceAt(cells, 40f, 0f), Is.EqualTo(80f).Within(Tolerance));
            Assert.That(MutatedAreaCalculator.DistanceAt(cells, 41f, 7f), Is.EqualTo(89f).Within(Tolerance));
            Assert.That(MutatedAreaCalculator.DistanceAt(cells, -41f, -7f), Is.EqualTo(89f).Within(Tolerance));
            Assert.That(MutatedAreaCalculator.DistanceAt(cells, -484f, 0f), Is.GreaterThan(600f));
            Assert.That(MutatedAreaCalculator.DistanceAt(cells, -485f, 0f), Is.EqualTo(float.PositiveInfinity));
            Assert.That(MutatedAreaCalculator.DistanceAt(cells, 0f, 484f), Is.EqualTo(float.PositiveInfinity));
        }
        #endregion

        #region AreaFollowsTheOpenedSite - 열린 후보의 모양대로 안팎이 갈리고, 다른 후보를 열면 그 모양으로 바뀜. 높이는 안 봄
        [Test]
        public void AreaFollowsTheOpenedSite()
        {
            // 화산의 첫 후보는 동서로 가파르고, 둘째 후보는 남북으로 가파름
            var shapes = new Texture2DArray(MutatedAreaCalculator.Side, MutatedAreaCalculator.Side, 12, TextureFormat.R16, false, true);
            _made.Add(shapes);
            shapes.SetPixelData(Shape((east, north) => new Vector2(east * 4f, north).magnitude), 0, 3);
            shapes.SetPixelData(Shape((east, north) => new Vector2(east, north * 4f).magnitude), 0, 4);
            MutatedAreaView area = Area(new Vector3(1000f, 50f, -2000f), 100f, 1, shapes);
            Vector3 door = area.transform.position, east = door + new Vector3(60f, 30f, 0f), north = door + new Vector3(0f, -30f, 60f);
            area.Open(0);
            Assert.That(area.Shape, Is.EqualTo(3));
            Assert.That(area.Contains(door), Is.True);
            Assert.That(area.Contains(east), Is.False);
            Assert.That(area.Contains(north), Is.True);
            Assert.That(area.DistanceTo(north), Is.EqualTo(60f).Within(Tolerance));
            area.Open(1);
            Assert.That(area.Contains(east), Is.True);
            Assert.That(area.Contains(north), Is.False);
            Assert.That(area.Contains(door + Vector3.right * 2000f), Is.False);
        }
        #endregion

        #region AreaIsRoundWithoutAShape - 재어 둔 모양이 없으면 (시험용 평지) 크기만큼 둥긂
        [Test]
        public void AreaIsRoundWithoutAShape()
        {
            MutatedAreaView area = Area(Vector3.right * 10f, 14f, 1, null);
            area.Open(2);
            Assert.That(area.DistanceTo(new Vector3(10f, 5f, 13f)), Is.EqualTo(13f).Within(Tolerance));
            Assert.That(area.Contains(new Vector3(10f, 0f, 13.9f)), Is.True);
            Assert.That(area.Contains(new Vector3(24.1f, 0f, 0f)), Is.False);
        }
        #endregion

        #region FieldKnowsEveryArea - 현장 규칙은 등록된 변이한 지역 가운데 하나라도 안이면 안이라고 답하고, 던전 안은 위의 땅과 다른 층이라 아님
        [Test]
        public void FieldKnowsEveryArea()
        {
            // 마법사 몸, 그 몸으로 만든 현장 규칙
            FieldUnitController person = new GameObject("Person").AddComponent<FieldUnitController>();
            _made.Add(person.gameObject);
            var field = new FieldService(person);
            Assert.That(field.InMutatedArea(Vector3.zero), Is.False);
            field.RegisterMutatedArea(null);
            field.RegisterMutatedArea(Area(Vector3.zero, 14f, 0, null));
            field.RegisterMutatedArea(Area(Vector3.right * 100f, 14f, 1, null));
            Assert.That(field.InMutatedArea(Vector3.right * 5f), Is.True);
            Assert.That(field.InMutatedArea(Vector3.right * 105f), Is.True);
            Assert.That(field.InMutatedArea(Vector3.right * 50f), Is.False);
            Assert.That(field.InMutatedArea(Vector3.down * 80f), Is.False);
        }
        #endregion

        #region Area - 변이한 지역 하나를 만듦
        /// <param name="door">문 자리</param>
        /// <param name="size">크기 (m)</param>
        /// <param name="look">어느 차원문 둘레인지</param>
        /// <param name="shapes">재어 둔 모양 (둥글면 null)</param>
        MutatedAreaView Area(Vector3 door, float size, int look, Texture2DArray shapes)
        {
            // 만든 변이한 지역과 그 값
            MutatedAreaView area = new GameObject("MutatedArea").AddComponent<MutatedAreaView>();
            _made.Add(area.gameObject);
            area.transform.position = door;
            var data = new SerializedObject(area);
            data.FindProperty("_size").floatValue = size;
            data.FindProperty("_look").intValue = look;
            data.FindProperty("_shapes").objectReferenceValue = shapes;
            data.ApplyModifiedPropertiesWithoutUndo();
            return area;
        }
        #endregion

        #region Shape - 칸마다 거리를 적은 모양
        /// <param name="distance">문에서 동쪽·북쪽으로 그만큼(m) 떨어진 자리까지의 거리 (m)</param>
        static ushort[] Shape(System.Func<float, float, float> distance) => Enumerable.Range(0, MutatedAreaCalculator.Side * MutatedAreaCalculator.Side)
            .Select(cell => distance((cell % MutatedAreaCalculator.Side - MutatedAreaCalculator.HalfCells) * MutatedAreaCalculator.CellSize, (cell / MutatedAreaCalculator.Side - MutatedAreaCalculator.HalfCells) * MutatedAreaCalculator.CellSize))
            .Select(meters => (ushort)Mathf.Min(ushort.MaxValue, Mathf.RoundToInt(meters / MutatedAreaCalculator.Unit))).ToArray();
        #endregion
    }
}
