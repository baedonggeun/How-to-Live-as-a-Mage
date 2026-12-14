using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;

namespace Mage
{
    /// <summary>코덱스 연구 탭 (CodexController 나머지): 왼쪽 장에 가진 남의 코덱스를 접었다 펴는 목록('▼ 이름' 펼침 · '› 이름' 접힘, 하나만 펼침)과 펼친 코덱스의 아직 안 익힌 룬 주문·다중 룬 마법('이름 · 인정/횟수', 룬이 모자라면 '이름 · 읽기만'. 익힌 것은 빠짐), 없으면 빈 글. <br/>
    /// 오른쪽 장에 고른 것의 다음 부분 글(오늘 이미 공부했어도 읽힘)과 상태 줄·따라 그리기 버튼(오늘 아직 공부 안 했고 룬이 다 있을 때), 펼친 코덱스를 다 익혔으면 다 익혔다는 글. <br/>
    /// 따라 그리기는 주문 연습 패드에 그 마법진을 반투명 안내로 깔고 완성하면 연구 캡슐이 그 부분을 인정 (다 배우면 상태가 내 코덱스에 옮겨 적음)</summary>
    public sealed partial class CodexController
    {
        /// <summary>연구 목록 항목 키 ({0} 이름, {1} 인정, {2} 횟수)</summary>
        const string ResearchItemKey = "codex.research.item";

        /// <summary>연구 목록 항목: 룬이 모자라 읽기만 키 ({0} 이름)</summary>
        const string ResearchReadOnlyKey = "codex.research.read_only";

        /// <summary>연구 목록: 펼친 코덱스 키 ({0} 코덱스 이름)</summary>
        const string ResearchCodexOpenKey = "codex.research.codex_open";

        /// <summary>연구 목록: 접힌 코덱스 키 ({0} 코덱스 이름)</summary>
        const string ResearchCodexClosedKey = "codex.research.codex_closed";

        /// <summary>몇 번째 부분 키 ({0} 번째, {1} 횟수)</summary>
        const string ResearchPartKey = "codex.research.part";

        /// <summary>부분 글 키 ({0} 글)</summary>
        const string ResearchBodyKey = "codex.research.body";

        /// <summary>상태 줄: 따라 그리기 안내 키</summary>
        const string ResearchReadyKey = "codex.research.ready";

        /// <summary>상태 줄: 오늘은 이미 공부함 키</summary>
        const string ResearchNoStudyKey = "codex.research.no_study";

        /// <summary>상태 줄: 룬이 모자라 읽기만 키 ({0} 모자란 룬 목록)</summary>
        const string ResearchNeedRunesKey = "codex.research.need_runes";

        /// <summary>상태 줄: 한 부분을 익힘 키 ({0} 인정, {1} 횟수)</summary>
        const string ResearchPassedKey = "codex.research.passed";

        /// <summary>따라 그리기 칸 제목 키 ({0} 이름)</summary>
        const string ResearchTraceTitleKey = "codex.research.trace_title";

        /// <summary>가진 남의 코덱스가 없을 때 키</summary>
        const string ResearchEmptyKey = "codex.research.empty";

        /// <summary>펼친 코덱스를 다 익혔을 때 키</summary>
        const string ResearchAllLearnedKey = "codex.research.all_learned";

        /// <summary>따라 그리기를 완성한 뒤 완성 글을 보이는 시간 (초, 실제 시간. 이 사이 그리기 패드가 포인터를 그리기 시작한 자리로 되돌림)</summary>
        const float TracePassSeconds = 1f;

