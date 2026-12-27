using System;

namespace Mage
{
    // 발소리: 파티의 몸이 한 걸음 걸을 때마다 그 소리가 들리는 거리와 함께 한 번 알림. 빨리 걸을수록 훨씬 멀리 들림 (뛰기 27m, 걷기 13m, 앉아 걷기 3m쯤)
    public sealed partial class FieldService
    {
        /// <summary>발소리가 들리는 거리 = 이 값 × 빠르기² (m, 임시)</summary>
        const float StepLoudness = 0.4f;

        /// <summary>파티의 몸이 한 걸음 걸음 (걸은 몸, 그 소리가 들리는 거리 m)</summary>
        public event Action<FieldUnitController, float> StepHeard;

        #region OnStepped - 등록된 파티의 몸이 한 걸음 걸음 (몸 알림): 들리는 거리를 정해 알림. 마법사면 발자국도 남김
        /// <param name="walker">걸은 몸</param>
        /// <param name="speed">걷는 빠르기 (m/s)</param>
        void OnStepped(FieldUnitController walker, float speed)
        {
            StepHeard?.Invoke(walker, StepLoudness * speed * speed);
            if (walker == Player) LeavePrint(walker.transform.position);
        }
        #endregion
    }
}
