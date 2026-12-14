using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>코덱스 캡슐 (MonoBehaviour 아님. 상태가 만들어 책상·손에 든 코덱스·메뉴 주문 도감에 넘김): 코덱스 판 데이터와 다중 룬 마법·룬 목록을 받아 익힌 룬·등록한 마법을 알려 줌. 다중 룬 마법은 공부로 배워 등록해야 코덱스에 나옴. 캐릭터 생성에서 익힐 룬을 정함. 연구를 다 배우면 룬을 익히거나 마법을 등록 (토스트는 상태). 룬 주문 이름('불 룬 주문')도 여기서</summary>
    public sealed partial class CodexService
    {
        /// <summary>룬 주문 이름 키 ({0} 룬 이름)</summary>
        const string RuneSpellKey = "codex.rune_spell";

        /// <summary>코덱스 문구 테이블</summary>
        static readonly TableReference Table = "Codex";

        /// <summary>코덱스 판 데이터</summary>
        readonly CodexEntry _data;

        /// <summary>다중 룬 마법 전부 (DataManager 순서)</summary>
        readonly IReadOnlyList<SpellSO> _spells;

        /// <summary>룬 전부 (DataManager 순서)</summary>
        readonly IReadOnlyList<RuneSO> _runes;

        #region CodexService - 코덱스 판 데이터·다중 룬 마법·룬 목록을 받음
        /// <param name="data">코덱스 판 데이터</param>
        /// <param name="spells">다중 룬 마법 전부 (DataManager 순서)</param>
        /// <param name="runes">룬 전부 (DataManager 순서)</param>
        public CodexService(CodexEntry data, IReadOnlyList<SpellSO> spells, IReadOnlyList<RuneSO> runes)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _spells = spells ?? throw new ArgumentNullException(nameof(spells));
            _runes = runes ?? throw new ArgumentNullException(nameof(runes));
        }
        #endregion

        #region RuneSpellName - 룬 주문 이름 (지금 언어, '불 룬 주문')
        /// <param name="rune">룬</param>
        public static string RuneSpellName(RuneSO rune) =>
            rune != null ? new LocalizedString(Table, RuneSpellKey).GetLocalizedString(rune.Name.GetLocalizedString()) : string.Empty;
        #endregion

        #region LearnedRunes - 익힌 룬 (룬 목록 순서, 복사본)
        public RuneSO[] LearnedRunes() => _runes.Where(rune => rune != null && _data.LearnedRunes.Contains(rune)).ToArray();
        #endregion

        #region CollectedSpells - 등록한 다중 룬 마법 (다중 룬 마법 목록 순서, 복사본)
        public SpellSO[] CollectedSpells() => _spells.Where(spell => spell != null && _data.CollectedSpells.Contains(spell)).ToArray();
        #endregion

        #region CollectedSpellsInRegisterOrder - 등록한 다중 룬 마법 (등록 순서, 복사본. 메뉴 주문 도감 탭)
        public SpellSO[] CollectedSpellsInRegisterOrder() => _data.CollectedSpells.Where(spell => spell != null).ToArray();
        #endregion

        #region LearnRune - 연구로 다 배운 룬을 익힘 (이미 익혔으면 그대로). 새로 익혔으면 true
        /// <param name="rune">익힐 룬</param>
        public bool LearnRune(RuneSO rune)
        {
            if (rune == null || _data.LearnedRunes.Contains(rune)) return false;
            _data.LearnedRunes.Add(rune);
            return true;
        }
        #endregion

        #region RegisterSpell - 연구로 다 배운 다중 룬 마법을 등록 (이미 등록했으면 그대로). 새로 등록했으면 true
        /// <param name="spell">등록할 마법</param>
        public bool RegisterSpell(SpellSO spell)
        {
            if (spell == null || _data.CollectedSpells.Contains(spell)) return false;
            _data.CollectedSpells.Add(spell);
            return true;
        }
        #endregion

        #region SetLearned - 익힌 룬을 이 룬들로 바꿈 (빈 칸은 건너뜀. 캐릭터 생성)
        /// <param name="runes">익힐 룬</param>
        public void SetLearned(IEnumerable<RuneSO> runes)
        {
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            _data.LearnedRunes.Clear();
            foreach (RuneSO rune in runes)
                if (rune != null) _data.LearnedRunes.Add(rune);
        }
        #endregion
    }
}