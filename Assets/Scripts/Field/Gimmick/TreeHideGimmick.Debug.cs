#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class TreeHideGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "나무에 숨어 쏘기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            HideStep.Move => "다른 나무로 옮기기",
            HideStep.Dwell => "깃들어 있기",
            HideStep.Aim => "겨누기",
            HideStep.Rest => "숨 고르기",
            _ => "내려서기",
        };
    }
}
#endif
