using System.Collections.Generic;

namespace Mage
{
    /// <summary>용병 파티 판 데이터 (RunEntry가 씬을 넘어 들고 다님). 파티 캡슐(숲: FieldPartyService, 전초기지: 영입)만 만짐</summary>
    public sealed class PartyEntry
    {
        /// <summary>파티에 든 용병들</summary>
        public List<MercenaryEntry> Members { get; } = new();

        /// <summary>거미굴에 묶인 채 두고 온 용병 (전초기지에 있는 동안만 적혀 있음. 파티 자리는 그대로 차지함)</summary>
        public List<TiedEntry> Tied { get; } = new();

        /// <summary>길드 영입 후보 (주마다 새로 뽑음, 앞 후보는 떠남)</summary>
        public List<MercenaryEntry> Candidates { get; } = new();

        /// <summary>영입 후보를 뽑은 주 (0이면 아직 안 뽑음)</summary>
        public int CandidatesWeek { get; set; }
    }
}
