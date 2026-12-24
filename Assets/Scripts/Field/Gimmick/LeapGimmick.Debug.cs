#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class LeapGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "뛰어올라 덮치기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            LeapStep.Crouch => "움츠리기",
            LeapStep.Fly => "덮치기",
            _ => "납작하게 퍼지기",
        };
    }
}
#endif
