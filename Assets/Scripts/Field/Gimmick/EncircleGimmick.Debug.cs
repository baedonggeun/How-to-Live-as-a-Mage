#if UNITY_EDITOR
using UnityEngine;

namespace Mage
{
    // 디버그 이름과 갈 곳 (에디터 전용)
    public sealed partial class EncircleGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "둘러싸기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            EncircleStep.Howl => "울기",
            EncircleStep.Circle => "둘레 돌기",
            EncircleStep.Watch => "틈 보기",
            EncircleStep.Lunge => "달려들기",
            EncircleStep.Bite => "물기",
            _ => "빠지기",
        };

        /// <summary>둘레에서 갈 곳 (테스트용. 에디터에선 걷지 않아서 이걸로 봄)</summary>
        public Vector3 DebugGoal => _goal;
    }
}
#endif
