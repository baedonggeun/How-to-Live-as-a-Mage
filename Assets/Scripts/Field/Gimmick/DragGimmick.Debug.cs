#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class DragGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "끌고 가기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            DragStep.Ready => "웅크리기",
            DragStep.Fall => "나무 위에서 떨어지기",
            DragStep.Wrap => "거미줄로 감기",
            DragStep.Haul => "굴로 끌고 가기",
            DragStep.Rear => "멈춰 서기",
            DragStep.Bite => "물기",
            DragStep.Tie => "묶어 두기",
            _ => "멈칫하기",
        };
    }
}
#endif
