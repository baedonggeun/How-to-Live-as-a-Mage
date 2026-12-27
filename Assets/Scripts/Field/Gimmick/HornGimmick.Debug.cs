#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class HornGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "뿔나팔 습격";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _blows ? "뿔나팔 불기" : "들썩이기";
    }
}
#endif
