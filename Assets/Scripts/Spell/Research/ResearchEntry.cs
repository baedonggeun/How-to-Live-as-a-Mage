using System.Collections.Generic;

namespace Mage
{
    /// <summary>연구 판 데이터 (RunEntry가 씬을 넘어 들고 다님). ResearchService만 만짐</summary>
    public sealed class ResearchEntry
    {
        /// <summary>가진 남의 코덱스 (얻은 순서)</summary>
        public List<OtherCodexSO> Codices { get; } = new();

        /// <summary>룬마다 인정받은 공부 수 (여러 코덱스에 실려도 하나로 셈. 다 배우면 빠짐)</summary>
        public Dictionary<RuneSO, int> RuneStudied { get; } = new();

        /// <summary>다중 룬 마법마다 인정받은 공부 수 (다 배우면 빠짐)</summary>
        public Dictionary<SpellSO, int> SpellStudied { get; } = new();

        /// <summary>마지막으로 공부한 날 (0이면 아직 안 함). 하루에 한 부분만 인정받음</summary>
        public int StudiedDay { get; set; }
    }
}
