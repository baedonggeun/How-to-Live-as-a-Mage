#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SwallowGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "삼키기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            SwallowStep.Swell => "부풀기",
            SwallowStep.Gulp => "삼키기",
            SwallowStep.Keep => "몸속에 가두기",
            _ => "퍼지기",
        };
    }
}
#endif
