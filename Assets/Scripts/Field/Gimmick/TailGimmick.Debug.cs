#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class TailGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "뒤밟기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == TailStep.Tell ? "알리러 가기" : "따라가기";
    }
}
#endif
