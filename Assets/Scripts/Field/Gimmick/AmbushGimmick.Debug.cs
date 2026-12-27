#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class AmbushGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "길목에 숨기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == AmbushStep.Run ? "길목으로 가기" : "숨기";
    }
}
#endif
