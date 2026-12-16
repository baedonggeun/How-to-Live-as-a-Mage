using UnityEngine.Localization.Tables;

namespace Mage
{
    // 목표 알림: 임무 일지 캡슐의 지금 목표를 토스트로 알림 (목표를 정하는 규칙은 씬마다 달라 자식 상태가 함)
    public abstract partial class PlayStateBase
    {
        /// <summary>목표가 바뀌었을 때 토스트 키 ({0} 목표 이름, Menu 테이블)</summary>
        const string ObjectiveUpdatedKey = "menu.journal.updated";

        /// <summary>메뉴 창 문구 테이블</summary>
        static readonly TableReference MenuTable = "Menu";

        #region NotifyObjective - 지금 목표가 있으면 "임무 일지 갱신: 이름" 토스트
        protected void NotifyObjective()
        {
            // 지금 목표 (임무 일지 캡슐)
            ObjectiveSO objective = _journal.Current;
            if (objective == null) return;
            UIManager.Instance.ShowToast(MenuTable, ObjectiveUpdatedKey, objective.Title.GetLocalizedString());
        }
        #endregion
    }
}
