using UnityEngine;

namespace Mage
{
    /// <summary>임무 일지 탭에 보일 것 (상태가 탭이 열릴 때마다 만들어 넘김): 지금 목표·받은 의뢰·남은 날·마감날이 지났는지</summary>
    public readonly struct JournalSpec
    {
        /// <summary>지금 목표 (없으면 null)</summary>
        public ObjectiveSO Objective { get; }

        /// <summary>받은 의뢰 (없으면 null)</summary>
        public QuestSO Quest { get; }

        /// <summary>마감날이 지났는지 (접수원에게 보고하면 실패)</summary>
        public bool Late { get; }

        /// <summary>의뢰 줄에 보일 남은 날 (오늘도 셈. 마감날이 지났거나 의뢰가 없으면 0)</summary>
        public int Days { get; }

        #region JournalSpec - 목표·의뢰·마감날·오늘로 만듦
        /// <param name="objective">지금 목표 (없으면 null)</param>
        /// <param name="quest">받은 의뢰 (없으면 null)</param>
        /// <param name="lastDay">받은 의뢰의 마감날 (의뢰가 없으면 안 봄)</param>
        /// <param name="today">오늘</param>
        public JournalSpec(ObjectiveSO objective, QuestSO quest, int lastDay, int today)
        {
            Objective = objective;
            Quest = quest;
            Late = quest != null && today > lastDay;
            Days = quest != null ? Mathf.Max(0, lastDay - today + 1) : 0;
        }
        #endregion
    }
}
