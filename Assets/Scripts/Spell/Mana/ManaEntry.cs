namespace Mage
{
    /// <summary>마나 판 데이터 (RunEntry가 씬을 넘어 들고 다님, ManaService만 만짐). 저절로 안 차고, 침대에서 자거나 죽었다 깨어나거나 마나 회복 주문으로만 참 (물약·장비는 나중)</summary>
    public sealed class ManaEntry
    {
        /// <summary>최대 마나 (v1: 100 + 마나 × 8, 마나 0. 임시)</summary>
        public const float Max = 100f;

        /// <summary>지금 마나 (새 판은 가득)</summary>
        public float Value { get; set; } = Max;
    }
}
