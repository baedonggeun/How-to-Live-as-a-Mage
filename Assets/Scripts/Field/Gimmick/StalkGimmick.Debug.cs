#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class StalkGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "몰래 다가가기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            StalkStep.Creep => "다가가기",
            StalkStep.Freeze => "멈추기",
            StalkStep.Crouch => "웅크리기",
            StalkStep.Pounce => "덮치기",
            _ => "땅에 내려서기",
        };
    }
}
#endif
