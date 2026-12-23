#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class PerchGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "제자리에서 기다리기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            PerchStep.Go => "돌아가기",
            PerchStep.Climb => "나무에 오르기",
            PerchStep.Wait => _onTree ? "나무 위에서 기다리기" : "기다리기",
            _ => "떨어지기",
        };
    }
}
#endif
