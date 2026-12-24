using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>받은 의뢰를 지금 보고하면 어떻게 되는지 (접수원 보고·게시판 받은 의뢰 줄·목표)</summary>
    public enum QuestReport
    {
        /// <summary>받은 의뢰가 없음</summary>
        None,

        /// <summary>아직 소탕 중이고 마감 전 (보고해도 의뢰는 남음)</summary>
        InProgress,

        /// <summary>소탕을 끝냈고 마감 전 (보고하면 보상)</summary>
        Success,

        /// <summary>마감날이 지남 (끝냈어도 보고하면 실패, 의뢰는 사라짐)</summary>
        Failed,
    }

    /// <summary>의뢰 캡슐의 전초기지 쪽 (MonoBehaviour 아님. HubState가 만들고 이음): 의뢰 판 데이터와 사는 자리마다 몇 마리인지 묻는 함수를 받아 게시판을 오늘에 맞추기(새 주면 새 의뢰를 붙이고, 마감날이 지났거나 잡을 무리가 섬에 하나도 안 사는 의뢰만 내림. 첫 의뢰는 첫 출발 전까지 늘 붙어 있음), 게시판 의뢰 받기·바꾸기(받은 의뢰가 소탕 중이고 마감 전일 때. 놓은 의뢰는 마감날 그대로 게시판으로), 접수원 보고(보고한 날이 마감날 뒤면 실패, 끝냈으면 정산)를 맡음. 마감날은 게시판에 붙을 때 정함. 목록은 복사본으로만 내줌</summary>
    public sealed partial class QuestService
    {
        /// <summary>첫 주 뒤 주마다 게시판에 새로 붙는 의뢰 수 (임시)</summary>
        public const int WeeklyCount = 2;

        /// <summary>새 주에 게시판을 채우는 한도 (마감 전이라 남아 있는 의뢰 포함. 창에 받은 의뢰 하나와 이만큼 들어감)</summary>
        const int BoardMax = 3;

        /// <summary>의뢰 판 데이터</summary>
        readonly QuestEntry _data;

        /// <summary>사는 자리 id로 지금 몇 마리인지 묻는 함수</summary>
        readonly Func<string, int> _countAt;

        /// <summary>받은 의뢰가 있는지</summary>
        public bool HasQuest => _data.Held != null;

        /// <summary>보고해서 끝낸 의뢰가 하나라도 있는지</summary>
        public bool HasCompletedAny => _data.CompletedCount > 0;

        /// <summary>받은 의뢰의 원정 기간 (일, 첫 출발 식량 계산. 의뢰가 없으면 0)</summary>
        public int NeededDays => _data.Held != null ? _data.Held.Quest.Days : 0;

        /// <summary>받은 의뢰 (없으면 null. 임무 일지 의뢰 줄)</summary>
        public QuestSO Current => _data.Current;

        /// <summary>받은 의뢰와 마감날 (없으면 null. 게시판 받은 의뢰 칸)</summary>
        public QuestPostEntry Held => _data.Held;

        /// <summary>받은 의뢰의 마감날 (없으면 0. 임무 일지 남은 날)</summary>
        public int LastDay => _data.LastDay;

        /// <summary>게시판에 붙은 의뢰 (받은 의뢰는 빠짐. 복사본)</summary>
        public QuestPostEntry[] Board => _data.Board.ToArray();

        #region QuestService - 의뢰 판 데이터와 사는 자리마다 몇 마리인지 묻는 함수를 받음
        /// <param name="data">의뢰 판 데이터</param>
        /// <param name="countAt">사는 자리 id로 지금 몇 마리인지 묻는 함수</param>
        public QuestService(QuestEntry data, Func<string, int> countAt)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _countAt = countAt ?? throw new ArgumentNullException(nameof(countAt));
        }
        #endregion

        #region IsWanted - 받아서 아직 못 끝낸 의뢰가 그 자리의 무리를 잡으라는지 (그런 무리는 저절로 줄지 않음)
        /// <param name="id">사는 자리 id</param>
        public bool IsWanted(string id) => _data.Wants(id);
        #endregion

        #region RefreshBoard - 게시판을 오늘에 맞춤 (기지에 들어올 때·잠 깰 때·게시판을 열 때): 마감날이 지났거나 잡을 무리가 섬에 하나도 안 사는 의뢰를 내림 (마감 전이면 주가 바뀌어도 걸려 있음). 첫 출발 전이면 첫 의뢰(의뢰 목록 첫 칸)가 늘 붙어 있게 하고, 둘째 주부터 새 주면 나머지에서 WeeklyCount개를 무작위로 붙임 (게시판에 BoardMax개까지). 새 주면 true (여러 주가 지나도 한 번)
        /// <param name="week">지금 주</param>
        /// <param name="day">오늘 (새로 붙는 의뢰의 마감날을 여기서부터 셈)</param>
        /// <param name="quests">의뢰 전부 (DataManager 순서, 첫 칸이 첫 의뢰)</param>
        /// <param name="keepFirst">첫 출발 전인지 (첫 의뢰를 계속 붙여 둠. 마감이 지났으면 새 마감날로. 안 그러면 첫 출발을 못 할 수 있어서)</param>
        public bool RefreshBoard(int week, int day, IReadOnlyList<QuestSO> quests, bool keepFirst)
        {
            if (quests == null) throw new ArgumentNullException(nameof(quests));
            _data.Board.RemoveAll(post => day > post.LastDay || IsEmpty(post.Quest));
            if (keepFirst && quests.Count > 0 && CanPost(quests[0])) Post(quests[0], day);
            if (_data.BoardWeek >= week) return false;
            _data.BoardWeek = week;
            if (week <= 1) return true;
            // 뽑을 수 있는 의뢰 (첫 의뢰 뒤 전부)
            var pool = new List<QuestSO>();
            for (int i = 1; i < quests.Count; i++)
                if (CanPost(quests[i])) pool.Add(quests[i]);
            // 뽑을 수
            int count = Mathf.Min(WeeklyCount, BoardMax - _data.Board.Count, pool.Count);
            for (int i = 0; i < count; i++)
            {
                // 이번에 붙일 자리 (i 뒤에서 무작위로 골라 i와 바꿈)
                int pick = UnityEngine.Random.Range(i, pool.Count);
                (pool[i], pool[pick]) = (pool[pick], pool[i]);
                Post(pool[i], day);
            }
            return true;
        }
        #endregion

        #region CanPost - 게시판에 새로 붙일 수 있는 의뢰인지 (빈 칸·받은 의뢰·이미 붙은 의뢰·잡을 무리가 섬에 하나도 안 사는 의뢰는 아님)
        /// <param name="quest">의뢰</param>
        bool CanPost(QuestSO quest) => quest != null && quest != _data.Current && !IsEmpty(quest) && !_data.Board.Exists(post => post.Quest == quest);
        #endregion

        #region Post - 의뢰를 게시판에 붙임: 마감날은 오늘부터 의뢰 기간만큼 (기간 3일이면 오늘·내일·모레)
        /// <param name="quest">붙일 의뢰</param>
        /// <param name="day">오늘</param>
        void Post(QuestSO quest, int day) => _data.Board.Add(new QuestPostEntry(quest, LastDayFrom(quest, day)));
        #endregion

        #region LastDayFrom - 그날 붙은 의뢰의 마감날
        /// <param name="quest">의뢰</param>
        /// <param name="day">붙은 날</param>
        static int LastDayFrom(QuestSO quest, int day) => day + quest.PeriodDays - 1;
        #endregion

        #region IsEmpty - 의뢰에 적힌 자리에 하나도 안 사는지 (잡을 무리가 없는 의뢰면 아님)
        /// <param name="quest">의뢰</param>
        bool IsEmpty(QuestSO quest) => quest.Packs.Length > 0 && Array.TrueForAll(quest.Packs, pack => _countAt(pack) == 0);
        #endregion

        #region Status - 받은 의뢰를 그날 보고하면 어떻게 되는지 (판 데이터는 안 바꿈)
        /// <param name="day">오늘</param>
        public QuestReport Status(int day)
        {
            if (_data.Held == null) return QuestReport.None;
            if (day > _data.Held.LastDay) return QuestReport.Failed;
            return _data.Cleared ? QuestReport.Success : QuestReport.InProgress;
        }
        #endregion

        #region DaysLeft - 받은 의뢰의 남은 기간 (오늘도 셈. 마감날이 지났거나 의뢰가 없으면 0)
        /// <param name="day">오늘</param>
        public int DaysLeft(int day) => _data.Held != null ? Mathf.Max(0, _data.Held.LastDay - day + 1) : 0;
        #endregion

        #region CanTake - 게시판 의뢰를 받을 수 있는지: 받은 의뢰가 없거나, 소탕 중이고 마감 전 (그러면 바꿈. 끝냈거나 지났으면 보고 먼저)
        /// <param name="day">오늘</param>
        public bool CanTake(int day) => Status(day) is QuestReport.None or QuestReport.InProgress;
        #endregion

        #region Take - 게시판 의뢰를 받음 (받을 수 있고 게시판에 있을 때, 마감날 그대로). 받은 의뢰가 있으면 게시판으로 돌려놓고 바꿈. 목표 끝냄을 비움. 받았으면 true
        /// <param name="quest">받을 의뢰 (게시판에 붙은 것)</param>
        /// <param name="day">오늘</param>
        public bool Take(QuestSO quest, int day)
        {
            if (quest == null) throw new ArgumentNullException(nameof(quest));
            // 게시판에 붙은 자리
            int index = _data.Board.FindIndex(post => post.Quest == quest);
            if (!CanTake(day) || index < 0) return false;
            // 받을 의뢰와 마감날
            QuestPostEntry taken = _data.Board[index];
            _data.Board.RemoveAt(index);
            if (_data.Held != null) _data.Board.Add(_data.Held);
            _data.Held = taken;
            _data.Cleared = false;
            return true;
        }
        #endregion

        #region Report - 접수원 보고 (보고한 날 기준): 마감날이 지났으면 의뢰를 비우고 Failed, 소탕을 끝냈으면 끝낸 수를 세고 비우고 Success, 소탕 중이면 그대로 InProgress, 받은 의뢰가 없으면 None. quest는 보고한 의뢰 (없으면 null)
        /// <param name="day">오늘</param>
        /// <param name="quest">보고한 의뢰</param>
        public QuestReport Report(int day, out QuestSO quest)
        {
            quest = _data.Current;
            // 보고 결과
            QuestReport result = Status(day);
            if (result == QuestReport.Success) _data.CompletedCount++;
            if (result is QuestReport.Success or QuestReport.Failed) Clear();
            return result;
        }
        #endregion

        #region Clear - 받은 의뢰를 비움 (끝냄도. 게시판엔 안 돌려놓음)
        void Clear()
        {
            _data.Held = null;
            _data.Cleared = false;
        }
        #endregion
    }
}
