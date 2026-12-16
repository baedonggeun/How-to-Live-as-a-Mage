using System.Collections.Generic;

namespace Mage
{
    // 여관 주인: 방 잡기(7일치)·식량 사기
    public sealed partial class HubState
    {
        /// <summary>여관 주인 이름 키 (지점 이름·말한 사람)</summary>
        const string InnkeeperKey = "hub.innkeeper";

        /// <summary>여관 주인: 방을 잡은 뒤 대사 키 (길드를 알려 줌)</summary>
        const string InnRentedKey = "hub.innkeeper.rented";

        /// <summary>여관 주인: 식량을 판 뒤 대사 키 ({0} 지금 식량 인분)</summary>
        const string InnFoodKey = "hub.innkeeper.food_bought";

        /// <summary>여관 주인: 금화가 모자랄 때 대사 키</summary>
        const string InnNoGoldKey = "hub.innkeeper.no_gold";

        /// <summary>선택지: 방 잡기 키 ({0} 방값, {1} 날 수)</summary>
        const string ChoiceRentKey = "hub.choice.rent";

        /// <summary>선택지: 식량 하루치 사기 키 ({0} 값)</summary>
        const string ChoiceFoodKey = "hub.choice.food";

        #region TalkInnkeeper - 여관 주인 대화: 방 잡기(오늘 방값 기간이 아닐 때, 7일치)·식량 하루치 사기·그만
        /// <param name="lineKey">이번 대사 키</param>
        /// <param name="lineArgs">대사 자리 값</param>
        void TalkInnkeeper(string lineKey, params object[] lineArgs)
        {
            // 이번 선택지
            var choices = new List<DialogueChoiceEntry>();
            if (!_inn.HasRoom(_clock.Day)) choices.Add(new DialogueChoiceEntry(Table, ChoiceRentKey, RentRoom, InnService.RoomPrice, InnService.RoomDays));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceFoodKey, BuyFood, InnService.FoodPrice(PartySize())));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue));
            UIManager.Instance.ShowDialogue(Table, InnkeeperKey, lineKey, choices, lineArgs);
        }
        #endregion

        #region RentRoom - 금화가 되면 방값을 내고 여관 캡슐로 오늘부터 7일치 방을 잡음. 주인이 길드를 알려 주고 목표 갱신
        void RentRoom()
        {
            if (Game.Run.Gold < InnService.RoomPrice)
            {
                TalkInnkeeper(InnNoGoldKey);
                return;
            }
            Game.Run.Gold -= InnService.RoomPrice;
            _inn.Rent(_clock.Day);
            RefreshMoney();
            TalkInnkeeper(InnRentedKey);
            UpdateObjective(true);
        }
        #endregion

        #region BuyFood - 금화가 되면 지금 인원의 하루치 식량을 사서 원정 캡슐에 더함
        void BuyFood()
        {
            // 하루치 값 (금화)
            int price = InnService.FoodPrice(PartySize());
            if (Game.Run.Gold < price)
            {
                TalkInnkeeper(InnNoGoldKey);
                return;
            }
            Game.Run.Gold -= price;
            _expedition.AddRations(PartySize());
            RefreshMoney();
            TalkInnkeeper(InnFoodKey, _expedition.Rations);
        }
        #endregion
    }
}
