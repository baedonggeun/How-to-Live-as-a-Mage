#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class LurkGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "숨어 있기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => Underground ? "땅속" : "깔려 있기";
    }
}
#endif
