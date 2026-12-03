namespace Mage
{
    /// <summary>여관 판 데이터 (RunEntry가 씬을 넘어 들고 다님). InnService만 만짐</summary>
    public sealed class InnEntry
    {
        /// <summary>방값을 낸 기간이 끝나는 날 (이날부터 방이 안 열림. 0이면 방을 잡은 적 없음)</summary>
        public int PaidUntilDay { get; set; }
    }
}
