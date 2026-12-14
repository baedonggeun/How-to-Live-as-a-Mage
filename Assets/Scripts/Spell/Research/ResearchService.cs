using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;

namespace Mage
{
    /// <summary>연구 캡슐 (MonoBehaviour 아님. 전초기지·숲 상태가 만들어 코덱스에 넘김): 연구 판 데이터와 룬·남의 코덱스 목록을 받아 가진 남의 코덱스, 코덱스에 실린 룬(주문을 이루는 룬 + 따로 실린 룬, 룬 목록 순서), 보상 코덱스 주기(안 가진 것 중 무작위)와 줄 게 남았는지, 캐릭터 생성 때 고른 코덱스 넣기, 오늘 공부할 수 있는지(하루에 한 번, 쌓이지 않음), 룬·주문마다 공부 횟수((룬 수 + 1) × 2, 임시)·인정받은 수·지금 읽을 부분 글(연구 글을 문장 끝에서 나눔)·배우는 데 모자란 룬(다중 룬 마법은 그 룬을 다 알아야), 따라 그리기 통과로 한 부분 인정(다 배우면 RuneLearned·SpellLearned로 알림)을 맡음. 익혔는지 보는 일·내 코덱스에 옮겨 적는 일은 코덱스 캡슐과 상태가 함</summary>
    public sealed partial class ResearchService
    {
        /// <summary>룬 주문의 룬 수 (공부 횟수 계산)</summary>
        const int RuneSpellRuneCount = 1;

        /// <summary>연구 판 데이터</summary>
        readonly ResearchEntry _data;

        /// <summary>룬 전부 (DataManager 순서. 코덱스에 실린 룬을 이 순서로 줌)</summary>
        readonly IReadOnlyList<RuneSO> _runes;

        /// <summary>남의 코덱스 전부 (DataManager 순서. 보상 코덱스를 여기서 뽑음)</summary>
        readonly IReadOnlyList<OtherCodexSO> _codices;

        /// <summary>오늘 날짜를 주는 함수</summary>
        readonly Func<int> _today;

        /// <summary>오늘 공부할 수 있는지 (오늘 아직 인정받은 부분이 없음)</summary>
        public bool StudyReady => _today() > _data.StudiedDay;

        /// <summary>줄 보상 코덱스가 남았는지 (안 가진 남의 코덱스가 있음. 게시판 카드의 보상 글)</summary>
        public bool CanGiveReward => _codices.Any(codex => codex != null && !_data.Codices.Contains(codex));

        /// <summary>룬을 다 배움 (배운 룬. 상태가 내 코덱스에 옮겨 적음)</summary>
        public event Action<RuneSO> RuneLearned;

        /// <summary>다중 룬 마법을 다 배움 (배운 마법. 상태가 내 코덱스에 옮겨 적음)</summary>
        public event Action<SpellSO> SpellLearned;

        #region ResearchService - 연구 판 데이터·룬·남의 코덱스 목록·오늘 날짜를 주는 함수를 받음
        /// <param name="data">연구 판 데이터</param>
        /// <param name="runes">룬 전부 (DataManager 순서)</param>
        /// <param name="codices">남의 코덱스 전부 (보상 코덱스를 뽑을 곳)</param>
        /// <param name="today">오늘 날짜를 주는 함수</param>
        public ResearchService(ResearchEntry data, IReadOnlyList<RuneSO> runes, IReadOnlyList<OtherCodexSO> codices, Func<int> today)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _runes = runes ?? throw new ArgumentNullException(nameof(runes));
            _codices = codices ?? throw new ArgumentNullException(nameof(codices));
            _today = today ?? throw new ArgumentNullException(nameof(today));
        }
        #endregion

        #region OwnedCodices - 가진 남의 코덱스 (얻은 순서, 복사본)
        public OtherCodexSO[] OwnedCodices() => _data.Codices.ToArray();
        #endregion

        #region RunesOf - 그 코덱스에 실린 룬: 주문을 이루는 룬 + 따로 실린 룬 (룬 목록 순서, 겹침 없이)
        /// <param name="codex">남의 코덱스</param>
        public RuneSO[] RunesOf(OtherCodexSO codex) => RunesOf(codex, _runes);
        #endregion

        #region RunesOf - 그 코덱스에 실린 룬: 주문을 이루는 룬 + 따로 실린 룬 (받은 룬 목록 순서, 겹침 없이. 캐릭터 생성 툴팁도 씀)
        /// <param name="codex">남의 코덱스</param>
        /// <param name="runes">룬 전부 (이 순서로 줌)</param>
        public static RuneSO[] RunesOf(OtherCodexSO codex, IReadOnlyList<RuneSO> runes)
        {
            if (codex == null || runes == null) return Array.Empty<RuneSO>();
            // 실린 룬 (차례는 아래에서 룬 목록대로)
            var inCodex = new HashSet<RuneSO>();
            foreach (RuneSO rune in codex.ExtraRunes)
                if (rune != null) inCodex.Add(rune);
            foreach (SpellSO spell in codex.Spells)
                if (spell != null)
                    foreach (RuneSO rune in spell.Runes)
                        if (rune != null) inCodex.Add(rune);
            return runes.Where(rune => rune != null && inCodex.Contains(rune)).ToArray();
        }
        #endregion

        #region StudyCount - 룬 주문을 다 배우는 데 필요한 공부 횟수 ((룬 수 1 + 1) × 2 = 4번, 임시)
        /// <param name="rune">룬</param>
        public static int StudyCount(RuneSO rune) => (RuneSpellRuneCount + 1) * 2;
        #endregion

