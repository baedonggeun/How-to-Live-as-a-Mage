#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;

namespace Mage
{
    /// <summary>의뢰 캡슐(전초기지 쪽) 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 소탕을 끝냈는지 읽고 바꾸기, 잡을 무리가 없는 의뢰 읽기, 게시판과 상관없이 의뢰 받기·비우기, 그 주 게시판 다시 붙이기, 마감날 바꾸기 (목표 갱신은 전초기지 상태 디버그 진입점이 함. 자기 의뢰 데이터와 받은 목록만 씀)</summary>
    public sealed partial class QuestService
    {
        /// <summary>받은 의뢰의 소탕을 끝냈는지 (의뢰가 없으면 false)</summary>
        public bool DebugCleared => _data.Current != null && _data.Cleared;

        #region DebugEmpty - 잡을 무리가 섬에 하나도 안 사는 의뢰 (없으면 -)
        /// <param name="quests">의뢰 전부</param>
        public string DebugEmpty(IReadOnlyList<QuestSO> quests)
        {
            // 그런 의뢰 이름
            string empty = string.Join(", ", quests.Where(quest => quest != null && IsEmpty(quest)).Select(quest => quest.name));
            return empty.Length > 0 ? empty : "-";
        }
        #endregion

        #region DebugSetCleared - 받은 의뢰의 소탕을 끝냄·되돌림 (의뢰가 없으면 안 함)
        /// <param name="cleared">끝냈는지</param>
        public void DebugSetCleared(bool cleared)
        {
            if (_data.Current != null) _data.Cleared = cleared;
        }
        #endregion

        #region DebugTake - 게시판·바꾸기 검사 없이 그 의뢰를 받음 (게시판에 있으면 뺌, 받던 의뢰는 그냥 놓음. 마감날은 오늘부터, 끝냄을 비움)
        /// <param name="quest">받을 의뢰</param>
        /// <param name="day">오늘</param>
        public void DebugTake(QuestSO quest, int day)
        {
            if (quest == null) return;
            _data.Board.RemoveAll(post => post.Quest == quest);
            _data.Held = new QuestPostEntry(quest, LastDayFrom(quest, day));
            _data.Cleared = false;
        }
        #endregion

        #region DebugDrop - 받은 의뢰를 비움 (끝낸 수로 안 셈, 게시판에 안 돌려놓음)
        public void DebugDrop() => Clear();
        #endregion

        #region DebugRepost - 그 주 게시판을 다시 붙임 (받은 의뢰는 그대로)
        /// <param name="week">지금 주</param>
        /// <param name="day">오늘</param>
        /// <param name="quests">의뢰 전부</param>
        /// <param name="keepFirst">첫 의뢰를 계속 붙여 둘지 (첫 출발 전)</param>
        public void DebugRepost(int week, int day, IReadOnlyList<QuestSO> quests, bool keepFirst)
        {
            _data.Board.Clear();
            _data.BoardWeek = week - 1;
            RefreshBoard(week, day, quests, keepFirst);
        }
        #endregion

        #region DebugSetLastDay - 받은 의뢰의 마감날을 바꿈 (의뢰가 없으면 false)
        /// <param name="day">새 마감날</param>
        public bool DebugSetLastDay(int day)
        {
            if (_data.Held == null) return false;
            _data.Held = new QuestPostEntry(_data.Held.Quest, day);
            return true;
        }
        #endregion
    }
}
#endif
