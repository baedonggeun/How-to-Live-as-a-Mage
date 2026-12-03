using System.Collections.Generic;

namespace Mage
{
    /// <summary>연구 판 데이터 (RunEntry가 씬을 넘어 들고 다님). ResearchService만 만짐</summary>
    public sealed class ResearchEntry
    {
        /// <summary>가진 연구 (받은 순서). 다 배우면 빠짐</summary>
        public List<ResearchItemEntry> Items { get; } = new();

        /// <summary>마지막으로 공부한 날 (0이면 아직 안 함). 하루에 한 부분만 인정받음</summary>
        public int StudiedDay { get; set; }
    }
}
