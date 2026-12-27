#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class RallyGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "야영지 부르기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == RallyStep.Inhale ? "숨 들이쉬기" : "크게 외치기";
    }
}
#endif
