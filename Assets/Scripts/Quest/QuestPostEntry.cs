using System;

namespace Mage
{
    /// <summary>게시판에 붙은 의뢰 한 장: 의뢰와 마감날. 마감날은 붙을 때 정해지고, 게시판에 있든 받았든 바꿔 놓든 안 바뀜. 의뢰 캡슐만 만듦</summary>
    public sealed class QuestPostEntry
    {
        /// <summary>의뢰</summary>
        public QuestSO Quest { get; }

        /// <summary>마감날 (이날까지 보고하면 됨. 다음 날부터 보고하면 실패)</summary>
        public int LastDay { get; }

        #region QuestPostEntry - 의뢰와 마감날을 받아 만듦
        /// <param name="quest">의뢰</param>
        /// <param name="lastDay">마감날</param>
        public QuestPostEntry(QuestSO quest, int lastDay)
        {
            Quest = quest != null ? quest : throw new ArgumentNullException(nameof(quest));
            LastDay = lastDay;
        }
        #endregion
    }
}
