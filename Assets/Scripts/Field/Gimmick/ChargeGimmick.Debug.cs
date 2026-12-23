#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class ChargeGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "돌진";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            ChargeStep.Scrape => "땅 긁기",
            ChargeStep.Run => "곧게 달리기",
            ChargeStep.Pass => "지나쳐 멈추기",
            ChargeStep.Stuck => "나무에 박히기",
            _ => "돌아서기",
        };
    }
}
#endif
