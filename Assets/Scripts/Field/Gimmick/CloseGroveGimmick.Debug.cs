#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class CloseGroveGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "숲 닫기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => Body.IsAloft ? "내려서기" : "두 팔 들기";
    }
}
#endif
