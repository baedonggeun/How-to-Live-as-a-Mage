#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class HuntCasterGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "시전하는 사람 노리기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            HuntStep.Rush => "달려가기",
            HuntStep.Wind => "준비",
            HuntStep.Strike => "때리기",
            _ => "후딜",
        };
    }
}
#endif
