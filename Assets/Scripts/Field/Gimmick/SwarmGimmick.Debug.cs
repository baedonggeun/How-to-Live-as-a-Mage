#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SwarmGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "몰려가기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == SwarmStep.Run ? "달려가기" : "둘러보기";
    }
}
#endif
