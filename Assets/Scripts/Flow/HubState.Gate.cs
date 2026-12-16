namespace Mage
{
    // 정문 경비병: 첫 출발 전에 모자란 것(용병·의뢰·식량)이면 막고, 됐으면 숲으로 출발
    public sealed partial class HubState
    {
        /// <summary>경비병: 용병이 모자랄 때 대사 키 ({0} 필요한 인원)</summary>
        const string PartyRequiredKey = "hub.party_required";

        /// <summary>경비병: 의뢰 없이 나가려 할 때 대사 키</summary>
        const string QuestRequiredKey = "hub.quest_required";

        /// <summary>경비병: 식량이 모자랄 때 대사 키 ({0} 필요한 인분)</summary>
        const string GuardNoFoodKey = "hub.guard.no_food";

        /// <summary>경비병: 나갈 수 있을 때 대사 키</summary>
        const string GuardReadyKey = "hub.guard.ready";

        /// <summary>선택지: 출발 키</summary>
        const string ChoiceDepartKey = "hub.depart";

        /// <summary>선택지: 아직 (안 나감) 키</summary>
        const string ChoiceStayKey = "hub.choice.stay";

        #region TalkGuard - 정문 경비병: 원정 캡슐이 첫 출발 전 모자란 것(용병·의뢰·식량)을 찾으면 말로 막음. 됐거나 첫 출발 뒤면 출발·아직
        void TalkGuard()
        {
            switch (_expedition.Check(_recruit.MemberCount, RecruitService.MaxMembers, _quest.HasQuest, NeededRations()))
            {
                case ExpeditionBlock.Party:
                    LineOk(GuardKey, PartyRequiredKey, RecruitService.MaxMembers);
                    return;
                case ExpeditionBlock.Quest:
                    LineOk(GuardKey, QuestRequiredKey);
                    return;
                case ExpeditionBlock.Food:
                    LineOk(GuardKey, GuardNoFoodKey, NeededRations());
                    return;
            }
            // 나갈 때 선택지
            var choices = new[]
            {
                new DialogueChoiceEntry(Table, ChoiceDepartKey, Depart),
                new DialogueChoiceEntry(Table, ChoiceStayKey, UIManager.Instance.HideDialogue),
            };
            UIManager.Instance.ShowDialogue(Table, GuardKey, GuardReadyKey, choices);
        }
        #endregion

        #region Depart - 원정 캡슐이 출발 표시(식량은 숲에서 하루마다 먹음), 대화를 닫고 숲으로
        void Depart()
        {
            _expedition.Depart();
            UpdateObjective(false);
            UIManager.Instance.HideDialogue();
            Game.ChangeState(new FieldState());
        }
        #endregion

        #region NeededRations - 받은 의뢰에 필요한 식량 (인원 × 원정 기간 인분. 의뢰가 없으면 0. 첫 출발 검사)
        int NeededRations() => _quest.NeededDays * PartySize();
        #endregion
    }
}
