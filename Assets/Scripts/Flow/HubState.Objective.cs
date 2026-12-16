using UnityEngine.Localization.Tables;

namespace Mage
{
    // 목표: 캡슐 상태로 지금 목표를 정해 임무 일지에 넣고 알림, 메뉴 임무 일지 탭에 보일 것
    public sealed partial class HubState
    {
        /// <summary>목표가 바뀌었을 때 토스트 키 ({0} 목표 이름, Menu 테이블)</summary>
        const string ObjectiveUpdatedKey = "menu.journal.updated";

        /// <summary>메뉴 창 문구 테이블</summary>
        static readonly TableReference MenuTable = "Menu";

        #region NotifyObjective - 지금 목표가 있으면 "임무 일지 갱신: 이름" 토스트
        void NotifyObjective()
        {
            // 지금 목표 (임무 일지 캡슐)
            ObjectiveSO objective = _journal.Current;
            if (objective == null) return;
            UIManager.Instance.ShowToast(MenuTable, ObjectiveUpdatedKey, objective.Title.GetLocalizedString());
        }
        #endregion

        #region NextObjective - 캡슐 상태로 지금 목표를 정함: (받은 의뢰를 끝냈거나 기간이 지났으면) 보고 → 방 → (의뢰를 받고 나간 뒤) 그 의뢰의 소탕 → 길드(파티·의뢰) → 정문 → 없음
        ObjectiveSO NextObjective()
        {
            if (_quest.Status(_clock.Day) is QuestReport.Success or QuestReport.Failed) return _view.ReportObjective;
            if (!_inn.HasRoom(_clock.Day)) return _view.FirstObjective;
            if (_quest.HasQuest && _expedition.HasDeparted) return _quest.Current.Objective;
            if (_recruit.MemberCount < RecruitService.MaxMembers || !_quest.HasQuest) return _quest.HasCompletedAny ? null : _view.GuildObjective;
            return _expedition.HasDeparted ? null : _view.DepartObjective;
        }
        #endregion

        #region UpdateObjective - 캡슐 상태로 정한 목표를 임무 일지 캡슐에 넣고, 바뀌었으면 (notify면) 알림. 바뀌었으면 true
        /// <param name="notify">바뀌면 "임무 일지 갱신" 토스트를 띄울지</param>
        bool UpdateObjective(bool notify)
        {
            if (!_journal.Set(NextObjective())) return false;
            if (notify) NotifyObjective();
            return true;
        }
        #endregion

        #region JournalNow - 메뉴 임무 일지 탭에 보일 것: 임무 일지 캡슐의 목표, 의뢰 캡슐의 받은 의뢰·마감날, 오늘 (탭이 열릴 때마다 부름)
        JournalSpec JournalNow() => new(_journal.Current, _quest.Current, _quest.LastDay, _clock.Day);
        #endregion
    }
}
