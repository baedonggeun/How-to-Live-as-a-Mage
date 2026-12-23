#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SnuffGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "횃불 끄기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == SnuffStep.Stop ? "멈춰 서기" : "포효하기";
    }
}
#endif
