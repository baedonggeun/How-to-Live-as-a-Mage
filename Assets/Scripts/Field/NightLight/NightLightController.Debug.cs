#if UNITY_EDITOR
using UnityEngine;

namespace Mage
{
    /// <summary>밤 불빛 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 세기 바꿔 보기, 켜진 수, 다음 불빛 자리 (상태가 그 근처로 옮김)</summary>
    public sealed partial class NightLightController
    {
        /// <summary>마지막으로 내준 불빛 번호</summary>
        int _debugNext = -1;

        #region DebugStrength - 밤 불빛의 세기 (0 = 끔, 1 = 정한 만큼)
        [DebugControl("하늘", "연출: 밤 불빛 (0 = 끔, 1 = 그대로)")]
        float DebugStrength
        {
            get => _strength;
            set => _strength = Mathf.Max(0f, value);
        }
        #endregion

        #region DebugNext - 다음 밤 불빛 (부를 때마다 다음 것, 끝이면 처음. 없으면 null)
        public NightLightView DebugNext() => _lights.Length > 0 ? _lights[_debugNext = (_debugNext + 1) % _lights.Length] : null;
        #endregion
    }
}
#endif
