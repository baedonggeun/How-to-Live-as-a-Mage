#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class AlarmFleeGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "알리고 달아나기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            AlarmStep.Alarm => "알리기",
            AlarmStep.Run => "달아나기",
            AlarmStep.GoIn => "들어가기",
            AlarmStep.Hide => "숨어 있기",
            _ => "나오기",
        };
    }
}
#endif