        #region ShowResearch - 연구 탭: 따라 그리기를 끝내고, 펼칠 코덱스(펼친 게 없으면 안 익힌 게 남은 첫 코덱스)와 고를 것(그 코덱스에 없으면 남은 첫 것)을 정해 왼쪽 목록을 다시 만들고 오른쪽 장을 채움 (코덱스가 없으면 빈 글만)
        /// <param name="pick">고를 룬 주문·다중 룬 마법 (없으면 null: 남은 첫 것)</param>
        void ShowResearch(PageEntry pick)
        {
            EndTrace();
            // 가진 남의 코덱스 (연구 캡슐이 없으면 빔)
            OtherCodexSO[] codices = _research != null ? _research.OwnedCodices() : Array.Empty<OtherCodexSO>();
            if (_researchCodex == null || Array.IndexOf(codices, _researchCodex) < 0)
                _researchCodex = codices.FirstOrDefault(codex => LeftIn(codex).Count > 0) ?? codices.FirstOrDefault();
            // 펼친 코덱스에서 아직 안 익힌 것
            List<PageEntry> left = _researchCodex != null ? LeftIn(_researchCodex) : new List<PageEntry>();
            _researchItem = (pick != null ? left.FirstOrDefault(entry => entry.Rune == pick.Rune && entry.Spell == pick.Spell) : null) ?? left.FirstOrDefault();
            RebuildResearchList(codices, left);
            _view.ResearchPage.SetActive(_researchCodex != null);
            if (_researchItem != null) FillResearchPage();
            else if (_researchCodex != null) ShowAllLearned();
        }
        #endregion

        #region OpenResearchCodex - 목록에서 코덱스 제목을 누름: 그 코덱스를 펼치고 (다른 코덱스는 접힘) 남은 첫 것을 고름
        /// <param name="codex">펼칠 남의 코덱스</param>
        void OpenResearchCodex(OtherCodexSO codex)
        {
            if (_busy || _tracing) return;
            _researchCodex = codex;
            ShowResearch(null);
        }
        #endregion

        #region LeftIn - 그 코덱스에서 아직 안 익힌 것: 룬 주문(룬 목록 순서) 먼저, 다음 다중 룬 마법(코덱스 순서). 익힌 룬·등록한 마법은 빠짐
        /// <param name="codex">남의 코덱스</param>
        List<PageEntry> LeftIn(OtherCodexSO codex)
        {
            // 아직 안 익힌 것
            var left = new List<PageEntry>();
            if (codex == null || _research == null || _codex == null) return left;
            // 익힌 룬 (코덱스 캡슐)
            var learned = new HashSet<RuneSO>(_codex.LearnedRunes());
            // 등록한 다중 룬 마법 (코덱스 캡슐)
            var collected = new HashSet<SpellSO>(_codex.CollectedSpells());
            foreach (RuneSO rune in _research.RunesOf(codex))
                if (!learned.Contains(rune)) left.Add(new PageEntry { Rune = rune });
            foreach (SpellSO spell in codex.Spells)
                if (spell != null && !collected.Contains(spell)) left.Add(new PageEntry { Spell = spell, RuneCount = spell.Runes.Count });
            return left;
        }
        #endregion

        #region ResearchLeft - 가진 남의 코덱스에 아직 안 익힌 것이 있는지 (손에 든 코덱스를 펼칠 때 연구 탭으로 열지)
        bool ResearchLeft() => _research != null && _research.OwnedCodices().Any(codex => LeftIn(codex).Count > 0);
        #endregion

        #region RebuildResearchList - 왼쪽 목록: 코덱스마다 제목 (누르면 펼침), 펼친 코덱스 아래 안 익힌 것마다 항목 (누르면 그것을 읽음). 코덱스가 없으면 빈 글 제목 하나
        /// <param name="codices">가진 남의 코덱스</param>
        /// <param name="left">펼친 코덱스에서 아직 안 익힌 것</param>
        void RebuildResearchList(OtherCodexSO[] codices, List<PageEntry> left)
        {
            ClearItems(_listItems);
            if (codices.Length == 0)
            {
                // 빈 글 제목 (눌러도 아무 일 없음)
                TutorialListItemView empty = CreateItem(_view.HeaderPrefab, _view.List, _listItems, () => { });
                SetText(empty.Title, Table, ResearchEmptyKey);
                return;
            }
            // 익힌 룬 (읽기만 판단)
            RuneSO[] learned = _codex.LearnedRunes();
            foreach (OtherCodexSO codex in codices)
            {
                // 누를 때 쓸 코덱스 (반복 변수를 붙잡지 않게)
                OtherCodexSO picked = codex;
                // 펼친 코덱스인지
                bool open = codex == _researchCodex;
                // 이 코덱스 제목
                TutorialListItemView header = CreateItem(_view.HeaderPrefab, _view.List, _listItems, () => OpenResearchCodex(picked));
                SetText(header.Title, Table, open ? ResearchCodexOpenKey : ResearchCodexClosedKey, codex.Name.GetLocalizedString());
                if (!open) continue;
                foreach (PageEntry entry in left)
                {
                    // 누를 때 쓸 항목 (반복 변수를 붙잡지 않게)
                    PageEntry pickedEntry = entry;
                    // 이 항목
                    TutorialListItemView row = CreateItem(_view.ItemPrefab, _view.List, _listItems, () => PickResearch(pickedEntry));
                    if (entry.Spell != null && ResearchService.MissingRunes(entry.Spell, learned).Count > 0)
                        SetText(row.Title, Table, ResearchReadOnlyKey, NameOf(entry));
                    else
                        SetText(row.Title, Table, ResearchItemKey, NameOf(entry), StudiedOf(entry), StudyCountOf(entry));
                }
            }
        }
        #endregion

