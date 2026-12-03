#if UNITY_EDITOR
namespace Mage
{
    /// <summary>여관 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 방값 남은 날 넣기 (자기 여관 데이터만 씀)</summary>
    public sealed partial class InnService
    {
        #region DebugSetDaysLeft - 그날부터 방값 남은 날을 그 수로 (0 이하면 방 없음. 금화는 안 씀)
        /// <param name="day">지금 날짜</param>
        /// <param name="days">남길 날 수</param>
        public void DebugSetDaysLeft(int day, int days) => _data.PaidUntilDay = days > 0 ? day + days : 0;
        #endregion
    }
}
#endif
