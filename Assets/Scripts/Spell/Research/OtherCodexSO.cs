using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace Mage
{
    /// <summary>남의 코덱스 하나 (다른 마법사가 적은 주문 묶음): 실린 다중 룬 마법과 따로 실린 룬 (계열 원소 룬 같은). 주문을 이루는 룬은 적지 않아도 실림 (ResearchService.RunesOf). 연구 탭에서 룬·주문을 따로 공부해 내 코덱스에 옮겨 적음</summary>
    [CreateAssetMenu(fileName = "OtherCodex", menuName = "Mage/Other Codex")]
    public sealed class OtherCodexSO : ScriptableObject
    {
        /// <summary>바뀌지 않는 id (fire_novice, wandering_mage …)</summary>
        [SerializeField] string _id;

        /// <summary>코덱스 이름 (OtherCodex 테이블 other_codex.{id}.name)</summary>
        [SerializeField] LocalizedString _name;

        /// <summary>실린 다중 룬 마법 (이 순서대로 연구 목록에 나옴)</summary>
        [SerializeField] List<SpellSO> _spells = new();

        /// <summary>주문 룬 말고 따로 실린 룬 (계열 원소 룬 같은. 주문을 이루는 룬은 안 적어도 됨)</summary>
        [SerializeField] List<RuneSO> _runes = new();

        /// <summary>바뀌지 않는 id</summary>
        public string Id => _id;

        /// <summary>코덱스 이름</summary>
        public LocalizedString Name => _name;

        /// <summary>실린 다중 룬 마법</summary>
        public IReadOnlyList<SpellSO> Spells => _spells;

        /// <summary>따로 실린 룬 (주문 룬은 빠짐)</summary>
        public IReadOnlyList<RuneSO> ExtraRunes => _runes;
    }
}
