#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class DrumGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "북 치기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            DrumStep.Lift => "북 들기",
            DrumStep.Beat => "북 치기",
            _ => "북 내리기",
        };
    }
}
#endif
