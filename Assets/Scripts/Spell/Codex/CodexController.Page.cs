using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Mage
{
    // 코덱스 탭·장: 탭 바꾸기, 펼침(왼쪽·오른쪽 장) 채우기·넘김 띠·넘기는 연출, 장 목록 만들기
    public sealed partial class CodexController
    {
        /// <summary>필요한 룬 키 ({0} 룬 목록)</summary>
        const string RunesKey = "codex.runes";

        /// <summary>쪽 번호 키 ({0} 쪽)</summary>
        const string PageKey = "codex.page";

        /// <summary>룬 주문 탭이 비었을 때 키</summary>
        const string EmptyRunesKey = "codex.empty.runes";

        /// <summary>다중 룬 마법 탭이 비었을 때 키</summary>
        const string EmptyMagicKey = "codex.empty.magic";

        /// <summary>장을 보이는 탭인지 (룬 주문·다중 룬 마법)</summary>
        bool IsPageTab => _tab == Tab.Runes || _tab == Tab.Magic;

        #region ShowTab - 탭을 바꿈 (펼쳐 있고 연출 중이 아닐 때): 주문 연습을 떠나면 메모라이즈를 끄고, 첫 펼침부터, 드롭다운 닫음
        /// <param name="tab">보일 탭</param>
        void ShowTab(Tab tab)
        {
            if (!_bookOpen || _busy) return;
            if (tab != Tab.Practice) SetMemorize(false);
            _tab = tab;
            _spread = 0;
            HideCategories();
            ApplyTabLayout();
            RefreshTabs();
        }
        #endregion

        #region RefreshTabs - 지금 탭 버튼은 못 누르게
        void RefreshTabs()
        {
            _view.RunesTab.interactable = _tab != Tab.Runes;
            _view.MagicTab.interactable = _tab != Tab.Magic;
            _view.PracticeTab.interactable = _tab != Tab.Practice;
            _view.ResearchTab.interactable = _tab != Tab.Research;
        }
        #endregion

        #region ApplyTabLayout - 탭에 맞춰 장을 바꿈 (따라 그리던 연구는 끝냄): 룬 주문·다중 룬 마법은 양쪽 장과 넘김 띠, 주문 연습은 맨 위 메모라이즈 버튼과 두 장에 이어지는 목록·넘김 띠, 연구는 왼쪽 가진 연구 목록과 오른쪽 읽기 장
        void ApplyTabLayout()
        {
            EndTrace();
            // 장을 보이는 탭인지
            bool pages = IsPageTab;
            // 주문 연습 탭인지
            bool practice = _tab == Tab.Practice;
            _view.LeftPage.gameObject.SetActive(pages);
            _view.RightPage.gameObject.SetActive(pages);
            _view.PrevStrip.gameObject.SetActive(pages || practice);
            _view.NextStrip.gameObject.SetActive(pages || practice);
            _view.ResearchList.SetActive(_tab == Tab.Research);
            _view.PracticeLeft.gameObject.SetActive(practice);
            _view.PracticeRight.gameObject.SetActive(practice);
            _view.MemorizeButton.gameObject.SetActive(practice);
            _view.ResearchPage.SetActive(false);
            ClearItems(_listItems);
            if (pages)
            {
                ShowSpread();
                return;
            }
            _view.CategoryButton.gameObject.SetActive(false);
            if (_tab == Tab.Research)
            {
                ShowResearch(null);
                return;
            }
            BuildPracticePages();
            if (_spread >= _practicePages.Count / 2) _spread = 0;
            ShowPracticeSpread();
        }
        #endregion

        #region ShowSpread - 지금 펼침의 왼쪽·오른쪽 장을 채우고 넘김 띠·드롭다운을 맞춤
        void ShowSpread()
        {
            // 지금 탭 장
            List<PageEntry> pages = CurrentPages();
            FillPage(_view.LeftPage, pages[2 * _spread], 2 * _spread + 1, true);
            FillPage(_view.RightPage, pages[2 * _spread + 1], 2 * _spread + 2, false);
            RefreshSpreadControls();
        }
        #endregion

        #region RefreshSpreadControls - 넘길 장이 있을 때만 넘김 띠를 켬 (연출 중엔 끔). 다중 룬 마법 탭이면 왼쪽 장 묶음 이름 대신 드롭다운 버튼
        void RefreshSpreadControls()
        {
            if (_tab == Tab.Practice)
            {
                SetStrip(_view.PrevStrip, _view.PrevStripGroup, !_busy && _spread > 0);
                SetStrip(_view.NextStrip, _view.NextStripGroup, !_busy && _spread < _practicePages.Count / 2 - 1);
                return;
            }
            if (!IsPageTab) return;
            // 지금 탭 장, 펼침 수
            List<PageEntry> pages = CurrentPages();
            int spreads = pages.Count / 2;
            SetStrip(_view.PrevStrip, _view.PrevStripGroup, !_busy && _spread > 0);
            SetStrip(_view.NextStrip, _view.NextStripGroup, !_busy && _spread < spreads - 1);
            // 지금 펼침의 묶음 (왼쪽 장, 비었으면 오른쪽 장)
            PageEntry first = pages[2 * _spread] ?? pages[2 * _spread + 1];
            // 드롭다운을 보일지 (넘기는 중엔 숨김)
            bool dropdown = _tab == Tab.Magic && first != null && !_busy;
            _view.CategoryButton.gameObject.SetActive(dropdown);
            if (dropdown)
            {
                _view.LeftPage.Category.gameObject.SetActive(false);
                SetText(_view.CategoryText, Table, MagicCategoryKey, first.RuneCount);
            }
        }
        #endregion

        #region SetStrip - 넘김 띠 켜고 끄기 (꺼지면 흐림)
        /// <param name="strip">띠 버튼</param>
        /// <param name="group">띠 흐림</param>
        /// <param name="on">켤지</param>
        static void SetStrip(Button strip, CanvasGroup group, bool on)
        {
            strip.interactable = on;
            group.alpha = on ? 1f : 0.35f;
        }
        #endregion

        #region CurrentPages - 지금 탭 장 목록
        List<PageEntry> CurrentPages() => _tab == Tab.Magic ? _magicPages : _runePages;
        #endregion

        #region FillPage - 장 하나를 채움: 룬 주문(묶음·'불 룬 주문'·완성된 마법진·설명) 또는 다중 룬 마법(묶음·이름·완성된 마법진·필요한 룬·설명), 빈 장이면 (첫 장만) 빈 탭 글. 쪽 번호는 늘
        /// <param name="page">채울 장</param>
        /// <param name="entry">장 내용 (빈 장이면 null)</param>
        /// <param name="number">쪽 번호 (1부터)</param>
        /// <param name="showEmpty">빈 장이면 빈 탭 글을 보일지 (왼쪽 장)</param>
        void FillPage(CodexPageView page, PageEntry entry, int number, bool showEmpty)
        {
            // 내용이 있는지
            bool has = entry != null;
            page.Category.gameObject.SetActive(has);
            page.Title.gameObject.SetActive(has);
            page.Drawing.gameObject.SetActive(has);
            page.Body.gameObject.SetActive(has);
            page.Runes.gameObject.SetActive(has && entry.Spell != null);
            // 빈 탭 글을 보일지 (탭에 장이 하나도 없을 때 첫 장)
            bool empty = !has && showEmpty && number == 1;
            page.Empty.gameObject.SetActive(empty);
            if (empty) SetText(page.Empty, Table, _tab == Tab.Magic ? EmptyMagicKey : EmptyRunesKey);
            SetText(page.Number, Table, PageKey, number);
            if (!has)
            {
                page.Drawing.Clear();
                return;
            }
            page.Drawing.SetCircleStrokes(
                MagicCircleLayoutCalculator.Complete(MagicCircleLayoutCalculator.Build(RunesOf(entry)), _decoration),
                MagicCircleLayoutCalculator.Radius);
            if (entry.Rune != null)
            {
                SetText(page.Category, Table, RunesCategoryKey);
                SetText(page.Title, Table, RuneSpellKey, entry.Rune.Name.GetLocalizedString());
                SetText(page.Body, entry.Rune.Description);
                return;
            }
            SetText(page.Category, Table, MagicCategoryKey, entry.RuneCount);
            SetText(page.Title, entry.Spell.Name);
            SetText(page.Runes, Table, RunesKey, RuneNames(entry.Spell));
            SetText(page.Body, entry.Spell.Description);
        }
        #endregion

        #region TurnPage - 넘김 띠: 펼쳐 있고 연출 중이 아니면 한 펼침 넘김 (주문 연습 목록은 바로 바꿈, 장 탭은 넘김 연출)
        /// <param name="delta">넘길 펼침 수 (-1 이전, 1 다음)</param>
        void TurnPage(int delta)
        {
            if (!_bookOpen || _busy) return;
            // 넘긴 펼침 번호
            int target = _spread + delta;
            if (_tab == Tab.Practice)
            {
                if (target < 0 || target >= _practicePages.Count / 2) return;
                _spread = target;
                ShowPracticeSpread();
                return;
            }
            if (!IsPageTab || target < 0 || target >= CurrentPages().Count / 2) return;
            _routine = StartCoroutine(FlipRoutine(target));
        }
        #endregion

        #region FlipRoutine - 목표 펼침까지 한 펼침씩 넘김. 다음: 오른쪽 장이 책등으로 접히고(밑엔 새 오른쪽 장) 새 왼쪽 장이 책등에서 펴짐. 이전: 거꾸로
        /// <param name="target">목표 펼침 번호</param>
        IEnumerator FlipRoutine(int target)
        {
            _busy = true;
            HideCategories();
            RefreshSpreadControls();
            // 지금 탭 장
            List<PageEntry> pages = CurrentPages();
            while (_spread != target)
            {
                // 넘길 방향, 넘기기 전·뒤 펼침
                int step = Math.Sign(target - _spread);
                int from = _spread, to = _spread + step;
                if (step > 0)
                {
                    FillPage(_view.FlipRight, pages[2 * from + 1], 2 * from + 2, false);
                    _view.FlipRight.gameObject.SetActive(true);
                    FillPage(_view.RightPage, pages[2 * to + 1], 2 * to + 2, false);
                    yield return StartCoroutine(_flip.Fold((RectTransform)_view.FlipRight.transform, 1f, 0f, _flip.PageHalf));
                    _view.FlipRight.gameObject.SetActive(false);
                    FillPage(_view.FlipLeft, pages[2 * to], 2 * to + 1, false);
                    _view.FlipLeft.gameObject.SetActive(true);
                    yield return StartCoroutine(_flip.Fold((RectTransform)_view.FlipLeft.transform, 0f, 1f, _flip.PageHalf));
                    FillPage(_view.LeftPage, pages[2 * to], 2 * to + 1, true);
                    _view.FlipLeft.gameObject.SetActive(false);
                }
                else
                {
                    FillPage(_view.FlipLeft, pages[2 * from], 2 * from + 1, false);
                    _view.FlipLeft.gameObject.SetActive(true);
                    FillPage(_view.LeftPage, pages[2 * to], 2 * to + 1, true);
                    yield return StartCoroutine(_flip.Fold((RectTransform)_view.FlipLeft.transform, 1f, 0f, _flip.PageHalf));
                    _view.FlipLeft.gameObject.SetActive(false);
                    FillPage(_view.FlipRight, pages[2 * to + 1], 2 * to + 2, false);
                    _view.FlipRight.gameObject.SetActive(true);
                    yield return StartCoroutine(_flip.Fold((RectTransform)_view.FlipRight.transform, 0f, 1f, _flip.PageHalf));
                    FillPage(_view.RightPage, pages[2 * to + 1], 2 * to + 2, false);
                    _view.FlipRight.gameObject.SetActive(false);
                }
                _spread = to;
            }
            _busy = false;
            _routine = null;
            ShowSpread();
        }
        #endregion

        #region BuildPages - 장 목록을 다시 만듦 (코덱스 캡슐의 목록): 룬 주문(익힌 룬, 룬 순서), 다중 룬 마법(등록한 마법, 룬 수 순서·묶음마다 왼쪽 장에서 시작). 둘 다 짝수 개로
        void BuildPages()
        {
            _runePages.Clear();
            foreach (RuneSO rune in _codex.LearnedRunes()) _runePages.Add(new PageEntry { Rune = rune });
            PadPages(_runePages);
            _magicPages.Clear();
            _magicStart.Clear();
            // 등록한 다중 룬 마법 (DataManager 순서)
            SpellSO[] collected = _codex.CollectedSpells();
            for (int n = 1; n <= MaxRuneCount; n++)
            {
                // 이 룬 수의 등록한 마법
                List<SpellSO> group = collected.Where(spell => spell.Runes.Count == n).ToList();
                if (group.Count == 0) continue;
                if (_magicPages.Count % 2 == 1) _magicPages.Add(null);
                _magicStart[n] = _magicPages.Count;
                foreach (SpellSO spell in group) _magicPages.Add(new PageEntry { Spell = spell, RuneCount = n });
            }
            PadPages(_magicPages);
            if (IsPageTab && _spread >= CurrentPages().Count / 2) _spread = 0;
        }
        #endregion

        #region PadPages - 빈 장을 붙여 짝수 개로 (비었으면 빈 장 둘)
        /// <param name="pages">장 목록</param>
        static void PadPages(List<PageEntry> pages)
        {
            if (pages.Count == 0) pages.Add(null);
            if (pages.Count % 2 == 1) pages.Add(null);
        }
        #endregion
    }
}
