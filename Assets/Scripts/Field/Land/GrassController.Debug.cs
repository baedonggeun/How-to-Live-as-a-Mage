#if UNITY_EDITOR
namespace Mage
{
    /// <summary>풀 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 풀 끄기</summary>
    public sealed partial class GrassController
    {
        #region DebugOff - 풀을 안 그림 (땅만 보거나 속도를 견줄 때)
        [DebugControl("땅", "풀 끄기")]
        bool DebugOff
        {
            get => !enabled;
            set => enabled = !value;
        }
        #endregion
    }
}
#endif