        #region PickResearch - 목록에서 안 익힌 것을 누름: 그것을 읽음 (연출·따라 그리기 중엔 무시)
        /// <param name="entry">고른 룬 주문·다중 룬 마법</param>
        void PickResearch(PageEntry entry)
        {
            if (_busy || _tracing) return;
            ShowResearch(entry);
        }
        #endregion

        #region FillResearchPage - 오른쪽 읽기 장: 이름, 몇 번째 부분, 그 부분 글, 상태 줄(모자란 룬 → 읽기만, 오늘 이미 공부함 → 하루 뒤, 아니면 따라 그리기 안내)과 따라 그리기 버튼
        void FillResearchPage()
        {
            // 고른 것
            PageEntry item = _researchItem;
            // 인정받은 공부 수
            int studied = StudiedOf(item);
            // 공부 횟수
            int count = StudyCountOf(item);
            if (item.Rune != null) SetText(_view.ResearchTitle, Table, RuneSpellKey, item.Rune.Name.GetLocalizedString());
            else SetText(_view.ResearchTitle, item.Spell.Name);
            _view.ResearchPart.gameObject.SetActive(true);
            _view.ResearchStatus.gameObject.SetActive(true);
            SetText(_view.ResearchPart, Table, ResearchPartKey, studied + 1, count);
            SetText(_view.ResearchBody, Table, ResearchBodyKey, ResearchService.PartText(ResearchTextOf(item), count, studied));
            // 배우는 데 모자란 룬 (룬 주문은 늘 빔)
            List<RuneSO> missing = MissingOf(item);
            // 지금 따라 그릴 수 있는지
            bool ready = missing.Count == 0 && _research.StudyReady;
            _view.ResearchTrace.gameObject.SetActive(ready);
            if (missing.Count > 0) SetText(_view.ResearchStatus, Table, ResearchNeedRunesKey, TextListCalculator.Join(missing.Select(rune => rune.Name.GetLocalizedString())));
            else SetText(_view.ResearchStatus, Table, ready ? ResearchReadyKey : ResearchNoStudyKey);
        }
        #endregion

        #region ShowAllLearned - 오른쪽 장: 펼친 코덱스를 다 익혔음 (코덱스 이름과 다 익혔다는 글, 부분·상태 줄·버튼은 끔)
        void ShowAllLearned()
        {
            SetText(_view.ResearchTitle, _researchCodex.Name);
            _view.ResearchPart.gameObject.SetActive(false);
            _view.ResearchStatus.gameObject.SetActive(false);
            _view.ResearchTrace.gameObject.SetActive(false);
            SetText(_view.ResearchBody, Table, ResearchAllLearnedKey);
        }
        #endregion

