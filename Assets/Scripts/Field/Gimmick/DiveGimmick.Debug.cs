#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class DiveGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "내리꽂기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            DiveStep.Circle => "맴돌기",
            DiveStep.Fold => "날개 접기",
            DiveStep.Dive => "내리꽂기",
            _ => "솟아오르기",
        };
    }
}
#endif
