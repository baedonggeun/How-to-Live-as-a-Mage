#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class TakeOffGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "날아오르기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step == TakeOffStep.Spread ? "날개 펴기" : "날아오르기";
    }
}
#endif