        #region StartTrace - 따라 그리기 버튼: 오늘 아직 공부 안 했고 룬이 다 있으면 읽기 장을 끄고 주문 연습 패드에 그 마법진을 받음 (모드 줄은 숨김)
        void StartTrace()
        {
            if (!_bookOpen || _busy || _tab != Tab.Research || _researchItem == null || _research == null || !_research.StudyReady) return;
            if (MissingOf(_researchItem).Count > 0) return;
            _tracing = true;
            _view.ResearchPage.SetActive(false);
            _view.PracticePage.SetActive(true);
            _view.Modes.SetActive(false);
            _view.PracticeTitle.gameObject.SetActive(true);
            SetText(_view.PracticeTitle, Table, ResearchTraceTitleKey, NameOf(_researchItem));
            _view.Draw.Begin(RunesOf(_researchItem), NameOf(_researchItem), OnTraceDone, CanStartDraw);
        }
        #endregion

        #region OnTraceDone - 따라 그리기 완성 뒤: 완성을 알리고(상태가 소리·튜토리얼) 연구 캡슐이 그 부분을 인정하면(다 배우면 상태가 내 코덱스에 옮겨 적음) 잠깐 뒤 읽기 장으로
        void OnTraceDone()
        {
            if (_codex == null || _research == null || _researchItem == null) return;
            // 인정받을 것
            PageEntry item = _researchItem;
            PracticeCompleted?.Invoke(item.Spell, item.Rune);
            // 인정 뒤 인정 수
            int studied = StudiedOf(item) + 1;
            // 공부 횟수
            int count = StudyCountOf(item);
            // 연구 캡슐이 인정했는지
            bool passed = item.Rune != null ? _research.StudyRune(item.Rune) : _research.StudySpell(item.Spell, _codex.LearnedRunes());
            if (!passed) return;
            _routine = StartCoroutine(TracePassRoutine(item, studied, count));
        }
        #endregion

        #region TracePassRoutine - 통과 뒤: 완성 글을 잠깐 보인 다음(그동안 입력을 막음. 바로 끄면 그리기 패드가 포인터를 못 되돌림) 장·목록을 다시 만들고 읽기 장으로 (다 배웠으면 남은 첫 것, 아니면 익힘 글)
        /// <param name="item">인정받은 것</param>
        /// <param name="studied">인정 뒤 인정 수</param>
        /// <param name="count">공부 횟수</param>
        IEnumerator TracePassRoutine(PageEntry item, int studied, int count)
        {
            _busy = true;
            yield return new WaitForSecondsRealtime(TracePassSeconds);
            _busy = false;
            _routine = null;
            BuildPages();
            ShowResearch(item);
            if (studied < count && _researchItem != null) SetText(_view.ResearchStatus, Table, ResearchPassedKey, studied, count);
        }
        #endregion

        #region EndTrace - 따라 그리던 중이면 끝냄: 주문 연습 패드를 끔 (꺼지면 패드가 그리기를 끝냄)
        void EndTrace()
        {
            if (!_tracing) return;
            _tracing = false;
            _view.PracticePage.SetActive(false);
        }
        #endregion

        #region StudiedOf - 고른 것에서 인정받은 공부 수 (연구 캡슐)
        /// <param name="entry">룬 주문·다중 룬 마법</param>
        int StudiedOf(PageEntry entry) => entry.Rune != null ? _research.Studied(entry.Rune) : _research.Studied(entry.Spell);
        #endregion

        #region StudyCountOf - 고른 것의 공부 횟수
        /// <param name="entry">룬 주문·다중 룬 마법</param>
        static int StudyCountOf(PageEntry entry) => entry.Rune != null ? ResearchService.StudyCount(entry.Rune) : ResearchService.StudyCount(entry.Spell);
        #endregion

        #region ResearchTextOf - 고른 것의 연구 글
        /// <param name="entry">룬 주문·다중 룬 마법</param>
        static LocalizedString ResearchTextOf(PageEntry entry) => entry.Rune != null ? entry.Rune.Research : entry.Spell.Research;
        #endregion

        #region MissingOf - 고른 것을 배우는 데 모자란 룬 (다중 룬 마법에서 안 익힌 룬. 룬 주문은 늘 빔)
        /// <param name="entry">룬 주문·다중 룬 마법</param>
        List<RuneSO> MissingOf(PageEntry entry) => entry.Spell != null ? ResearchService.MissingRunes(entry.Spell, _codex.LearnedRunes()) : new List<RuneSO>();
        #endregion
    }
}
