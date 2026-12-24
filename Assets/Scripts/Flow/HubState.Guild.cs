using System.Collections.Generic;

namespace Mage
{
    // 길드: 접수원 대화·의뢰 보고, 영입 창, 게시판 의뢰 받기·바꾸기, 주마다 새 후보·게시판
    public sealed partial class HubState
    {
        /// <summary>의뢰를 받았을 때 토스트 키 ({0} 의뢰 이름)</summary>
        const string QuestTakenKey = "hub.quest_taken";

        /// <summary>게시판에서 의뢰를 바꿨을 때 토스트 키 ({0} 새 의뢰 이름)</summary>
        const string QuestSwitchedKey = "hub.quest_switched";

        /// <summary>길드 접수원 이름 키</summary>
        const string ClerkKey = "hub.clerk";

        /// <summary>길드 접수원: 말 걸 때 대사 키</summary>
        const string ClerkGreetKey = "hub.clerk.greet";

        /// <summary>접수원: 보고 성공 대사 키 ({0} 의뢰 이름, {1} 금화, {2} 보상 코덱스 이름)</summary>
        const string ReportSuccessKey = "hub.clerk.report_success";

        /// <summary>접수원: 보고 성공인데 줄 코덱스가 없을 때 대사 키 ({0} 의뢰 이름, {1} 금화)</summary>
        const string ReportGoldKey = "hub.clerk.report_gold";

        /// <summary>접수원: 아직 소탕 중일 때 대사 키 ({0} 남은 기간 일)</summary>
        const string ReportProgressKey = "hub.clerk.report_wip";

        /// <summary>접수원: 기간이 지나 실패일 때 대사 키 ({0} 의뢰 이름)</summary>
        const string ReportFailedKey = "hub.clerk.report_failed";

        /// <summary>선택지: 용병 구하기 키</summary>
        const string ChoiceRecruitKey = "hub.choice.recruit";

        /// <summary>선택지: 의뢰 보고 키</summary>
        const string ChoiceReportKey = "hub.choice.report";

