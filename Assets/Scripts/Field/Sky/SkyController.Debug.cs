#if UNITY_EDITOR
using UnityEngine;

namespace Mage
{
    /// <summary>하늘 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 밤 밝기와 횃불 거리 바꿔 보기 (이 씬의 값만. 프리팹 값은 그대로라 다시 들어오면 되돌아감)</summary>
    public sealed partial class SkyController
    {
        /// <summary>프리팹에 적힌 밤 모습 (밝기를 처음 바꿀 때 남김)</summary>
        SkySpec? _debugNight;

        /// <summary>프리팹 값에 곱한 밤 밝기</summary>
        float _debugNightScale = 1f;

        #region DebugNightBrightness - 밤의 달빛·주변광·하늘 반사에 곱하는 밝기 (1 = 프리팹 값)
        [DebugControl("하늘", "밤 밝기 (배)")]
        float DebugNightBrightness
        {
            get => _debugNightScale;
            set
            {
                _debugNight ??= _night;
                _debugNightScale = Mathf.Max(0f, value);
                // 프리팹에 적힌 밤 모습
                SkySpec night = _debugNight.Value;
                night.LightPower *= _debugNightScale;
                night.Ambient *= _debugNightScale;
                night.Reflection = Mathf.Clamp01(night.Reflection * _debugNightScale);
                _night = night;
            }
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
