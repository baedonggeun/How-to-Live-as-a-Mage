#if UNITY_EDITOR
namespace Mage
{
    /// <summary>지도 그림 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 안개 없이 섬 전체를 칠함 (숲 상태의 '지도 눌러 이동'이 씀. 그림만 바꾸고 안개 지도의 밝힌 칸은 안 건드림)</summary>
    public sealed partial class MapPictureService
    {
        /// <summary>안개 없이 칠했는지</summary>
        bool _debugShowAll;

        #region DebugShowAll - 안개 없이 섬 전체를 보일지 (바꾸면 그림을 다시 칠함. 끄면 그때까지 밝힌 칸만 남음)
        public bool DebugShowAll
        {
            get => _debugShowAll;
            set
            {
                if (value == _debugShowAll) return;
                _debugShowAll = value;
                Paint(value);
            }
        }
        #endregion
    }
}
#endif
