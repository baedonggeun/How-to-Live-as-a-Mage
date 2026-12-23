#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SoarGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "맴돌기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => "맴돌기";
    }
}
#endif
