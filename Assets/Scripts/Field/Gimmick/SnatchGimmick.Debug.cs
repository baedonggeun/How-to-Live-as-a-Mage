#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SnatchGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "채 올리기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            SnatchStep.Pass => "그림자로 지나가기",
            SnatchStep.Ready => "노려보기",
            SnatchStep.Swoop => "내려와 채기",
            SnatchStep.Lift => "높이 오르기",
            SnatchStep.Carry => "둥지로 날아가기",
            SnatchStep.SetDown => "둥지에 내려놓기",
            _ => "솟아오르기",
        };
    }
}
#endif
