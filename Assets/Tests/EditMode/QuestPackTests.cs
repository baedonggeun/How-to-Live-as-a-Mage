using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>의뢰와 무리 시험: 잡을 무리가 하나도 안 사는 의뢰는 게시판에 안 붙고, 받은 의뢰는 그 자리에 하나도 안 남으면 끝나는지</summary>
    public sealed class QuestPackTests
    {
        /// <summary>자리마다 사는 수</summary>
        readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

        /// <summary>시험용 의뢰</summary>
        QuestSO _quest;

        /// <summary>의뢰 판 데이터</summary>
        QuestEntry _data;

        #region SetUp - 두 무리를 잡는 의뢰 (둘 다 셋씩 삶)
        [SetUp]
        public void SetUp()
        {
            _counts.Clear();
            _counts["a"] = 3;
            _counts["b"] = 3;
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

        #region EmptyPacksKeepQuestOffBoard - 두 자리가 다 비었으면 안 붙고, 하나라도 다시 살면 붙음
        [Test]
        public void EmptyPacksKeepQuestOffBoard()
        {
            _counts["a"] = _counts["b"] = 0;
            Assert.That(Posted(7), Is.False);
            _counts["b"] = 1;
            Assert.That(Posted(8), Is.True);
        }
        #endregion

        #region EmptyPacksTakeQuestDown - 두 자리가 다 비면 붙어 있던 의뢰를 내림
        [Test]
        public void EmptyPacksTakeQuestDown()
        {
            Assert.That(Posted(1), Is.True);
            _counts["a"] = _counts["b"] = 0;
            Assert.That(Posted(2), Is.False);
        }
        #endregion

        #region HeldQuestEndsWhenNoneIsLeft - 받은 의뢰: 하나라도 남으면 안 끝나고, 하나도 안 남으면 한 번 끝나고 알림. 지도 목표는 남은 자리의 가운데
        [Test]
        public void HeldQuestEndsWhenNoneIsLeft()
        {
            Assert.That(Posted(1), Is.True);
            Assert.That(Hub().Take(_quest, 1), Is.True);
            Assert.That(_data.Wants("a") && _data.Wants("b") && !_data.Wants("c"), Is.True);
            // 숲 쪽 의뢰 캡슐과 끝났다고 알린 수
            FieldQuestService field = Field();
            int cleared = 0;
            field.Cleared += _ => cleared++;
            Assert.That(field.TargetCenter(), Is.EqualTo(new Vector3(5f, 0f, 0f)));
            _counts["a"] = 0;
            field.Check();
            Assert.That(field.IsCleared, Is.False);
            Assert.That(field.TargetCenter(), Is.EqualTo(new Vector3(10f, 0f, 0f)));
            _counts["b"] = 0;
            field.Check();
            field.Check();
            Assert.That(field.IsCleared, Is.True);
            Assert.That(cleared, Is.EqualTo(1));
            Assert.That(_data.Wants("a"), Is.False);
        }
        #endregion

        #region EmptyQuestIsSettledOnEntry - 들어왔는데 잡을 것이 하나도 없으면 알림 없이 끝난 것으로 침 (끝낼 수 없는 의뢰를 들고 있지 않게)
        [Test]
        public void EmptyQuestIsSettledOnEntry()
        {
            Assert.That(Posted(1) && Hub().Take(_quest, 1), Is.True);
            FieldQuestService field = Field();
            field.SettleIfEmpty();
            Assert.That(field.IsCleared, Is.False);
            _counts["a"] = _counts["b"] = 0;
            field.Cleared += _ => Assert.Fail("알리면 안 됨");
            field.SettleIfEmpty();
            Assert.That(field.IsCleared, Is.True);
        }
        #endregion

        #region Posted - 그날 게시판에 이 의뢰가 붙는지
        /// <param name="day">오늘</param>
        bool Posted(int day)
        {
            QuestService hub = Hub();
            hub.RefreshBoard(1, day, new[] { _quest }, true);
            return hub.Board.Length == 1;
        }
        #endregion

        #region Hub - 전초기지 쪽 의뢰 캡슐
        QuestService Hub() => new(_data, id => _counts[id]);
        #endregion

        #region Field - 숲 쪽 의뢰 캡슐 (a는 원점, b는 동쪽 10m)
        FieldQuestService Field() => new(_data, id => _counts[id], id => id == "a" ? Vector3.zero : new Vector3(10f, 0f, 0f));
        #endregion
    }
}
