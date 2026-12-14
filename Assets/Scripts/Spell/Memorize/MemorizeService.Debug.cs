#if UNITY_EDITOR
using System;
using System.Text;

namespace Mage
{
    /// <summary>메모라이즈 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 오늘 기회, 칸 목록, 칸 다 비우기 (자기 데이터와 받은 날짜 함수만 씀)</summary>
    public sealed partial class MemorizeService
    {
        #region DebugChance - 오늘 안 쓴 기회가 있는지 (켜면 오늘 기회, 끄면 없앰. 바꾸는 중은 그대로)
        [DebugControl("메모라이즈", "오늘 기회")]
        bool DebugChance
        {
            get => HasChance;
            set => _data.ChanceDay = value ? _today() : 0;
        }
        #endregion

        #region DebugSlots - 칸 목록 ("1 마나 탄 · 2 - …", 키 차례)
        [DebugControl("메모라이즈", "칸")]
        string DebugSlots
        {
            get
            {
                // 칸 목록 글
                var text = new StringBuilder();
                for (int i = 0; i < MemorizeEntry.SlotCount; i++)
                {
                    if (i > 0) text.Append(" · ");
                    text.Append(i == 0 ? "`" : (i % 10).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
                    if (_data.Spells[i] != null) text.Append(_data.Spells[i].Id);
                    else if (_data.Runes[i] != null) text.Append(_data.Runes[i].Id);
                    else text.Append('-');
                }
                return text.ToString();
            }
        }
        #endregion

        #region DebugClearAll - 칸을 다 비움 (기회와 상관없이)
        [DebugControl("메모라이즈", "칸 다 비우기")]
        string DebugClearAll()
        {
            Array.Clear(_data.Spells, 0, MemorizeEntry.SlotCount);
            Array.Clear(_data.Runes, 0, MemorizeEntry.SlotCount);
            Changed?.Invoke();
            return "칸 11개를 비움";
        }
        #endregion
    }
}
#endif
