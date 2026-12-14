using System.Collections.Generic;

namespace Mage
{
    /// <summary>코덱스 판 데이터 (RunEntry가 씬을 넘어 들고 다님). CodexService만 만짐 (디버그 판은 RunEntry.CreateDebug가 처음에 채움)</summary>
    public sealed partial class CodexEntry
    {
        /// <summary>익힌 룬 (캐릭터 생성에서 1단계 룬 전부 + 고른 2단계 룬). 코덱스 룬 주문 장·연구가 씀</summary>
        public List<RuneSO> LearnedRunes { get; } = new();

        /// <summary>코덱스에 등록한 다중 룬 마법 (연구를 다 공부함. 배운 순서)</summary>
        public List<SpellSO> CollectedSpells { get; } = new();
    }
}
