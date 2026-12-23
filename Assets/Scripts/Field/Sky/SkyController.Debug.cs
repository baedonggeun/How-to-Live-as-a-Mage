#if UNITY_EDITOR
using UnityEngine;

namespace Mage
{
    /// <summary>하늘 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 밤 밝기, 밤에 보이는 거리, 해 눈부심, 횃불 거리 바꿔 보기 (이 씬의 값만. 프리팹 값은 그대로라 다시 들어오면 되돌아감)</summary>
    public sealed partial class SkyController
    {
        #region DebugNightBrightness - 밤의 달빛·주변광·하늘에 곱하는 밝기 (1 = 정한 밝기)
        [DebugControl("하늘", "밤 밝기 (배)")]
        float DebugNightBrightness
        {
            get => _nightPower;
            set => _nightPower = Mathf.Max(0f, value);
        }
        #endregion

        #region DebugNightSight - 밤에 횃불 없이 보이는 거리 (m, 1 이상)
        [DebugControl("하늘", "밤에 보이는 거리 (m)")]
        float DebugNightSight
        {
            get => _nightSight;
            set => _nightSight = Mathf.Max(1f, value);
        }
        #endregion

        #region DebugGlare - 해를 볼 때 남기는 눈부심 (0~1. 1 = 안 줄임)
        [DebugControl("하늘", "해 눈부심 (0~1)")]
        float DebugGlare
        {
            get => _glare;
            set => _glare = Mathf.Clamp01(value);
        }
        #endregion

        #region DebugTorchRange - 횃불 둘레에서 적이 제 색으로 보이는 거리 (m)
        [DebugControl("하늘", "횃불 거리 (m)")]
        float DebugTorchRange
        {
            get => _torchRange;
            set => _torchRange = Mathf.Max(0f, value);
        }
        #endregion
    }
}
#endif
