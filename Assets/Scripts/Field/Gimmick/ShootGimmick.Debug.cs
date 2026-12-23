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
            ShootStep.Shoot => _held != null ? "창 던지기" : "한 발 쏘기",
            _ => _held != null ? "새 창 꺼내기" : "새 화살 메기기",
        };
    }
}
#endif
