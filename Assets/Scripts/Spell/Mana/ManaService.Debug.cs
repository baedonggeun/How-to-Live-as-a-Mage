#if UNITY_EDITOR
using UnityEngine;

namespace Mage
{
    /// <summary>마나 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 지금 마나 (자기 데이터만 씀)</summary>
    public sealed partial class ManaService
    {
        #region DebugMana - 지금 마나 (넣으면 0 ~ 최대로 자름)
        [DebugControl("마나", "마나")]
        float DebugMana
        {
            get => _data.Value;
            set => _data.Value = Mathf.Clamp(value, 0f, ManaEntry.Max);
        }
        #endregion
    }
}
#endif
