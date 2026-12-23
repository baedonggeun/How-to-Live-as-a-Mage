#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class StaggerGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "경직";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            _ when _cause == StaggerCause.Firelight => "눈이 부셔 멈칫",
            StaggerStep.Fall => Body.IsAloft ? "떨어지기" : "나동그라지기",
            StaggerStep.Lie => "누워 있기",
            _ => "일어나기",
        };
    }
}
#endif
