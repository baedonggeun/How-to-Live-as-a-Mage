#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class PatrolGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "숲 지키기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _grove.TreeOf(Body) != null ? "나무로 돌아가기" : "숲 둘레 돌기";
    }
}
#endif