        #region StudyCount - 다중 룬 마법을 다 배우는 데 필요한 공부 횟수 ((룬 수 + 1) × 2, 임시. 2룬 마법 6번, 3룬 마법 8번)
        /// <param name="spell">다중 룬 마법</param>
        public static int StudyCount(SpellSO spell) => (spell.Runes.Count + 1) * 2;
        #endregion

        #region Studied - 그 룬에서 인정받은 공부 수 (안 했거나 다 배웠으면 0)
        /// <param name="rune">룬</param>
        public int Studied(RuneSO rune) => rune != null && _data.RuneStudied.TryGetValue(rune, out int studied) ? studied : 0;
        #endregion

        #region Studied - 그 다중 룬 마법에서 인정받은 공부 수 (안 했거나 다 배웠으면 0)
        /// <param name="spell">다중 룬 마법</param>
        public int Studied(SpellSO spell) => spell != null && _data.SpellStudied.TryGetValue(spell, out int studied) ? studied : 0;
        #endregion

        #region PartText - 지금 읽을 부분 글 (지금 언어): 연구 글을 문장 끝에서 공부 횟수만큼 나눈 것 중 인정받은 다음 부분 (연구 글이 비면 빈 글)
        /// <param name="research">연구 글 (룬·마법의 Research)</param>
        /// <param name="count">공부 횟수</param>
        /// <param name="studied">인정받은 공부 수</param>
        public static string PartText(LocalizedString research, int count, int studied)
        {
            if (research == null || research.IsEmpty) return string.Empty;
            // 나눈 연구 글
            string[] parts = ResearchTextCalculator.Split(research.GetLocalizedString(), count);
            return parts[Mathf.Clamp(studied, 0, parts.Length - 1)];
        }
        #endregion

        #region MissingRunes - 다중 룬 마법을 배우는 데 모자란 룬 (안 익힌 룬, 주문 룬 순서·겹침 없이)
        /// <param name="spell">다중 룬 마법</param>
        /// <param name="learned">익힌 룬 (코덱스 캡슐)</param>
        public static List<RuneSO> MissingRunes(SpellSO spell, ICollection<RuneSO> learned)
        {
            // 모자란 룬
            var missing = new List<RuneSO>();
            if (spell == null || learned == null) return missing;
            foreach (RuneSO rune in spell.Runes)
                if (rune != null && !learned.Contains(rune) && !missing.Contains(rune)) missing.Add(rune);
            return missing;
        }
        #endregion

        #region Give - 남의 코덱스를 가짐 (캐릭터 생성의 첫 획득 코덱스·보상). 이미 가졌거나 비었으면 그대로. 새로 가졌으면 true
        /// <param name="codex">남의 코덱스</param>
        public bool Give(OtherCodexSO codex)
        {
            if (codex == null || _data.Codices.Contains(codex)) return false;
            _data.Codices.Add(codex);
            return true;
        }
        #endregion

        #region GiveReward - 보상 코덱스 하나를 받음 (안 가진 남의 코덱스 중 무작위). 받은 코덱스 (줄 게 없으면 null)
        public OtherCodexSO GiveReward()
        {
            // 줄 수 있는 코덱스
            OtherCodexSO[] pool = _codices.Where(codex => codex != null && !_data.Codices.Contains(codex)).ToArray();
            if (pool.Length == 0) return null;
            // 받은 코덱스
            OtherCodexSO picked = pool[UnityEngine.Random.Range(0, pool.Length)];
            _data.Codices.Add(picked);
            return picked;
        }
        #endregion

        #region StudyRune - 따라 그리기를 통과해 그 룬의 다음 부분을 인정받음 (오늘 아직 공부 안 했고 가진 코덱스에 실린 룬일 때만). 다 배웠으면 RuneLearned로 알림. 인정받았으면 true
        /// <param name="rune">공부한 룬</param>
        public bool StudyRune(RuneSO rune)
        {
            if (rune == null || !StudyReady || !_data.Codices.Any(codex => RunesOf(codex).Contains(rune))) return false;
            _data.StudiedDay = _today();
            // 인정 뒤 인정 수
            int studied = Studied(rune) + 1;
            if (studied < StudyCount(rune))
            {
                _data.RuneStudied[rune] = studied;
                return true;
            }
            _data.RuneStudied.Remove(rune);
            RuneLearned?.Invoke(rune);
            return true;
        }
        #endregion

        #region StudySpell - 따라 그리기를 통과해 그 다중 룬 마법의 다음 부분을 인정받음 (오늘 아직 공부 안 했고 가진 코덱스에 실렸고 룬을 다 알 때만). 다 배웠으면 SpellLearned로 알림. 인정받았으면 true
        /// <param name="spell">공부한 다중 룬 마법</param>
        /// <param name="learnedRunes">익힌 룬 (코덱스 캡슐)</param>
        public bool StudySpell(SpellSO spell, ICollection<RuneSO> learnedRunes)
        {
            if (spell == null || !StudyReady || !_data.Codices.Any(codex => codex.Spells.Contains(spell)) || MissingRunes(spell, learnedRunes).Count > 0) return false;
            _data.StudiedDay = _today();
            // 인정 뒤 인정 수
            int studied = Studied(spell) + 1;
            if (studied < StudyCount(spell))
            {
                _data.SpellStudied[spell] = studied;
                return true;
            }
            _data.SpellStudied.Remove(spell);
            SpellLearned?.Invoke(spell);
            return true;
        }
        #endregion
    }
}
