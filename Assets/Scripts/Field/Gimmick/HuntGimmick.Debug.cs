#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class HuntGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "사냥";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            HuntStep.Chase => "쫓아가기",
            HuntStep.Ready => "물 준비",
            HuntStep.Rest => "숨 고르기",
            HuntStep.Eat => "먹기",
            _ => "물러나 기다리기",
        };
    }
}
#endif
