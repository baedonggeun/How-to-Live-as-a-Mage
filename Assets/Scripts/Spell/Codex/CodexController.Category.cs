using System.Collections.Generic;

namespace Mage
{
    // 코덱스 묶음 드롭다운 (다중 룬 마법 탭): 열고 닫기, 고른 묶음의 첫 펼침까지 넘기기
    public sealed partial class CodexController
    {
        /// <summary>지금 만든 묶음 드롭다운 항목</summary>
        readonly List<TutorialListItemView> _categoryItems = new();

        #region ToggleCategories - 묶음 드롭다운 버튼: 열려 있으면 닫고, 닫혀 있으면 엶
        void ToggleCategories()
        {
            if (_view.CategoryPanel.gameObject.activeSelf) HideCategories();
            else ShowCategories();
        }
        #endregion

        #region ShowCategories - 묶음 목록을 엶 (다중 룬 마법 탭, 연출 중이 아닐 때): 마법이 있는 묶음만, 누르면 그 묶음 첫 펼침까지 장 넘김
        void ShowCategories()
        {
            if (!_bookOpen || _busy || _tab != Tab.Magic) return;
            ClearItems(_categoryItems);
            for (int n = 1; n <= MaxRuneCount; n++)
            {
                if (!_magicStart.ContainsKey(n)) continue;
                // 누를 때 쓸 룬 수 (반복 변수를 붙잡지 않게)
                int count = n;
                // 이 묶음 항목
                TutorialListItemView item = CreateItem(_view.ItemPrefab, _view.CategoryPanel, _categoryItems, () => JumpToCategory(count));
                SetText(item.Title, Table, MagicCategoryKey, count);
            }
            _view.CategoryBlocker.gameObject.SetActive(true);
            _view.CategoryPanel.gameObject.SetActive(true);
        }
        #endregion

        #region HideCategories - 묶음 목록을 닫음 (항목은 프레임 끝에 지워짐)
        void HideCategories()
        {
            ClearItems(_categoryItems);
            _view.CategoryPanel.gameObject.SetActive(false);
            _view.CategoryBlocker.gameObject.SetActive(false);
        }
        #endregion

        #region JumpToCategory - 묶음을 고름: 목록을 닫고 그 묶음 첫 펼침까지 한 펼침씩 넘김
        /// <param name="runeCount">고른 묶음의 룬 수</param>
        void JumpToCategory(int runeCount)
        {
            HideCategories();
            if (_busy || !_magicStart.TryGetValue(runeCount, out int start)) return;
            // 목표 펼침 번호
            int target = start / 2;
            if (target == _spread) return;
            _routine = StartCoroutine(FlipRoutine(target));
        }
        #endregion
    }
}
