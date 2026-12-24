#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class MergeGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "불러 합치기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == MergeStep.Shiver ? "부르르 떨기" : "불러들이기";
    }
}
#endif
