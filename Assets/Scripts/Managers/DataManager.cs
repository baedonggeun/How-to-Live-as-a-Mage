using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Mage
{
    /// <summary>정적 데이터 목록 담당 (룬·주문·몬스터·의뢰 SO). 지금은 룬만</summary>
    public sealed class DataManager : MonoSingleton<DataManager>
    {
        /// <summary>모든 룬 (Boot에서 연결. 이 순서대로 생성 화면 카드(2단계)·코덱스 룬 주문 장이 나옴)</summary>
        [SerializeField, FormerlySerializedAs("_elements")] RuneSO[] _runes;

        /// <summary>모든 룬 (연결 순서, 읽기 전용)</summary>
        public IReadOnlyList<RuneSO> Runes => _runes;

        /// <summary>로딩창 팁 전부 (Boot에서 연결)</summary>
        [SerializeField] TipSO[] _tips;

        /// <summary>로딩창 팁 전부 (연결 순서, 읽기 전용)</summary>
        public IReadOnlyList<TipSO> Tips => _tips;

        /// <summary>튜토리얼 전부 (Boot에서 연결. 이 순서대로 튜토리얼 탭 목록이 나옴)</summary>
        [SerializeField] TutorialSO[] _tutorials;

        /// <summary>튜토리얼 전부 (연결 순서, 읽기 전용)</summary>
        public IReadOnlyList<TutorialSO> Tutorials => _tutorials;

        /// <summary>용병 직업 전부 (Boot에서 연결. 영입 후보가 여기서 뽑힘)</summary>
        [SerializeField] JobSO[] _jobs;

        /// <summary>용병 직업 전부 (연결 순서, 읽기 전용)</summary>
        public IReadOnlyList<JobSO> Jobs => _jobs;

        /// <summary>의뢰 전부 (Boot에서 연결. 첫 칸이 첫 의뢰)</summary>
        [SerializeField] QuestSO[] _quests;

        /// <summary>의뢰 전부 (연결 순서, 읽기 전용)</summary>
        public IReadOnlyList<QuestSO> Quests => _quests;

        /// <summary>도감 주문 전부 (Boot에서 연결. 이 순서대로 코덱스 다중 룬 마법 장이 나옴)</summary>
        [SerializeField] SpellSO[] _spells;

        /// <summary>도감 주문 전부 (연결 순서, 읽기 전용)</summary>
        public IReadOnlyList<SpellSO> Spells => _spells;

        /// <summary>새 판에 등록해 주는 다중 룬 마법 (Boot에서 연결: 마나 탄·마나 회복. 도감 주문 목록에도 있어야 코덱스에 나옴)</summary>
        [SerializeField] SpellSO[] _starterSpells;

        /// <summary>새 판에 등록해 주는 다중 룬 마법 (연결 순서, 읽기 전용)</summary>
        public IReadOnlyList<SpellSO> StarterSpells => _starterSpells;

        /// <summary>남의 코덱스 전부 (Boot에서 연결. 의뢰 보상 코덱스를 여기서 뽑음)</summary>
        [SerializeField] OtherCodexSO[] _codices;

        /// <summary>남의 코덱스 전부 (연결 순서, 읽기 전용)</summary>
        public IReadOnlyList<OtherCodexSO> Codices => _codices;

        /// <summary>캐릭터 생성에서 고르는 첫 획득 코덱스 (Boot에서 연결: 계열 초급 코덱스. 이 순서대로 카드가 나옴. 남의 코덱스 목록에도 있어야 함)</summary>
        [SerializeField] OtherCodexSO[] _firstCodices;

        /// <summary>캐릭터 생성에서 고르는 첫 획득 코덱스 (연결 순서, 읽기 전용)</summary>
        public IReadOnlyList<OtherCodexSO> FirstCodices => _firstCodices;

        /// <summary>섬의 사는 자리 (Boot에서 연결. 생태계 캡슐에 넘김)</summary>
        [SerializeField] EcosystemSO _ecosystem;

        /// <summary>섬의 사는 자리</summary>
        public EcosystemSO Ecosystem => _ecosystem;

        /// <summary>시전 실패 사운드 (Boot에서 연결. 비면 무음. 지금은 쓰는 곳 없음: 마법진 칸 판정엔 실패가 없음)</summary>
        [SerializeField] SoundDataSO _castFailSound;

        /// <summary>시전 실패 사운드 (없으면 null)</summary>
        public SoundDataSO CastFailSound => _castFailSound;

        #region InitSingleton - 팁·튜토리얼·직업·의뢰·주문·시작 주문·남의 코덱스·첫 획득 코덱스 목록과 섬의 사는 자리 검사, 룬 목록 검사: 비었는지, 빈 칸, 빈 id, id 겹침, 룬 그림·결합 재료·띠 자리
        protected override void InitSingleton()
        {
            ValidateTips();
            ValidateTutorials();
            ValidateJobs();
            ValidateQuests();
            ValidateSpells();
            ValidateStarterSpells();
            ValidateCodices();
            ValidateFirstCodices();
            if (_ecosystem == null) Debug.LogError("[Data] 섬의 사는 자리 비어 있음. 전초기지와 섬에 못 들어감");
            if (_runes == null || _runes.Length == 0)
            {
                Debug.LogError("[Data] 룬 목록 비어 있음");
                _runes = Array.Empty<RuneSO>();
                return;
            }

            // 지금까지 본 id (대소문자 구분)
            var ids = new HashSet<string>(StringComparer.Ordinal);
            // 지금까지 본 띠 자리의 룬 (빈 자리는 null)
            var bands = new RuneSO[MagicCircleLayoutCalculator.BandCount];

            for (int i = 0; i < _runes.Length; i++)
            {
                // 검사할 룬
                RuneSO rune = _runes[i];
                if (rune == null)
                    Debug.LogError($"[Data] 룬 {i}번 칸 비어 있음");
                else if (string.IsNullOrWhiteSpace(rune.Id))
                    Debug.LogError($"[Data] {rune.name}의 id 비어 있음");
                else if (!ids.Add(rune.Id))
                    Debug.LogError($"[Data] 룬 id 겹침: {rune.Id} ({rune.name})");
                else
                    ValidateRuneShape(rune, bands);
            }
        }
        #endregion

        #region ValidateRuneShape - 룬 모양 검사: 그림 룬은 그림 획·띠 자리(0~22, 겹침 없음), 결합 룬은 재료(빈 칸·룬 목록에 없음)와 그림 없음
        /// <param name="rune">검사할 룬</param>
        /// <param name="bands">지금까지 본 띠 자리의 룬 (이 룬 자리를 채움)</param>
        void ValidateRuneShape(RuneSO rune, RuneSO[] bands)
        {
            if (rune.Materials.Count > 0)
            {
                if (rune.Strokes.Count > 0) Debug.LogError($"[Data] {rune.name}는 결합 룬인데 룬 그림도 있음");
                foreach (RuneSO material in rune.Materials)
                    if (material == null) Debug.LogError($"[Data] {rune.name}의 결합 재료 칸 비어 있음");
                    else if (Array.IndexOf(_runes, material) < 0) Debug.LogError($"[Data] {rune.name}의 결합 재료 {material.name}가 룬 목록에 없음");
                return;
            }
            if (rune.Strokes.Count == 0)
            {
                Debug.LogError($"[Data] {rune.name}의 룬 그림·결합 재료 둘 다 없음");
                return;
            }
            if (rune.Band < 0 || rune.Band >= bands.Length)
                Debug.LogError($"[Data] {rune.name}의 띠 자리 없음 ({rune.Band})");
            else if (bands[rune.Band] != null)
                Debug.LogError($"[Data] 띠 자리 겹침: {rune.Band} ({bands[rune.Band].name}, {rune.name})");
            else
                bands[rune.Band] = rune;
        }
        #endregion

        #region ValidateTips - 팁 목록 검사: 비었으면 경고(로딩창에 팁 없이 나옴), 빈 칸, 제목·본문 키 빔
        void ValidateTips()
        {
            if (_tips == null || _tips.Length == 0)
            {
                Debug.LogWarning("[Data] 팁 목록 비어 있음. 로딩창에 팁 없이 나옴");
                _tips = Array.Empty<TipSO>();
                return;
            }

            for (int i = 0; i < _tips.Length; i++)
            {
                // 검사할 팁
                TipSO tip = _tips[i];
                if (tip == null)
                    Debug.LogError($"[Data] 팁 {i}번 칸 비어 있음");
                else if (tip.Title.IsEmpty || tip.Body.IsEmpty)
                    Debug.LogError($"[Data] {tip.name}의 제목·본문 키 비어 있음");
            }
        }
        #endregion

        #region FindTutorial - id로 튜토리얼 찾기 (대소문자 구분). 없으면 null
        /// <param name="id">튜토리얼 id</param>
        public TutorialSO FindTutorial(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (TutorialSO tutorial in _tutorials)
                if (tutorial != null && string.Equals(tutorial.Id, id, StringComparison.Ordinal)) return tutorial;
            return null;
        }
        #endregion

        #region FindRune - id로 룬 찾기 (대소문자 구분). 없으면 null
        /// <param name="id">룬 id</param>
        public RuneSO FindRune(string id)
        {
            if (string.IsNullOrEmpty(id) || _runes == null) return null;
            foreach (RuneSO rune in _runes)
                if (rune != null && string.Equals(rune.Id, id, StringComparison.Ordinal)) return rune;
            return null;
        }
        #endregion

        #region ValidateJobs - 직업 목록 검사: 비었으면 에러(영입 후보가 안 나옴), 빈 칸, 빈 id, id 겹침, 이름·설명 키 빔
        void ValidateJobs()
        {
            if (_jobs == null || _jobs.Length == 0)
            {
                Debug.LogError("[Data] 직업 목록 비어 있음. 영입 후보가 안 나옴");
                _jobs = Array.Empty<JobSO>();
                return;
            }

            // 지금까지 본 id (대소문자 구분)
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _jobs.Length; i++)
            {
                // 검사할 직업
                JobSO job = _jobs[i];
                if (job == null)
                    Debug.LogError($"[Data] 직업 {i}번 칸 비어 있음");
                else if (string.IsNullOrWhiteSpace(job.Id))
                    Debug.LogError($"[Data] {job.name}의 id 비어 있음");
                else if (!ids.Add(job.Id))
                    Debug.LogError($"[Data] 직업 id 겹침: {job.Id} ({job.name})");
                else if (job.Name.IsEmpty || job.Description.IsEmpty)
                    Debug.LogError($"[Data] {job.name}의 이름·설명 키 비어 있음");
            }
        }
        #endregion

        #region ValidateQuests - 의뢰 목록 검사: 비었으면 에러(게시판이 빔), 빈 칸, 빈 id, id 겹침, 이름·설명 키 빔, 소탕 목표 빔
        void ValidateQuests()
        {
            if (_quests == null || _quests.Length == 0)
            {
                Debug.LogError("[Data] 의뢰 목록 비어 있음. 게시판이 빔");
                _quests = Array.Empty<QuestSO>();
                return;
            }

            // 지금까지 본 id (대소문자 구분)
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _quests.Length; i++)
            {
                // 검사할 의뢰
                QuestSO quest = _quests[i];
                if (quest == null)
                    Debug.LogError($"[Data] 의뢰 {i}번 칸 비어 있음");
                else if (string.IsNullOrWhiteSpace(quest.Id))
                    Debug.LogError($"[Data] {quest.name}의 id 비어 있음");
                else if (!ids.Add(quest.Id))
                    Debug.LogError($"[Data] 의뢰 id 겹침: {quest.Id} ({quest.name})");
                else if (quest.Title.IsEmpty || quest.Description.IsEmpty)
                    Debug.LogError($"[Data] {quest.name}의 이름·설명 키 비어 있음");
                else if (quest.Objective == null)
                    Debug.LogError($"[Data] {quest.name}의 소탕 목표 비어 있음");
            }
        }
        #endregion

        #region ValidateSpells - 주문 목록 검사: 비었으면 경고(코덱스에 다중 룬 마법이 없음), 빈 칸, 빈 id, id 겹침, 이름·설명 키 빔, 룬 없음, 룬 검사
        void ValidateSpells()
        {
            if (_spells == null || _spells.Length == 0)
            {
                Debug.LogWarning("[Data] 주문 목록 비어 있음. 코덱스에 다중 룬 마법이 없음");
                _spells = Array.Empty<SpellSO>();
                return;
            }

            // 지금까지 본 id (대소문자 구분)
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _spells.Length; i++)
            {
                // 검사할 주문
                SpellSO spell = _spells[i];
                if (spell == null)
                    Debug.LogError($"[Data] 주문 {i}번 칸 비어 있음");
                else if (string.IsNullOrWhiteSpace(spell.Id))
                    Debug.LogError($"[Data] {spell.name}의 id 비어 있음");
                else if (!ids.Add(spell.Id))
                    Debug.LogError($"[Data] 주문 id 겹침: {spell.Id} ({spell.name})");
                else if (spell.Name.IsEmpty || spell.Description.IsEmpty)
                    Debug.LogError($"[Data] {spell.name}의 이름·설명 키 비어 있음");
                else if (spell.Runes.Count == 0)
                    Debug.LogError($"[Data] {spell.name}의 룬 없음");
                else
                    ValidateSpellRunes(spell);
            }
        }
        #endregion

        #region ValidateStarterSpells - 시작 주문 검사: 빈 칸, 도감 주문 목록에 없음 (없으면 코덱스에 안 나옴). 비면 빈 목록
        void ValidateStarterSpells()
        {
            _starterSpells ??= Array.Empty<SpellSO>();
            for (int i = 0; i < _starterSpells.Length; i++)
            {
                // 검사할 시작 주문
                SpellSO spell = _starterSpells[i];
                if (spell == null)
                    Debug.LogError($"[Data] 시작 주문 {i}번 칸 비어 있음");
                else if (Array.IndexOf(_spells, spell) < 0)
                    Debug.LogError($"[Data] 시작 주문 {spell.name}이 주문 목록에 없음");
            }
        }
        #endregion

        #region ValidateCodices - 남의 코덱스 목록 검사: 비었으면 경고(보상 코덱스가 없음), 빈 칸, 빈 id, id 겹침, 이름 키 빔, 실린 주문·룬 빈 칸·목록에 없음
        void ValidateCodices()
        {
            if (_codices == null || _codices.Length == 0)
            {
                Debug.LogWarning("[Data] 남의 코덱스 목록 비어 있음. 의뢰 보상 코덱스가 없음");
                _codices = Array.Empty<OtherCodexSO>();
                return;
            }

            // 지금까지 본 id (대소문자 구분)
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _codices.Length; i++)
            {
                // 검사할 코덱스
                OtherCodexSO codex = _codices[i];
                if (codex == null)
                {
                    Debug.LogError($"[Data] 남의 코덱스 {i}번 칸 비어 있음");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(codex.Id))
                    Debug.LogError($"[Data] {codex.name}의 id 비어 있음");
                else if (!ids.Add(codex.Id))
                    Debug.LogError($"[Data] 남의 코덱스 id 겹침: {codex.Id} ({codex.name})");
                if (codex.Name.IsEmpty)
                    Debug.LogError($"[Data] {codex.name}의 이름 키 비어 있음");
                foreach (SpellSO spell in codex.Spells)
                    if (spell == null) Debug.LogError($"[Data] {codex.name}의 주문 칸 비어 있음");
                    else if (Array.IndexOf(_spells, spell) < 0) Debug.LogError($"[Data] {codex.name}의 {spell.name}이 주문 목록에 없음");
                foreach (RuneSO rune in codex.ExtraRunes)
                    if (rune == null) Debug.LogError($"[Data] {codex.name}의 룬 칸 비어 있음");
                    else if (_runes == null || Array.IndexOf(_runes, rune) < 0) Debug.LogError($"[Data] {codex.name}의 {rune.name}가 룬 목록에 없음");
            }
        }
        #endregion

        #region ValidateFirstCodices - 첫 획득 코덱스 검사: 비었으면 에러(캐릭터 생성에서 못 고름), 빈 칸, 남의 코덱스 목록에 없음
        void ValidateFirstCodices()
        {
            if (_firstCodices == null || _firstCodices.Length == 0)
            {
                Debug.LogError("[Data] 첫 획득 코덱스 목록 비어 있음. 캐릭터 생성에서 못 고름");
                _firstCodices = Array.Empty<OtherCodexSO>();
                return;
            }
            for (int i = 0; i < _firstCodices.Length; i++)
            {
                // 검사할 첫 획득 코덱스
                OtherCodexSO codex = _firstCodices[i];
                if (codex == null)
                    Debug.LogError($"[Data] 첫 획득 코덱스 {i}번 칸 비어 있음");
                else if (Array.IndexOf(_codices, codex) < 0)
                    Debug.LogError($"[Data] 첫 획득 코덱스 {codex.name}이 남의 코덱스 목록에 없음");
            }
        }
        #endregion

        #region ValidateSpellRunes - 주문 룬 검사: 룬 빔·룬 목록에 없음·같은 룬 두 번
        /// <param name="spell">검사할 주문</param>
        void ValidateSpellRunes(SpellSO spell)
        {
            // 이 주문에서 이미 본 룬
            var seen = new HashSet<RuneSO>();
            foreach (RuneSO rune in spell.Runes)
            {
                if (rune == null)
                {
                    Debug.LogError($"[Data] {spell.name}의 룬 칸 비어 있음");
                    continue;
                }
                if (_runes == null || Array.IndexOf(_runes, rune) < 0)
                    Debug.LogError($"[Data] {spell.name}의 {rune.name}가 룬 목록에 없음");
                if (!seen.Add(rune))
                    Debug.LogError($"[Data] {spell.name}에 {rune.name}가 둘 이상");
            }
        }
        #endregion

        #region ValidateTutorials - 튜토리얼 목록 검사: 비었으면 경고, 빈 칸, 빈 id, id 겹침, 제목·설명 키 빔
        void ValidateTutorials()
        {
            if (_tutorials == null || _tutorials.Length == 0)
            {
                Debug.LogWarning("[Data] 튜토리얼 목록 비어 있음. 조작 안내·튜토리얼 탭이 안 나옴");
                _tutorials = Array.Empty<TutorialSO>();
                return;
            }

            // 지금까지 본 id (대소문자 구분)
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _tutorials.Length; i++)
            {
                // 검사할 튜토리얼
                TutorialSO tutorial = _tutorials[i];
                if (tutorial == null)
                    Debug.LogError($"[Data] 튜토리얼 {i}번 칸 비어 있음");
                else if (string.IsNullOrWhiteSpace(tutorial.Id))
                    Debug.LogError($"[Data] {tutorial.name}의 id 비어 있음");
                else if (!ids.Add(tutorial.Id))
                    Debug.LogError($"[Data] 튜토리얼 id 겹침: {tutorial.Id} ({tutorial.name})");
                else if (tutorial.Title.IsEmpty || tutorial.Body.IsEmpty)
                    Debug.LogError($"[Data] {tutorial.name}의 제목·설명 키 비어 있음");
            }
        }
        #endregion
    }
}
