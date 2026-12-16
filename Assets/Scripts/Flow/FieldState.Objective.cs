using UnityEngine;
using UnityEngine.Localization.Tables;

namespace Mage
{
    // 목표: 소탕을 끝냄, 임무 일지 목표 정하기·알림, 메뉴 임무 일지 탭·지도 목표 표시에 보일 것
    public sealed partial class FieldState
    {
        /// <summary>소탕 목표 달성 토스트 키 ({0} 의뢰 이름)</summary>
        const string QuestClearedKey = "field.quest_cleared";

        /// <summary>목표가 바뀌었을 때 토스트 키 ({0} 목표 이름, Menu 테이블)</summary>
        const string ObjectiveUpdatedKey = "menu.journal.updated";

        /// <summary>메뉴 창 문구 테이블</summary>
        static readonly TableReference MenuTable = "Menu";

        #region OnQuestCleared - 소탕 대상을 다 쓰러뜨림 (의뢰 캡슐이 끝냄 표시): 목표를 '정문으로 돌아가기'로, 토스트
        /// <param name="quest">끝낸 의뢰</param>
        void OnQuestCleared(QuestSO quest)
        {
            UpdateObjective(false);
            UIManager.Instance.ShowToast(Table, QuestClearedKey, quest.Title.GetLocalizedString());
        }
        #endregion

        #region UpdateObjective - 받은 의뢰가 없으면 없음, 목표를 안 끝냈으면 그 의뢰의 소탕 목표, 끝냈으면 돌아가기. 임무 일지 캡슐에 넣고, 바뀌었으면 (notify면) 알림. 바뀌었으면 true
        /// <param name="notify">바뀌면 "임무 일지 갱신" 토스트를 띄울지</param>
        bool UpdateObjective(bool notify)
        {
            // 정한 목표
            ObjectiveSO next = !_quest.HasQuest ? null : _quest.IsCleared ? _view.ReturnObjective : _quest.Current.Objective;
            if (!_journal.Set(next)) return false;
            if (notify) NotifyObjective();
            return true;
        }
        #endregion

        #region JournalNow - 메뉴 임무 일지 탭에 보일 것: 임무 일지 캡슐의 목표, 의뢰 캡슐의 받은 의뢰·마감날, 오늘 (탭이 열릴 때마다 부름)
        JournalSpec JournalNow() => new(_journal.Current, _quest.Current, _quest.LastDay, Game.Run.Clock.Day);
        #endregion

        #region NotifyObjective - 지금 목표가 있으면 "임무 일지 갱신: 이름" 토스트
        void NotifyObjective()
        {
            // 지금 목표 (임무 일지 캡슐)
            ObjectiveSO objective = _journal.Current;
            if (objective == null) return;
            UIManager.Instance.ShowToast(MenuTable, ObjectiveUpdatedKey, objective.Title.GetLocalizedString());
        }
        #endregion

        #region ObjectivePosition - 지도 목표 표시: 소탕 중이면 남은 대상 집의 가운데(의뢰 캡슐), 끝냈으면 숲 입구, 아니면 없음
        Vector3? ObjectivePosition()
        {
            if (!_quest.HasQuest) return null;
            return _quest.IsCleared ? _view.Entry.position : _quest.TargetCenter();
        }
        #endregion
    }
}
