#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class GuardGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "길 막기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            GuardStep.Post => "길에 서기",
            GuardStep.Ready => "몸 들기",
            _ => "물기",
        };
    }
}
#endif
