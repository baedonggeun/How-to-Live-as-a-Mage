using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Mage
{
    // 코덱스 주문 연습: 연습 목록을 장으로 나눠 채우기, 주문 누르기(메모라이즈·마법 발동·연습), 화면 양피지에 그리기·취소 (연구 따라 그리기도 씀)
    public sealed partial class CodexController
    {
        /// <summary>양피지를 다 그린 뒤 닫기까지 (초, 실제 시간. 완성 그림·글을 보이고, 그 사이 양피지가 포인터를 되돌림)</summary>
        const float DrawDoneSeconds = 1f;

        #region CancelCast - 연습·따라 그리기로 그리는 중이면 갈무리 없이 취소 (Esc. 양피지가 취소를 알리면 닫음)
        public void CancelCast()
        {
            if (IsCasting) _pad.CancelCast();
        }
        #endregion

        #region BuildPracticePages - 주문 연습 목록을 장으로 나눔: 묶음 제목(룬 주문, N룬 마법. 비면 안 나옴)과 주문을 차례로 왼쪽 장 자리(메모라이즈 버튼 아래)·오른쪽 장 자리 높이만큼 채우고 넘치면 다음 장 (묶음 제목은 첫 주문과 같은 장에). 짝수 장으로
        void BuildPracticePages()
        {
            _practicePages.Clear();
            // 목록 줄 (묶음 제목 + 주문)
            var rows = new List<PracticeRow>();
            AddSection(rows, 0, _runePages.Where(page => page != null));
            for (int n = 1; n <= MaxRuneCount; n++)
            {
                // 누를 때 쓸 룬 수 (반복 변수를 붙잡지 않게)
                int count = n;
                AddSection(rows, count, _magicPages.Where(page => page != null && page.RuneCount == count));
            }
            // 줄 사이 (왼쪽 장 자리 레이아웃)
            float spacing = _view.PracticeLeft.TryGetComponent(out VerticalLayoutGroup layout) ? layout.spacing : 0f;
            // 채우는 장
            var page = new List<PracticeRow>();
            // 채우는 장에 쓴 높이
            float used = 0f;
            for (int i = 0; i < rows.Count; i++)
            {
                // 이 줄 높이, 앞 줄과 사이
                float height = RowHeight(rows[i]);
                float gap = page.Count > 0 ? spacing : 0f;
                // 묶음 제목이면 첫 주문까지 같이 들어갈 높이
                float keep = rows[i].Entry == null && i + 1 < rows.Count ? spacing + RowHeight(rows[i + 1]) : 0f;
                if (page.Count > 0 && used + gap + height + keep > PracticeHeight(_practicePages.Count))
                {
                    _practicePages.Add(page);
                    page = new List<PracticeRow>();
                    used = 0f;
                    gap = 0f;
                }
                page.Add(rows[i]);
                used += gap + height;
            }
            _practicePages.Add(page);
            if (_practicePages.Count % 2 == 1) _practicePages.Add(new List<PracticeRow>());
        }
        #endregion

        #region AddSection - 연습 목록 묶음 하나: 제목 + 주문 (주문이 없으면 안 넣음)
        /// <param name="rows">넣을 목록 줄</param>
        /// <param name="runeCount">다중 룬 마법 룬 수 (룬 주문이면 0)</param>
        /// <param name="entries">묶음 주문</param>
        static void AddSection(List<PracticeRow> rows, int runeCount, IEnumerable<PageEntry> entries)
        {
            // 묶음 주문
            List<PageEntry> list = entries.ToList();
            if (list.Count == 0) return;
            rows.Add(new PracticeRow { RuneCount = runeCount });
            foreach (PageEntry entry in list) rows.Add(new PracticeRow { Entry = entry, RuneCount = runeCount });
        }
        #endregion

        #region RowHeight - 목록 줄 높이 (항목·묶음 제목 프리팹의 LayoutElement 높이, 없으면 칸 높이)
        /// <param name="row">목록 줄</param>
        float RowHeight(PracticeRow row)
        {
            // 그 줄 프리팹
            TutorialListItemView prefab = row.Entry == null ? _view.HeaderPrefab : _view.ItemPrefab;
            return prefab.TryGetComponent(out LayoutElement layout) && layout.preferredHeight > 0f ? layout.preferredHeight : ((RectTransform)prefab.transform).rect.height;
        }
        #endregion

        #region PracticeHeight - 그 장에 목록을 넣을 높이 (짝수 장 = 왼쪽 장 자리, 홀수 장 = 오른쪽 장 자리)
        /// <param name="pageIndex">장 번호 (0부터)</param>
        float PracticeHeight(int pageIndex)
        {
            // 그 장 자리
            RectTransform area = pageIndex % 2 == 0 ? _view.PracticeLeft : _view.PracticeRight;
            // 자리 위아래 여백 (레이아웃)
            float padding = area.TryGetComponent(out VerticalLayoutGroup layout) ? layout.padding.vertical : 0f;
            return area.rect.height - padding;
        }
        #endregion

        #region ShowPracticeSpread - 지금 펼침의 주문 연습 목록을 왼쪽·오른쪽 장 자리에 채우고 넘김 띠를 맞춤 (묶음 제목은 눌러도 아무 일 없음, 주문은 PickPractice)
        void ShowPracticeSpread()
        {
            ClearItems(_listItems);
            FillPractice(_view.PracticeLeft, _practicePages[2 * _spread]);
            FillPractice(_view.PracticeRight, _practicePages[2 * _spread + 1]);
            RefreshSpreadControls();
        }
        #endregion

        #region FillPractice - 장 자리 하나에 목록 줄을 만듦
        /// <param name="area">장 자리</param>
        /// <param name="rows">그 장 줄</param>
        void FillPractice(RectTransform area, List<PracticeRow> rows)
        {
            foreach (PracticeRow row in rows)
            {
                if (row.Entry == null)
                {
                    // 묶음 제목
                    TutorialListItemView header = CreateItem(_view.HeaderPrefab, area, _listItems, () => { });
                    if (row.RuneCount > 0) SetText(header.Title, Table, MagicCategoryKey, row.RuneCount);
                    else SetText(header.Title, Table, RunesCategoryKey);
                    continue;
                }
                // 누를 때 쓸 주문 (반복 변수를 붙잡지 않게)
                PageEntry picked = row.Entry;
                // 이 주문 항목
                TutorialListItemView item = CreateItem(_view.ItemPrefab, area, _listItems, () => PickPractice(picked));
                if (picked.Rune != null) SetText(item.Title, Table, RuneSpellKey, picked.Rune.Name.GetLocalizedString());
                else SetText(item.Title, picked.Spell.Name);
            }
        }
        #endregion

        #region PickPractice - 주문 연습의 주문을 누름 (펼쳐 있고 연출·양피지·현장 시전 막기 중이 아닐 때): 메모라이즈를 켰으면 메모라이즈 알림, 마법 발동이면 마법 발동 알림 (상태가 덮고 시전), 아니면 펼친 채 화면 양피지에 연습
        /// <param name="entry">누른 주문</param>
        void PickPractice(PageEntry entry)
        {
            if (!_bookOpen || _busy || _drawing || _castBlocked) return;
            if (_memorizing)
            {
                MemorizePicked?.Invoke(entry.Spell, entry.Rune);
                return;
            }
            if (_canCast)
            {
                MagicCast?.Invoke(entry.Spell, entry.Rune);
                return;
            }
            StartDraw(entry, () => OnPracticeDone(entry));
        }
        #endregion

        #region OnPracticeDone - 연습 완성 뒤: 완성을 알리고 (상태가 소리·튜토리얼. 그려서는 등록 안 됨) 잠깐 뒤 양피지를 닫고 코덱스로
        /// <param name="entry">완성한 주문</param>
        void OnPracticeDone(PageEntry entry)
        {
            PracticeCompleted?.Invoke(entry.Spell, entry.Rune);
            _routine = StartCoroutine(DrawDoneRoutine(null));
        }
        #endregion

        #region StartDraw - 화면 양피지를 연습으로 띄워 그 주문을 바로 그림 (그동안 코덱스 클릭은 막음). 양피지가 다른 데 쓰이거나 갈무리 중이면 false
        /// <param name="entry">그릴 주문</param>
        /// <param name="onCompleted">완성 뒤 할 일</param>
        bool StartDraw(PageEntry entry, Action onCompleted)
        {
            if (_pad == null || _pad.IsActive || _pad.IsLocked) return false;
            _drawing = true;
            RefreshInput();
            _pad.BeginNow(RunesOf(entry), NameOf(entry), onCompleted, true);
            return true;
        }
        #endregion

        #region DrawDoneRoutine - 다 그린 뒤: 완성 그림·글을 잠깐 보인 다음(그동안 입력을 막음. 바로 닫으면 양피지가 포인터를 못 되돌림) 양피지를 닫고 할 일
        /// <param name="then">양피지를 닫은 뒤 할 일 (없으면 null)</param>
        IEnumerator DrawDoneRoutine(Action then)
        {
            _busy = true;
            yield return new WaitForSecondsRealtime(DrawDoneSeconds);
            _busy = false;
            _routine = null;
            EndDraw();
            then?.Invoke();
        }
        #endregion

        #region EndDraw - 코덱스가 띄운 양피지를 닫고 코덱스 클릭을 되돌림 (안 띄웠으면 무시. 다른 데서 쓰는 양피지는 안 건드림)
        void EndDraw()
        {
            if (!_drawing) return;
            _drawing = false;
            if (_pad != null) _pad.Close();
            RefreshInput();
        }
        #endregion

        #region OnPadCanceled - 양피지가 취소를 알림 (우클릭·Esc): 코덱스가 띄운 것이면 따라 그리기를 그만두고 양피지를 닫음
        void OnPadCanceled()
        {
            if (!_drawing) return;
            _tracing = false;
            EndDraw();
        }
        #endregion
    }
}