        #region TalkClerk - 길드 접수원 대화: 의뢰 보고(받은 의뢰가 있을 때)·용병 구하기·그만
        void TalkClerk()
        {
            // 이번 선택지
            var choices = new List<DialogueChoiceEntry>();
            if (_quest.HasQuest) choices.Add(new DialogueChoiceEntry(Table, ChoiceReportKey, Report));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceRecruitKey, OpenRecruit));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue));
            UIManager.Instance.ShowDialogue(Table, ClerkKey, ClerkGreetKey, choices);
        }
        #endregion

        #region Report - 접수원 보고 (의뢰 캡슐이 보고한 날로 판정): 성공이면 금화와 보상 코덱스(연구 캡슐이 안 가진 남의 코덱스 중에서)를 주고 결과 대사, 기간이 지났으면 실패 대사, 소탕 중이면 남은 기간. 목표 갱신
        void Report()
        {
            // 보고 결과와 보고한 의뢰
            QuestReport result = _quest.Report(_clock.Day, out QuestSO quest);
            switch (result)
            {
                case QuestReport.Success:
                    Game.Run.Gold += quest.RewardGold;
                    RefreshMoney();
                    // 받은 보상 코덱스 (줄 게 없으면 null)
                    OtherCodexSO codex = _research.GiveReward();
                    if (codex != null) LineOk(ClerkKey, ReportSuccessKey, quest.Title.GetLocalizedString(), quest.RewardGold, codex.Name.GetLocalizedString());
                    else LineOk(ClerkKey, ReportGoldKey, quest.Title.GetLocalizedString(), quest.RewardGold);
                    break;
                case QuestReport.Failed:
                    LineOk(ClerkKey, ReportFailedKey, quest.Title.GetLocalizedString());
                    break;
                case QuestReport.InProgress:
                    LineOk(ClerkKey, ReportProgressKey, _quest.DaysLeft(_clock.Day));
                    break;
                default:
                    UIManager.Instance.HideDialogue();
                    return;
            }
            UpdateObjective(true);
        }
        #endregion

        #region OpenRecruit - 영입 창을 엶 (후보는 그 주에 이미 뽑혀 있음. 대화는 창을 연 뒤 닫아서 게임이 안 풀림)
        void OpenRecruit()
        {
            ShowRecruit();
            UIManager.Instance.HideDialogue();
        }
        #endregion

        #region ShowRecruit - 영입 창을 지금 후보·파티 복사본으로 띄움 (영입·내보내기 뒤에도 다시 불러 목록을 새로 넘김)
        void ShowRecruit() => UIManager.Instance.ShowRecruit(_recruit.Candidates, _recruit.Members, RecruitService.MaxMembers, Hire, Dismiss);
        #endregion

        #region Hire - 영입 캡슐이 후보를 파티로 옮기면(자리가 있을 때) 창 목록·파티 수·목표 갱신
        /// <param name="entry">영입할 후보</param>
        void Hire(MercenaryEntry entry)
        {
            if (!_recruit.Hire(entry)) return;
            ShowRecruit();
            RefreshParty();
            UpdateObjective(true);
        }
        #endregion

        #region Dismiss - 영입 캡슐이 파티원을 후보로 되돌리면 창 목록·파티 수·목표 갱신
        /// <param name="entry">내보낼 파티원</param>
        void Dismiss(MercenaryEntry entry)
        {
            if (!_recruit.Dismiss(entry)) return;
            ShowRecruit();
            RefreshParty();
            UpdateObjective(true);
        }
        #endregion

        #region OpenBoard - 게시판 창: 게시판을 오늘에 맞춘 뒤(보고해서 빈 자리 포함) 받은 의뢰와 이번 주 의뢰를 보임 (받기·바꾸기는 의뢰 캡슐이 정함)
        void OpenBoard()
        {
            RefreshWeek();
            UIManager.Instance.ShowQuestBoard(BoardNow(), TakeQuest);
        }
        #endregion

        #region BoardNow - 게시판 창에 보일 것: 의뢰 캡슐의 받은 의뢰·지금 보고하면 어떻게 되는지·남은 기간, 이번 주 의뢰, 받기·바꾸기를 누를 수 있는지, 연구 캡슐에 줄 코덱스가 남았는지
        QuestBoardSpec BoardNow() => new(_quest.Held, _quest.Status(_clock.Day), _quest.DaysLeft(_clock.Day), _quest.Board, _quest.CanTake(_clock.Day), _research.CanGiveReward);
        #endregion

        #region TakeQuest - 의뢰 캡슐로 게시판 의뢰를 받거나 바꿈 (못 받으면 무시). 창을 새로 그리고, 목표가 바뀌면 목표 알림, 아니면 "의뢰를 받았어"·"의뢰를 바꿨어" 토스트
        /// <param name="quest">받을 의뢰</param>
        void TakeQuest(QuestSO quest)
        {
            // 바꾸기인지 (받은 의뢰가 있었는지)
            bool switching = _quest.HasQuest;
            if (!_quest.Take(quest, _clock.Day)) return;
            UIManager.Instance.ShowQuestBoard(BoardNow(), TakeQuest);
            if (!UpdateObjective(true)) UIManager.Instance.ShowToast(Table, switching ? QuestSwitchedKey : QuestTakenKey, quest.Title.GetLocalizedString());
        }
        #endregion

        #region RefreshWeek - 전초기지에서 지난 날의 생태계를 세고, 지금 주에 영입 캡슐이 새 후보를 아직 안 받았으면 받고, 의뢰 캡슐이 게시판을 오늘에 맞춤 (새 주면 새 의뢰. 여러 주가 지나도 한 번). 첫 주가 아니고 새 주가 왔으면 true (새 주 알림)
        bool RefreshWeek()
        {
            _ecosystem.CountTo(_clock.Day);
            // 지금 주
            int week = _clock.Week;
            // 새 후보를 뽑았는지
            bool candidates = _recruit.RefreshWeek(week, DataManager.Instance.Jobs);
            // 새 주 게시판인지 (첫 출발 전이면 첫 의뢰도 계속 붙음)
            bool board = _quest.RefreshBoard(week, _clock.Day, DataManager.Instance.Quests, !_expedition.HasDeparted);
            return week > 1 && (candidates || board);
        }
        #endregion
    }
}
