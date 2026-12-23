using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>층과 높이 확인: 층은 던전 안·바깥·시험용 평지로만 갈리고 (벼랑 위와 아래는 같은 층), 거리에는 사람 키를 넘는 높이 차이가 들어감</summary>
    public sealed class FieldLevelTests
    {
        /// <summary>비교 허용 오차</summary>
        const float Tolerance = 0.001f;

        /// <summary>시험이 만든 것 (끝나면 지움)</summary>
        readonly List<GameObject> _made = new();

        #region TearDown - 만든 것을 지움
        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made) Object.DestroyImmediate(go);
            _made.Clear();
        }
        #endregion

        #region LevelsSplitByPlace - 두 높이가 같은 층인지
        /// <param name="a">한 곳의 높이 (m)</param>
        /// <param name="b">다른 곳의 높이 (m)</param>
        /// <param name="same">같은 층인지</param>
        [TestCase(0f, 60f, true)]
        [TestCase(-16f, 471f, true)]
        [TestCase(0f, -60f, false)]
        [TestCase(-60f, -55f, true)]
        [TestCase(471f, 1000f, false)]
        public void LevelsSplitByPlace(float a, float b, bool same) =>
            Assert.That(FieldService.SameLevel(Vector3.up * a, Vector3.up * b), Is.EqualTo(same));
        #endregion

        #region OnlyGroundIsOutside - 바깥은 땅 위뿐 (던전과 시험용 평지는 아님)
        /// <param name="height">높이 (m)</param>
        /// <param name="outside">바깥인지</param>
        [TestCase(22f, true)]
        [TestCase(-60f, false)]
        [TestCase(1000f, false)]
        public void OnlyGroundIsOutside(float height, bool outside) =>
            Assert.That(FieldService.IsOutside(Vector3.up * height), Is.EqualTo(outside));
        #endregion

        #region DistanceCountsTallGaps - 사람 키(2m)까지의 높이 차이는 안 세고, 넘는 만큼만 셈
        /// <param name="height">높이 차이 (m)</param>
        /// <param name="distance">평면으로 3m 떨어진 두 곳의 거리 (m)</param>
        [TestCase(0f, 3f)]
        [TestCase(2f, 3f)]
        [TestCase(-6f, 5f)]
        public void DistanceCountsTallGaps(float height, float distance) =>
            Assert.That(FieldService.Distance(Vector3.zero, new Vector3(3f, height, 0f)), Is.EqualTo(distance).Within(Tolerance));
        #endregion

        #region CliffKeepsBodiesApart - 12m 벼랑 위의 몸은 바로 아래에서 10m 안에 안 걸리고, 턱 위(1.5m)의 몸은 걸림. 평면으로는 둘 다 1m
        [Test]
        public void CliffKeepsBodiesApart()
        {
            // 아래에 선 사람, 벼랑 위와 턱 위의 적
            var field = new FieldService(Body("Person", Vector3.zero));
            FieldUnitController high = Body("High", new Vector3(1f, 12.5f, 0f));
            FieldUnitController ledge = Body("Ledge", new Vector3(1f, 1.5f, 0f));
            field.Register(high);
            field.Register(ledge);
            // 둘레에서 찾은 몸 (모두 적이 아니라 파티 편이라 사람도 들어감)
            var found = new List<FieldUnitController>();
            field.FindInRadius(FieldTeam.Party, Vector3.zero, 5f, found);
            Assert.That(found, Has.Member(ledge));
            Assert.That(found, Has.No.Member(high));
        }
        #endregion

        #region Body - 살아 있는 몸 하나를 놓음 (파티 편)
        /// <param name="name">이름</param>
        /// <param name="at">자리</param>
        FieldUnitController Body(string name, Vector3 at)
        {
            // 놓은 몸
            FieldUnitController body = new GameObject(name).AddComponent<FieldUnitController>();
            _made.Add(body.gameObject);
            body.transform.position = at;
            body.Init(100f);
            return body;
        }
        #endregion
    }
}
