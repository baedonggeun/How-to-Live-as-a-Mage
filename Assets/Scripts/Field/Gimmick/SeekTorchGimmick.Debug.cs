#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SeekTorchGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "불빛 찾아가기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => "걸어가기";
    }
}
#endif
