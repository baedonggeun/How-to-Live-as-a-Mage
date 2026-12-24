#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class ShedGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "떨어져 나오기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == ShedStep.Wobble ? "출렁이기" : "작아지기";
    }
}
#endif
