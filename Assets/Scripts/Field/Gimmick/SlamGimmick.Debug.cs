#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SlamGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "붉은 원 강타";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            SlamStep.Mark => "붉은 원 띄우기",
            SlamStep.Slam => "강타",
            _ => "숨 고르기",
        };
    }
}
#endif
