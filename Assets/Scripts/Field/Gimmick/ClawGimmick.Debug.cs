#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class ClawGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "할퀴기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            ClawStep.Approach => "날아가기",
            ClawStep.Ready => "발 들기",
            _ => "물러나기",
        };
    }
}
#endif
