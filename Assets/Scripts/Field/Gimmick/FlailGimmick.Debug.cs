#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class FlailGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "철퇴 돌리기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            FlailStep.Unwind => "사슬 풀기",
            FlailStep.Spin => "돌리며 걸어가기",
            _ => "멎기",
        };
    }
}
#endif
