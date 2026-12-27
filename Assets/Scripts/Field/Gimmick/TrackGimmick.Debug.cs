#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class TrackGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "발자국 쫓기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == TrackStep.Approach ? "발자국으로 가기" : "발자국 살피기";
    }
}
#endif
