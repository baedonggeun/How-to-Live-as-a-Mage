#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SplitGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "둘로 나뉘기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == SplitStep.Wobble ? "출렁이기" : "갈라진 채로 있기";
    }
}
#endif
