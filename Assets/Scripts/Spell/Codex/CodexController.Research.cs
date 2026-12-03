using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>코덱스 연구 탭 (CodexController 나머지): 왼쪽 장에 가진 연구('이름 · 인정/횟수', 없으면 빈 글), 오른쪽 장에 고른 연구의 다음 부분 글(오늘 이미 공부했어도 읽힘)과 상태 줄·따라 그리기 버튼(오늘 아직 공부 안 했고 룬이 다 있을 때). 따라 그리기는 주문 연습 칸에 그 그림을 흐리게 깔고(코덱스 캡슐이 그 그림의 룬을 익힌 것으로 침) 생략 없이 그 그림으로 판정되면 연구 캡슐이 그 부분을 인정 (다 배우면 상태가 코덱스에 넣음)</summary>
    public sealed partial class CodexController
    {
        /// <summary>연구 목록 항목 키 ({0} 연구 이름, {1} 인정, {2} 횟수)</summary>
        const string ResearchItemKey = "codex.research.item";

        /// <summary>연구 이름 키 ({0} 주문 이름)</summary>
        const string ResearchNameKey = "codex.research.name";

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

        /// <summary>따라 그리기 칸 제목 키 ({0} 연구 이름)</summary>
        const string ResearchTraceTitleKey = "codex.research.trace_title";

        /// <summary>가진 연구가 없을 때 키</summary>
        const string ResearchEmptyKey = "codex.research.empty";

        /// <summary>따라 그리기를 통과한 뒤 판정 글을 보이는 시간 (초, 실제 시간. 이 사이 그리기 칸이 포인터를 시전 전 자리로 되돌림)</summary>
        const float TracePassSeconds = 1f;

        #region ShowResearch - 연구 탭: 따라 그리기를 끝내고 왼쪽 목록을 다시 만들고, 고른 연구(목록에 없으면 첫 연구)의 읽기 장을 보임 (연구가 없으면 빈 글만)
        /// <param name="pick">고를 연구 (없으면 null: 첫 연구)</param>
        void ShowResearch(ResearchItemEntry pick)
        {
            EndTrace();
            // 가진 연구 (연구 캡슐이 없으면 빔)
            ResearchItemEntry[] items = _research != null ? _research.Items : Array.Empty<ResearchItemEntry>();
            _researchItem = pick != null && Array.IndexOf(items, pick) >= 0 ? pick : items.FirstOrDefault();
            RebuildResearchList(items);
            _view.ResearchPage.SetActive(_researchItem != null);
            if (_researchItem != null) FillResearchPage();
        }
        #endregion

        #region RebuildResearchList - 왼쪽 목록: 연구마다 '이름 · 인정/횟수' 항목 (누르면 그 연구를 읽음), 없으면 빈 글 제목 하나
        /// <param name="items">가진 연구</param>
        void RebuildResearchList(ResearchItemEntry[] items)
        {
            ClearItems(_listItems);
            if (items.Length == 0)
            {
                // 빈 글 제목 (눌러도 아무 일 없음)
                TutorialListItemView empty = CreateItem(_view.HeaderPrefab, _view.List, _listItems, () => { });
                SetText(empty.Title, Table, ResearchEmptyKey);
                return;
            }
            foreach (ResearchItemEntry item in items)
            {
                // 누를 때 쓸 연구 (반복 변수를 붙잡지 않게)
                ResearchItemEntry picked = item;
                // 이 연구 항목
                TutorialListItemView row = CreateItem(_view.ItemPrefab, _view.List, _listItems, () => ShowResearch(picked));
                SetText(row.Title, Table, ResearchItemKey, ResearchService.NameOf(item), item.Studied, ResearchService.StudyCount(item));
            }
        }
        #endregion

        #region FillResearchPage - 오른쪽 읽기 장: 연구 이름, 몇 번째 부분, 그 부분 글, 상태 줄(모자란 룬 → 읽기만, 오늘 이미 공부함 → 하루 뒤, 아니면 따라 그리기 안내)과 따라 그리기 버튼
        void FillResearchPage()
        {
            // 고른 연구
            ResearchItemEntry item = _researchItem;
            SetText(_view.ResearchTitle, Table, ResearchNameKey, ResearchService.SubjectName(item));
            SetText(_view.ResearchPart, Table, ResearchPartKey, item.Studied + 1, ResearchService.StudyCount(item));
            SetText(_view.ResearchBody, Table, ResearchBodyKey, ResearchService.PartText(item));
            // 배우는 데 모자란 룬
            List<RuneSO> missing = ResearchService.MissingRunes(item, _codex.LearnedRunes());
            // 지금 따라 그릴 수 있는지
            bool ready = missing.Count == 0 && _research.StudyReady;
            _view.ResearchTrace.gameObject.SetActive(ready);
            if (missing.Count > 0) SetText(_view.ResearchStatus, Table, ResearchNeedRunesKey, TextListCalculator.Join(missing.Select(rune => rune.Name.GetLocalizedString())));
            else SetText(_view.ResearchStatus, Table, ready ? ResearchReadyKey : ResearchNoStudyKey);
        }
        #endregion

        #region StartTrace - 따라 그리기 버튼: 오늘 아직 공부 안 했고 룬이 다 있으면 읽기 장을 끄고 주문 연습 칸에 그 그림을 흐리게 깔고 그리기를 받음 (코덱스 캡슐이 그 그림의 룬을 익힌 것으로 침)
        void StartTrace()
        {
            if (!_bookOpen || _busy || _tab != Tab.Research || _researchItem == null || _research == null || !_research.StudyReady) return;
            if (ResearchService.MissingRunes(_researchItem, _codex.LearnedRunes()).Count > 0) return;
            _tracing = true;
            _view.ResearchPage.SetActive(false);
            _view.PracticePage.SetActive(true);
            SetText(_view.PracticeTitle, Table, ResearchTraceTitleKey, ResearchService.NameOf(_researchItem));
            _codex.SetTrace(_researchItem.Shape);
            _view.Draw.Begin(_codex, OnTraceJudged, () => !_busy);
            _view.Draw.ShowGuide(_researchItem.Shape);
        }
        #endregion

        #region OnTraceJudged - 따라 그리기 판정 뒤: 판정을 알림(상태가 소리·튜토리얼). 생략 없이 그 그림이면 연구 캡슐이 그 부분을 인정하고(다 배우면 상태가 코덱스에 넣음) 잠깐 뒤 읽기 장으로, 아니면 그리기 칸 그대로 (판정 글을 보고 다시 그림)
        /// <param name="spec">판정 결과</param>
        void OnTraceJudged(SpellJudgeSpec spec)
        {
            if (_codex == null || _research == null || _researchItem == null) return;
            PracticeJudged?.Invoke(spec);
            if (!_codex.IsTrace(spec)) return;
            // 인정받을 연구
            ResearchItemEntry item = _researchItem;
            // 인정 뒤 인정 수
            int studied = item.Studied + 1;
            // 공부 횟수
            int count = ResearchService.StudyCount(item);
            if (!_research.Study(item, _codex.LearnedRunes())) return;
            _routine = StartCoroutine(TracePassRoutine(item, studied, count));
        }
        #endregion

        #region TracePassRoutine - 통과 뒤: 판정 글을 잠깐 보인 다음(그동안 입력을 막음. 바로 끄면 그리기 칸이 포인터를 못 되돌림) 장·목록을 다시 만들고 읽기 장으로 (다 배웠으면 남은 첫 연구, 아니면 익힘 글)
        /// <param name="item">인정받은 연구</param>
        /// <param name="studied">인정 뒤 인정 수</param>
        /// <param name="count">공부 횟수</param>
        IEnumerator TracePassRoutine(ResearchItemEntry item, int studied, int count)
        {
            _busy = true;
            yield return new WaitForSecondsRealtime(TracePassSeconds);
            _busy = false;
            _routine = null;
            BuildPages();
            ShowResearch(item);
            if (studied < count) SetText(_view.ResearchStatus, Table, ResearchPassedKey, studied, count);
        }
        #endregion

        #region EndTrace - 따라 그리던 중이면 끝냄: 코덱스 캡슐의 따라 그릴 그림을 비우고 주문 연습 칸을 끔 (꺼지면 그리기 칸이 그리기를 끝냄)
        void EndTrace()
        {
            if (!_tracing) return;
            _tracing = false;
            if (_codex != null) _codex.SetTrace(null);
            _view.PracticePage.SetActive(false);
        }
        #endregion
    }
}
