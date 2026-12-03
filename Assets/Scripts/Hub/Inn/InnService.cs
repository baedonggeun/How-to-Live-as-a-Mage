using System;

namespace Mage
{
    /// <summary>여관 캡슐 (MonoBehaviour 아님. HubState가 만들고 이음): 여관 판 데이터를 받아 방값을 낸 기간(그날 방이 있는지·남은 날)·방 잡기(7일치)·식량 하루치 값을 맡음. 날짜는 상태가 넘기고, 금화를 내는 일과 대화는 상태가 함</summary>
    public sealed partial class InnService
    {
        /// <summary>여관 방값 (금화, 7일치를 미리 냄. 임시)</summary>
        public const int RoomPrice = 70;

        /// <summary>방값 한 번에 묵는 날 수 (7일 = 침대에서 7번 잠)</summary>
        public const int RoomDays = 7;

        /// <summary>원정 식량 1인분 값 (금화, 한 사람 하루치. 임시)</summary>
        public const int RationPrice = 3;

        /// <summary>여관 판 데이터</summary>
        readonly InnEntry _data;

        #region InnService - 여관 판 데이터를 받음
        /// <param name="data">여관 판 데이터</param>
        public InnService(InnEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }
        #endregion

        #region HasRoom - 그날 방이 있는지 (방값을 낸 기간 안: 방 문이 열리고, 침대에서 자고, 숲에서 죽으면 방 침대에서 깨어남)
        /// <param name="day">지금 날짜</param>
        public bool HasRoom(int day) => day < _data.PaidUntilDay;
        #endregion

        #region DaysLeft - 그날부터 방값이 남은 날 (침대에서 잘 수 있는 밤 수. 없으면 0)
        /// <param name="day">지금 날짜</param>
        public int DaysLeft(int day) => Math.Max(0, _data.PaidUntilDay - day);
        #endregion

        #region Rent - 그날부터 7일치 방을 잡음 (방값 기간이 남아 있으면 그대로)
        /// <param name="day">지금 날짜</param>
        public void Rent(int day)
        {
            if (HasRoom(day)) return;
            _data.PaidUntilDay = day + RoomDays;
        }
        #endregion

        #region FoodPrice - 그 인원의 하루치 식량 값 (금화)
        /// <param name="partySize">원정 인원 (플레이어 포함)</param>
        public static int FoodPrice(int partySize) => RationPrice * Math.Max(0, partySize);
        #endregion
    }
}
