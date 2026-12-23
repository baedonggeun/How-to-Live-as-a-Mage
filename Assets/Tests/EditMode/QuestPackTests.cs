using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>의뢰와 무리 시험: 잡을 무리가 하나도 안 남은 의뢰는 다시 생기는 날까지 게시판에 안 붙는지</summary>
    public sealed class QuestPackTests
    {
        /// <summary>시험용 의뢰</summary>
        QuestSO _quest;

        /// <summary>의뢰 판 데이터</summary>
        QuestEntry _data;

        #region SetUp - 두 무리를 잡는 의뢰
        [SetUp]
        public void SetUp()
        {
            _data = new QuestEntry();
            _quest = ScriptableObject.CreateInstance<QuestSO>();
            // 인스펙터 칸
            var fields = new SerializedObject(_quest);
            SerializedProperty packs = fields.FindProperty("_packs");
            packs.arraySize = 2;
            packs.GetArrayElementAtIndex(0).stringValue = "a";
            packs.GetArrayElementAtIndex(1).stringValue = "b";
            fields.ApplyModifiedPropertiesWithoutUndo();
        }
        #endregion

        #region TearDown - 의뢰를 지움
        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_quest);
        #endregion

        #region Posted - 그날 게시판에 이 의뢰가 붙는지
        /// <param name="day">오늘</param>
        bool Posted(int day)
        {
            // 전초기지 쪽 의뢰 캡슐
            var service = new QuestService(_data);
            service.RefreshBoard(1, day, new[] { _quest }, true);
            return service.Board.Length == 1;
        }
        #endregion

        #region EmptyPacksKeepQuestOffBoard - 무리가 다 비었으면 하나라도 다시 생기는 날까지 안 붙음
        [Test]
        public void EmptyPacksKeepQuestOffBoard()
        {
            new FieldQuestService(_data).SetWiped(new Dictionary<string, int> { ["a"] = 8, ["b"] = 9 });
            Assert.That(Posted(7), Is.False);
            Assert.That(Posted(8), Is.True);
        }
        #endregion

        #region OnePackLeftPostsQuest - 무리가 하나라도 남았으면 붙음
        [Test]
        public void OnePackLeftPostsQuest()
        {
            new FieldQuestService(_data).SetWiped(new Dictionary<string, int> { ["a"] = 8 });
            Assert.That(Posted(2), Is.True);
        }
        #endregion

        #region EmptyPacksTakeQuestDown - 무리가 다 비면 붙어 있던 의뢰를 내림
        [Test]
        public void EmptyPacksTakeQuestDown()
        {
            Assert.That(Posted(1), Is.True);
            new FieldQuestService(_data).SetWiped(new Dictionary<string, int> { ["a"] = 8, ["b"] = 9 });
            Assert.That(Posted(2), Is.False);
        }
        #endregion
    }
}
