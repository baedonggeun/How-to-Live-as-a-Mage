#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class BreathGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "불 뿜기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            BreathStep.Inhale => "숨 들이쉬기",
            BreathStep.Breathe => "불 뿜기",
            _ => "숨 고르기",
        };
    }
}
#endif
