#if UNITY_EDITOR
using UnityEngine;

namespace Mage
{
    /// <summary>횃불 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 가진 횃불 수 바꾸기</summary>
    public sealed partial class TorchHandler
    {
        #region DebugOwned - 가진 횃불 수 (넣으면 0 이상으로 자름. 들고 있거나 떨어진 것은 안 셈)
        [DebugControl("횃불", "가진 횃불 수")]
        int DebugOwned
        {
            get => _data.Owned;
            set => SetOwned(Mathf.Max(0, value));
        }
        #endregion
    }
}
#endif
