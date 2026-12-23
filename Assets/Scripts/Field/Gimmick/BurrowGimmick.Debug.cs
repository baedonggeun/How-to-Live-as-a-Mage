#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class BurrowGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "땅속에서 솟기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            BurrowStep.Crawl => "땅속으로 쫓아가기",
            BurrowStep.Quake => "발밑 흔들기",
            BurrowStep.Erupt => "솟아 물기",
            BurrowStep.Exposed => "멈칫하기",
            _ => "파고들기",
        };
    }
}
#endif
