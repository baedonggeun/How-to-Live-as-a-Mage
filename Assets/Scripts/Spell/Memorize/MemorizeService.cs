using System;

namespace Mage
{
    /// <summary>메모라이즈 결과</summary>
    public enum MemorizeResult
    {
        /// <summary>빈 칸 맨 앞에 넣음</summary>
        Done,

        /// <summary>칸이 다 참 (한 칸을 비워야 함)</summary>
        Full,

        /// <summary>이미 메모라이즈한 주문</summary>
        Duplicate,

        /// <summary>오늘 메모라이즈 기회가 없음</summary>
        NoChance,
    }

    /// <summary>메모라이즈 캡슐 (MonoBehaviour 아님. 상태가 만들어 메모라이즈 칸 줄에 넘김): 단축키 칸 11개에 주문을 넣고 빼고 자리를 바꿈. 자고 일어나면 그날 기회 1번 (상태가 GrantChance, 새 판은 첫날 기회), 칸을 처음 바꾸면 기회를 쓰고 코덱스를 덮을 때까지 계속 바꿀 수 있음 (상태가 EndEditing). 그날이 지나면 안 쓴 기회는 사라짐. 같은 주문은 한 칸에만</summary>
    public sealed partial class MemorizeService
    {
        /// <summary>메모라이즈 판 데이터</summary>
        readonly MemorizeEntry _data;

        /// <summary>오늘 날짜를 묻는 함수 (기회가 오늘 것인지)</summary>
        readonly Func<int> _today;

        /// <summary>기회를 써서 칸을 바꾸는 중인지 (코덱스를 덮으면 끝)</summary>
        bool _editing;

        /// <summary>칸 수</summary>
        public int SlotCount => MemorizeEntry.SlotCount;

        /// <summary>오늘 안 쓴 기회가 있는지</summary>
        public bool HasChance => _data.ChanceDay > 0 && _data.ChanceDay == _today();

        /// <summary>기회를 써서 칸을 바꾸는 중인지</summary>
        public bool IsEditing => _editing;

        /// <summary>지금 칸을 바꿀 수 있는지 (바꾸는 중이거나 오늘 기회가 있음)</summary>
        public bool CanEdit => _editing || HasChance;

        /// <summary>칸이 바뀜 (넣기·비우기·자리 바꾸기). 메모라이즈 칸 줄이 다시 그림</summary>
        public event Action Changed;

        #region MemorizeService - 메모라이즈 판 데이터와 오늘 날짜를 묻는 함수를 받음
        /// <param name="data">메모라이즈 판 데이터</param>
        /// <param name="today">오늘 날짜를 묻는 함수 (1일부터)</param>
        public MemorizeService(MemorizeEntry data, Func<int> today)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _today = today ?? throw new ArgumentNullException(nameof(today));
        }
        #endregion

        #region TryGet - 칸의 주문 (다중 룬 마법이나 룬 주문의 룬 중 하나). 빈 칸이나 칸 밖이면 false
        /// <param name="index">칸 번호 (0 = `, 1~9 = 1~9, 10 = 0)</param>
        /// <param name="spell">칸의 다중 룬 마법 (룬 주문·빈 칸이면 null)</param>
        /// <param name="rune">칸의 룬 주문의 룬 (다중 룬 마법·빈 칸이면 null)</param>
        public bool TryGet(int index, out SpellSO spell, out RuneSO rune)
        {
            spell = null;
            rune = null;
            if (index < 0 || index >= MemorizeEntry.SlotCount) return false;
            spell = _data.Spells[index];
            rune = _data.Runes[index];
            return spell != null || rune != null;
        }
        #endregion

        #region Memorize - 그린 주문을 빈 칸 맨 앞에 넣음 (처음 바꾸면 기회를 씀). 기회가 없거나 이미 넣었거나 칸이 다 찼으면 안 넣고 그 까닭
        /// <param name="spell">그린 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">그린 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public MemorizeResult Memorize(SpellSO spell, RuneSO rune)
        {
            if (spell == null && rune == null) throw new ArgumentException("메모라이즈할 주문이 없음");
            if (!CanEdit) return MemorizeResult.NoChance;
            if (IndexOf(spell, rune) >= 0) return MemorizeResult.Duplicate;
            // 빈 칸 맨 앞
            int empty = IndexOf(null, null);
            if (empty < 0) return MemorizeResult.Full;
            UseChance();
            _data.Spells[empty] = spell;
            _data.Runes[empty] = spell != null ? null : rune;
            Changed?.Invoke();
            return MemorizeResult.Done;
        }
        #endregion

        #region Clear - 칸을 비움 (메모라이즈 취소, 처음 바꾸면 기회를 씀). 바꿀 수 없거나 빈 칸이면 false
        /// <param name="index">비울 칸 번호</param>
        public bool Clear(int index)
        {
            if (!CanEdit || !TryGet(index, out _, out _)) return false;
            UseChance();
            _data.Spells[index] = null;
            _data.Runes[index] = null;
            Changed?.Invoke();
            return true;
        }
        #endregion

        #region Swap - 두 칸 자리를 바꿈 (빈 칸으로 옮기기도, 처음 바꾸면 기회를 씀). 바꿀 수 없거나 같은 칸·칸 밖·옮길 칸이 비었으면 false
        /// <param name="from">옮길 칸 번호</param>
        /// <param name="to">놓을 칸 번호</param>
        public bool Swap(int from, int to)
        {
            if (!CanEdit || from == to || to < 0 || to >= MemorizeEntry.SlotCount || !TryGet(from, out _, out _)) return false;
            UseChance();
            (_data.Spells[from], _data.Spells[to]) = (_data.Spells[to], _data.Spells[from]);
            (_data.Runes[from], _data.Runes[to]) = (_data.Runes[to], _data.Runes[from]);
            Changed?.Invoke();
            return true;
        }
        #endregion

        #region ResultKey - 메모라이즈 결과 토스트 키 (Codex 테이블, {0} 주문 이름. 상태가 토스트를 띄움)
        /// <param name="result">메모라이즈 결과</param>
        public static string ResultKey(MemorizeResult result) => result switch
        {
            MemorizeResult.Done => "codex.memorize.done",
            MemorizeResult.Full => "codex.memorize.full",
            MemorizeResult.Duplicate => "codex.memorize.duplicate",
            _ => "codex.memorize.no_chance",
        };
        #endregion

        #region GrantChance - 자고 일어난 날 기회 1번 (안 쓴 어제 기회는 사라짐)
        /// <param name="day">자고 일어난 날</param>
        public void GrantChance(int day) => _data.ChanceDay = day;
        #endregion

        #region EndEditing - 코덱스를 덮음: 바꾸기를 끝냄 (기회를 썼으면 오늘은 더 못 바꿈)
        public void EndEditing() => _editing = false;
        #endregion

        #region UseChance - 처음 바꿀 때 오늘 기회를 쓰고 바꾸는 중으로 (이미 바꾸는 중이면 그대로)
        void UseChance()
        {
            if (_editing) return;
            _editing = true;
            _data.ChanceDay = 0;
        }
        #endregion

        #region IndexOf - 그 주문이 든 칸 번호 (둘 다 null이면 빈 칸 맨 앞). 없으면 -1
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 무시)</param>
        int IndexOf(SpellSO spell, RuneSO rune)
        {
            // 칸에 든 룬 (다중 룬 마법이면 비움)
            RuneSO stored = spell != null ? null : rune;
            for (int i = 0; i < MemorizeEntry.SlotCount; i++)
                if (_data.Spells[i] == spell && _data.Runes[i] == stored) return i;
            return -1;
        }
        #endregion
    }
}
