#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class RuneCastGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "룬 그려 주문 쓰기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            CastStep.Draw => "허공에 룬 그리기",
            CastStep.Cast => "주문 쓰기",
            _ => "손 내리기",
        };
    }
}
#endif
