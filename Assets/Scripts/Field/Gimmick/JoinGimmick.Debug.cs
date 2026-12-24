#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class JoinGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "퀸에게 가기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => "걷기";
    }
}
#endif
