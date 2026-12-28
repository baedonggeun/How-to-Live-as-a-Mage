#if UNITY_EDITOR
namespace Mage
{
    /// <summary>변이한 지역 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 크기 바꿔 보기 (차원문 캡슐의 디버그 조작이 씀)</summary>
    public sealed partial class MutatedAreaView
    {
        #region DebugResize - 크기를 바꿔 봄 (모양에는 거리가 적혀 있어 다시 안 재도 됨. 씬에는 안 남음)
        /// <param name="size">크기 (m)</param>
        public void DebugResize(float size) => _size = size;
        #endregion
    }
}
#endif
