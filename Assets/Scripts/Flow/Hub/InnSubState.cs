using System;
using System.Collections.Generic;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>여관 하위 상태 (MonoBehaviour·FSM 노드 아님. HubState가 캡슐을 다 만든 뒤 만들고 이음): 여관·시계·원정 캡슐과 원정 인원을 묻는 함수를 받아 여관 주인 대화(방 잡기 7일치·식량 하루치 사기·그만)를 맡음. 대화창·금화는 여기서 끝내고, 다른 곳에 영향 가는 결과(방을 잡음, 금화·식량이 바뀜)만 이벤트로 알림. 목표·금화 표시는 HubState가 맞춤</summary>
    public sealed class InnSubState
    {
        /// <summary>여관 주인 이름 키 (지점 이름·말한 사람)</summary>
        const string InnkeeperKey = "hub.innkeeper";

        /// <summary>여관 주인: 처음 말 걸 때 대사 키</summary>
        const string InnGreetKey = "hub.innkeeper.greet";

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

        /// <summary>선택지: 그만 (대화 끝) 키 (HubState와 같은 값)</summary>
        const string ChoiceByeKey = "hub.choice.bye";

        /// <summary>전초기지 문구 테이블 (HubState와 같은 값)</summary>
        static readonly TableReference Table = "Hub";

        /// <summary>게임 전역 (판 데이터의 금화. 상태의 Game과 같은 것)</summary>
        static GameManager Game => GameManager.Instance;

        /// <summary>여관 캡슐</summary>
        readonly InnService _inn;

        /// <summary>판 시계 캡슐 (기지 쪽. 오늘 날짜)</summary>
        readonly ClockService _clock;

        /// <summary>원정 캡슐 (식량)</summary>
        readonly ExpeditionService _expedition;

        /// <summary>원정 인원을 묻는 함수 (플레이어 + 파티 용병)</summary>
        readonly Func<int> _partySize;

        /// <summary>방을 잡음 (전초기지 상태가 목표 갱신)</summary>
        public event Action RoomRented;

        /// <summary>금화·식량이 바뀜 (전초기지 상태가 화면 표시 갱신)</summary>
        public event Action MoneyChanged;

        #region InnSubState - 여관·시계·원정 캡슐과 원정 인원을 묻는 함수를 받음
        /// <param name="inn">여관 캡슐</param>
        /// <param name="clock">판 시계 캡슐 (기지 쪽)</param>
        /// <param name="expedition">원정 캡슐</param>
        /// <param name="partySize">원정 인원을 묻는 함수 (플레이어 + 파티 용병)</param>
        public InnSubState(InnService inn, ClockService clock, ExpeditionService expedition, Func<int> partySize)
        {
            _inn = inn ?? throw new ArgumentNullException(nameof(inn));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _expedition = expedition ?? throw new ArgumentNullException(nameof(expedition));
            _partySize = partySize ?? throw new ArgumentNullException(nameof(partySize));
        }
        #endregion

        #region Talk - F로 여관 주인에게 말을 걺: 인사 대사로 대화를 시작 (고른 일은 이 안에서 끝냄)
        public void Talk() => TalkInnkeeper(InnGreetKey);
        #endregion

        #region TalkInnkeeper - 여관 주인 대화: 방 잡기(오늘 방값 기간이 아닐 때, 7일치)·식량 하루치 사기·그만
        /// <param name="lineKey">이번 대사 키</param>
        /// <param name="lineArgs">대사 자리 값</param>
        void TalkInnkeeper(string lineKey, params object[] lineArgs)
        {
            // 이번 선택지
            var choices = new List<DialogueChoiceEntry>();
            if (!_inn.HasRoom(_clock.Day)) choices.Add(new DialogueChoiceEntry(Table, ChoiceRentKey, RentRoom, InnService.RoomPrice, InnService.RoomDays));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceFoodKey, BuyFood, InnService.FoodPrice(_partySize())));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue));
            UIManager.Instance.ShowDialogue(Table, InnkeeperKey, lineKey, choices, lineArgs);
        }
        #endregion

        #region RentRoom - 금화가 되면 방값을 내고 여관 캡슐로 오늘부터 7일치 방을 잡음. 주인이 길드를 알려 주고 방을 잡았다고 알림 (목표 갱신)
        void RentRoom()
        {
            if (Game.Run.Gold < InnService.RoomPrice)
            {
                TalkInnkeeper(InnNoGoldKey);
                return;
            }
            Game.Run.Gold -= InnService.RoomPrice;
            _inn.Rent(_clock.Day);
            MoneyChanged?.Invoke();
            TalkInnkeeper(InnRentedKey);
            RoomRented?.Invoke();
        }
        #endregion

        #region BuyFood - 금화가 되면 지금 인원의 하루치 식량을 사서 원정 캡슐에 더함
        void BuyFood()
        {
            // 하루치 값 (금화)
            int price = InnService.FoodPrice(_partySize());
            if (Game.Run.Gold < price)
            {
                TalkInnkeeper(InnNoGoldKey);
                return;
            }
            Game.Run.Gold -= price;
            _expedition.AddRations(_partySize());
            MoneyChanged?.Invoke();
            TalkInnkeeper(InnFoodKey, _expedition.Rations);
        }
        #endregion
    }
}
