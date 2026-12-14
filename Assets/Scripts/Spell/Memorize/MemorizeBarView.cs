using UnityEngine;
using UnityEngine.Localization.Components;

namespace Mage
{
    /// <summary>메모라이즈 칸 줄 참조 (MemorizeBar.prefab 루트. 숲은 Canvas/Hud, 전초기지는 Canvas 바로 아래): 칸을 넣을 자리, 칸 프리팹, 칸 위 기회 글</summary>
    public sealed class MemorizeBarView : MonoBehaviour
    {
        /// <summary>칸을 넣을 자리 (HorizontalLayoutGroup. 인스펙터에서만 연결)</summary>
        [SerializeField] RectTransform _slots;

        /// <summary>칸 프리팹 (MemorizeSlot.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] MemorizeSlotView _slotPrefab;

        /// <summary>칸 위 기회 글 (Codex/codex.memorize.chance·chance_edit·editing. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _chanceText;

        /// <summary>칸을 넣을 자리</summary>
        public RectTransform Slots => _slots;

        /// <summary>칸 프리팹</summary>
        public MemorizeSlotView SlotPrefab => _slotPrefab;

        /// <summary>기회 글</summary>
        public LocalizeStringEvent ChanceText => _chanceText;
    }
}
