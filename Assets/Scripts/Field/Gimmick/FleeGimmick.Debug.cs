#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class FleeGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "달아나기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == FleeStep.Turn ? "돌아서기" : "달아나기";
    }
}
#endif
