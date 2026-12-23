#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class ShootGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "쏘기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            ShootStep.Aim => "겨누기",
            ShootStep.Shoot => "한 발 쏘기",
            _ => "새 화살 메기기",
        };
    }
}
#endif
