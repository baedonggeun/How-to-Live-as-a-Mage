using System;
using UnityEngine.Localization;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>가진 연구 하나 ('{주문 이름} 연구', 남의 연구가 담긴 아이템): 룬 주문 연구면 룬, 다중 룬 마법 연구면 마법 (둘 중 하나), 공부해서 인정받은 부분 수. ResearchService만 만들고 고침</summary>
    public sealed class ResearchItemEntry
    {
        /// <summary>룬 주문 연구의 룬 (다중 룬 마법 연구면 null)</summary>
        public RuneSO Rune { get; }

        /// <summary>다중 룬 마법 연구의 마법 (룬 주문 연구면 null)</summary>
        public SpellSO Spell { get; }

        /// <summary>인정받은 부분 수 (0부터, 공부 횟수가 되면 다 배움)</summary>
        public int Studied { get; set; }

        /// <summary>주문에 쓰인 룬 수 (룬 주문 1, 다중 룬 마법은 그 룬 수)</summary>
        public int RuneCount => Runes.Count;

        /// <summary>따라 그릴 주문 룬 (룬 주문은 그 룬 하나, 다중 룬 마법은 그 룬들)</summary>
        public IReadOnlyList<RuneSO> Runes { get; }

        /// <summary>연구 글 (그 룬·마법의 연구 글)</summary>
        public LocalizedString Text => Spell != null ? Spell.Research : Rune.Research;

        #region ResearchItemEntry - 룬과 마법 중 하나만 받아 만듦 (인정 0)
        /// <param name="rune">룬 주문 연구의 룬 (다중 룬 마법 연구면 null)</param>
        /// <param name="spell">다중 룬 마법 연구의 마법 (룬 주문 연구면 null)</param>
        public ResearchItemEntry(RuneSO rune, SpellSO spell)
        {
            if ((rune == null) == (spell == null)) throw new ArgumentException("룬과 마법 중 하나만 넣어야 함");
            Rune = rune;
            Spell = spell;
            Runes = spell != null ? spell.Runes : new[] { rune };
        }
        #endregion
    }
}
