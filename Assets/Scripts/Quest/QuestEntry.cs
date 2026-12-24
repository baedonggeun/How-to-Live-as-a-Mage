using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>의뢰 판 데이터 (RunEntry가 씬을 넘어 들고 다님). 의뢰 캡슐(숲: FieldQuestService, 전초기지: 게시판·보고·정문)만 만짐</summary>
    public sealed class QuestEntry
    {
        /// <summary>지금 받은 의뢰와 마감날. 받기 전·보고한 뒤엔 null</summary>
        public QuestPostEntry Held { get; set; }

        /// <summary>받은 의뢰의 목표를 숲에서 끝냈는지 (소탕 대상을 다 쓰러뜨림). 길드 접수원에게 보고하면 정산</summary>
        public bool Cleared { get; set; }

        /// <summary>게시판에 붙은 의뢰 (받은 의뢰는 빠지고, 바꾸면 놓은 의뢰가 마감날 그대로 돌아옴)</summary>
        public List<QuestPostEntry> Board { get; } = new();

        /// <summary>게시판에 새 의뢰를 붙인 마지막 주 (0이면 아직 안 붙임)</summary>
        public int BoardWeek { get; set; }

        /// <summary>보고해서 끝낸 의뢰 수 (실패는 안 셈)</summary>
        public int CompletedCount { get; set; }

        /// <summary>받은 의뢰 (없으면 null)</summary>
        public QuestSO Current => Held?.Quest;

        /// <summary>받은 의뢰의 마감날 (없으면 0)</summary>
        public int LastDay => Held != null ? Held.LastDay : 0;

        #region Wants - 받아서 아직 못 끝낸 의뢰가 그 자리의 무리를 잡으라는지
        /// <param name="id">사는 자리 id</param>
        public bool Wants(string id) => Held != null && !Cleared && Array.IndexOf(Held.Quest.Packs, id) >= 0;
        #endregion
    }
}
