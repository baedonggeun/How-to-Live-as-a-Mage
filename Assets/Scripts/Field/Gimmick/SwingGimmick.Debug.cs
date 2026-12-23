#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SwingGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "후려치기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            SwingStep.Wind => "치켜들기",
            SwingStep.Recover => "후딜",
            _ => "휘두르기",
        };
    }
}
#endif
