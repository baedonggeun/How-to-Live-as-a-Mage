#if UNITY_EDITOR
namespace Mage
{
    /// <summary>기믹 디버그 이름 (에디터 전용, 빌드에 안 들어감): 디버그 패널에 보일 기믹 이름과 지금 단계 이름. 기믹마다 {기믹}.Debug.cs에 적음</summary>
    public abstract partial class EnemyGimmick
    {
        /// <summary>기믹 이름 (기획 이름 그대로)</summary>
        public abstract string DebugName { get; }

        /// <summary>지금 단계 이름 (기획 이름 그대로)</summary>
        public abstract string DebugStep { get; }
    }
}
#endif
