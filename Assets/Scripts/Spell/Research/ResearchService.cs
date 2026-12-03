using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>연구 캡슐 (MonoBehaviour 아님. HubState가 만들어 책상 코덱스에 넘김): 연구 판 데이터와 룬·다중 룬 마법 목록을 받아 보상 연구 주기(모르는·안 가진·연구 글 있는 것 중 무작위)와 줄 게 남았는지, 오늘 공부할 수 있는지(하루에 한 번, 쌓이지 않음), 연구마다 공부 횟수((룬 수 + 1) × 2, 임시)·이름·지금 읽을 부분 글(연구 글을 문장 끝에서 횟수만큼 나눔)·배우는 데 모자란 룬(다중 룬 마법은 그 룬을 다 알아야), 따라 그리기 통과로 한 부분 인정(다 배우면 목록에서 빼고 Learned로 알림)을 맡음. 코덱스에 넣는 일은 상태가 함</summary>
    public sealed partial class ResearchService
    {
        /// <summary>연구 이름 키 ({0} 마법 이름 또는 룬 이름: '화염구 연구', '불 연구')</summary>
        const string NameKey = "codex.research.name";

        /// <summary>코덱스 문구 테이블 (연구 이름)</summary>
        static readonly TableReference Table = "Codex";

        /// <summary>연구 판 데이터</summary>
        readonly ResearchEntry _data;

        /// <summary>룬 전부 (DataManager 순서)</summary>
        readonly IReadOnlyList<RuneSO> _runes;

        /// <summary>다중 룬 마법 전부 (DataManager 순서)</summary>
        readonly IReadOnlyList<SpellSO> _spells;

        /// <summary>오늘 날짜를 주는 함수</summary>
        readonly Func<int> _today;

        /// <summary>오늘 공부할 수 있는지 (오늘 아직 인정받은 부분이 없음)</summary>
        public bool StudyReady => _today() > _data.StudiedDay;

        /// <summary>가진 연구 (받은 순서, 복사본)</summary>
        public ResearchItemEntry[] Items => _data.Items.ToArray();

        /// <summary>연구를 다 배움 (배운 연구. 이미 목록에서 빠짐. 상태가 코덱스에 넣음)</summary>
        public event Action<ResearchItemEntry> Learned;

        #region ResearchService - 연구 판 데이터·룬·다중 룬 마법 목록·오늘 날짜를 주는 함수를 받음
        /// <param name="data">연구 판 데이터</param>
        /// <param name="runes">룬 전부</param>
        /// <param name="spells">다중 룬 마법 전부</param>
        /// <param name="today">오늘 날짜를 주는 함수</param>
        public ResearchService(ResearchEntry data, IReadOnlyList<RuneSO> runes, IReadOnlyList<SpellSO> spells, Func<int> today)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _runes = runes ?? throw new ArgumentNullException(nameof(runes));
            _spells = spells ?? throw new ArgumentNullException(nameof(spells));
            _today = today ?? throw new ArgumentNullException(nameof(today));
        }
        #endregion

        #region StudyCount - 그 연구를 다 배우는 데 필요한 공부 횟수 ((룬 수 + 1) × 2, 임시. 룬 주문 4번, 3룬 마법 8번)
        /// <param name="item">연구</param>
        public static int StudyCount(ResearchItemEntry item) => (item.RuneCount + 1) * 2;
        #endregion

        #region SubjectName - 연구한 주문 이름 (지금 언어. 다중 룬 마법은 마법 이름, 룬 주문은 룬 이름)
        /// <param name="item">연구</param>
        public static string SubjectName(ResearchItemEntry item) => item.Spell != null ? item.Spell.Name.GetLocalizedString() : item.Rune.Name.GetLocalizedString();
        #endregion

        #region NameOf - 연구 이름 (지금 언어): '{주문 이름} 연구'
        /// <param name="item">연구</param>
        public static string NameOf(ResearchItemEntry item) => new LocalizedString(Table, NameKey).GetLocalizedString(SubjectName(item));
        #endregion

        #region PartText - 그 연구에서 지금 읽을 부분 글 (지금 언어): 연구 글을 문장 끝에서 공부 횟수만큼 나눈 것 중 인정받은 다음 부분
        /// <param name="item">연구</param>
        public static string PartText(ResearchItemEntry item)
        {
            // 나눈 연구 글
            string[] parts = ResearchTextCalculator.Split(item.Text.GetLocalizedString(), StudyCount(item));
            return parts[Mathf.Clamp(item.Studied, 0, parts.Length - 1)];
        }
        #endregion

        #region MissingRunes - 배우는 데 모자란 룬 (다중 룬 마법 연구에서 안 익힌 룬, 그림 부분 순서·겹침 없이. 룬 주문 연구는 늘 빔)
        /// <param name="item">연구</param>
        /// <param name="learned">익힌 룬 (코덱스 캡슐)</param>
        public static List<RuneSO> MissingRunes(ResearchItemEntry item, ICollection<RuneSO> learned)
        {
            // 모자란 룬
            var missing = new List<RuneSO>();
            if (item.Spell == null) return missing;
            foreach (SpellPartEntry part in item.Spell.Parts)
                if (part.Rune != null && !learned.Contains(part.Rune) && !missing.Contains(part.Rune)) missing.Add(part.Rune);
            return missing;
        }
        #endregion

        #region GiveReward - 보상 연구 하나를 받음: magic이면 다중 룬 마법 연구를 먼저 찾고 없으면 룬 주문 연구, 아니면 룬 주문 연구만 (코덱스에 없고·안 가졌고·연구 글이 있는 것 중 무작위). 받은 연구 (줄 게 없으면 null)
        /// <param name="magic">다중 룬 마법 연구를 먼저 줄지 (어려운 의뢰)</param>
        /// <param name="learnedRunes">익힌 룬 (코덱스 캡슐)</param>
        /// <param name="collectedSpells">등록한 다중 룬 마법 (코덱스 캡슐)</param>
        public ResearchItemEntry GiveReward(bool magic, ICollection<RuneSO> learnedRunes, ICollection<SpellSO> collectedSpells)
        {
            if (learnedRunes == null) throw new ArgumentNullException(nameof(learnedRunes));
            if (collectedSpells == null) throw new ArgumentNullException(nameof(collectedSpells));
            // 받은 연구
            ResearchItemEntry item = magic
                ? PickSpell(collectedSpells) ?? PickRune(learnedRunes)
                : PickRune(learnedRunes);
            if (item != null) _data.Items.Add(item);
            return item;
        }
        #endregion

        #region CanGiveRune - 줄 룬 주문 연구가 남았는지 (게시판 카드의 보상 글)
        /// <param name="learnedRunes">익힌 룬 (코덱스 캡슐)</param>
        public bool CanGiveRune(ICollection<RuneSO> learnedRunes) => PickRune(learnedRunes) != null;
        #endregion

        #region CanGiveMagic - 줄 다중 룬 마법 연구가 남았는지 (게시판 카드의 보상 글)
        /// <param name="collectedSpells">등록한 다중 룬 마법 (코덱스 캡슐)</param>
        public bool CanGiveMagic(ICollection<SpellSO> collectedSpells) => PickSpell(collectedSpells) != null;
        #endregion

        #region Study - 따라 그리기를 통과해 그 연구의 다음 부분을 인정받음 (오늘 아직 공부 안 했고 가진 연구이고 룬이 다 있을 때만). 다 배웠으면 목록에서 빼고 Learned로 알림. 인정받았으면 true
        /// <param name="item">공부한 연구</param>
        /// <param name="learnedRunes">익힌 룬 (코덱스 캡슐)</param>
        public bool Study(ResearchItemEntry item, ICollection<RuneSO> learnedRunes)
        {
            if (item == null || !StudyReady || !_data.Items.Contains(item) || MissingRunes(item, learnedRunes).Count > 0) return false;
            _data.StudiedDay = _today();
            item.Studied++;
            if (item.Studied < StudyCount(item)) return true;
            _data.Items.Remove(item);
            Learned?.Invoke(item);
            return true;
        }
        #endregion

        #region PickRune - 줄 수 있는 룬 주문 연구 하나 (모르고·안 가졌고·연구 글이 있는 룬 중 무작위, 없으면 null)
        /// <param name="learned">익힌 룬</param>
        ResearchItemEntry PickRune(ICollection<RuneSO> learned)
        {
            // 줄 수 있는 룬
            var pool = new List<RuneSO>();
            foreach (RuneSO rune in _runes)
                if (rune != null && !learned.Contains(rune) && !_data.Items.Exists(item => item.Rune == rune) && !rune.Research.IsEmpty) pool.Add(rune);
            return pool.Count > 0 ? new ResearchItemEntry(pool[UnityEngine.Random.Range(0, pool.Count)], null) : null;
        }
        #endregion

        #region PickSpell - 줄 수 있는 다중 룬 마법 연구 하나 (등록 안 했고·안 가졌고·연구 글이 있는 마법 중 무작위, 없으면 null. 룬을 다 몰라도 줌: 읽기만)
        /// <param name="collected">등록한 다중 룬 마법</param>
        ResearchItemEntry PickSpell(ICollection<SpellSO> collected)
        {
            // 줄 수 있는 마법
            var pool = new List<SpellSO>();
            foreach (SpellSO spell in _spells)
                if (spell != null && !collected.Contains(spell) && !_data.Items.Exists(item => item.Spell == spell) && !spell.Research.IsEmpty) pool.Add(spell);
            return pool.Count > 0 ? new ResearchItemEntry(null, pool[UnityEngine.Random.Range(0, pool.Count)]) : null;
        }
        #endregion
    }
}
