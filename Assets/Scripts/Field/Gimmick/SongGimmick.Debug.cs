#if UNITY_EDITOR
namespace Mage
{
    // 디버그 이름 (에디터 전용)
    public sealed partial class SongGimmick
    {
        /// <summary>기믹 이름</summary>
        public override string DebugName => "노래로 홀리기";

        /// <summary>지금 단계 이름</summary>
        public override string DebugStep => _step switch
        {
            SongStep.Begin => "노래 시작하기",
            SongStep.Sing => "노래하기",
            _ => "노래가 끊김",
        };
    }
}
#endif
