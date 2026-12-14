namespace Mage
{
    /// <summary>메모라이즈 판 데이터 (RunEntry가 씬을 넘어 들고 다님, MemorizeService만 만짐): 단축키 칸 11개 (칸마다 다중 룬 마법이나 룬 주문의 룬 중 하나, 빈 칸은 둘 다 null)와 메모라이즈 기회가 있는 날</summary>
    public sealed class MemorizeEntry
    {
        /// <summary>단축키 칸 수 (` 1~9 0. 레벨별 칸 수를 정할 때까지 11칸 다)</summary>
        public const int SlotCount = 11;

        /// <summary>칸마다 다중 룬 마법 (룬 주문·빈 칸이면 null)</summary>
        public SpellSO[] Spells { get; } = new SpellSO[SlotCount];

        /// <summary>칸마다 룬 주문의 룬 (다중 룬 마법·빈 칸이면 null)</summary>
        public RuneSO[] Runes { get; } = new RuneSO[SlotCount];

        /// <summary>메모라이즈 기회가 있는 날 (자고 일어난 날. 0이면 없음. 새 판은 첫날 기회)</summary>
        public int ChanceDay { get; set; } = 1;
    }
}
