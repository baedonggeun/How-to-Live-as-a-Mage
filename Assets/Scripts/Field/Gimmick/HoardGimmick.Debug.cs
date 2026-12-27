#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class HoardGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "물건 가져가기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            HoardStep.Take => "가지러 가기",
            HoardStep.Carry => "둥지로 날아가기",
            _ => "내려놓기",
        };
    }
}
#endif
