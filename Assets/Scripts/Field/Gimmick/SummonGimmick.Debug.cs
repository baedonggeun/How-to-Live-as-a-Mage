#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SummonGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "부하 부르기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            SummonStep.Shout => "크게 외치기",
            _ => "부하가 나오기",
        };
    }
}
#endif
