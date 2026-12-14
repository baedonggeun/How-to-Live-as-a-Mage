using UnityEngine;
using UnityEngine.Localization.Components;

namespace Mage
{
    /// <summary>메모라이즈 칸 하나 참조 (MemorizeSlot.prefab 루트): 단축키 글, 주문 이름, 마나 모자람 어둠, 양피지·조준 중 테두리, 바꿀 수 있을 때 테두리, 끄는 동안 흐림, 칸 입력</summary>
    public sealed class MemorizeSlotView : MonoBehaviour
    {
        /// <summary>단축키 글 (Codex/codex.memorize.key, 왼쪽 위. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _key;

        /// <summary>주문 이름 (빈 칸이면 숨김. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _name;

        /// <summary>마나가 모자랄 때 덮는 어둠 (인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _dim;

        /// <summary>양피지·조준 중인 칸 테두리 (인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _active;

        /// <summary>칸을 바꿀 수 있을 때 테두리 (인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _editable;

        /// <summary>칸 투명도 (끄는 동안 흐림. 인스펙터에서만 연결)</summary>
        [SerializeField] CanvasGroup _group;

        /// <summary>칸 입력 (같은 물체. 인스펙터에서만 연결)</summary>
        [SerializeField] MemorizeSlotHandler _handler;

        /// <summary>단축키 글</summary>
        public LocalizeStringEvent Key => _key;

        /// <summary>주문 이름</summary>
        public LocalizeStringEvent Name => _name;

        /// <summary>마나 모자람 어둠</summary>
        public GameObject Dim => _dim;

        /// <summary>양피지·조준 중 테두리</summary>
        public GameObject Active => _active;

        /// <summary>바꿀 수 있을 때 테두리</summary>
        public GameObject Editable => _editable;

        /// <summary>칸 투명도</summary>
        public CanvasGroup Group => _group;

        /// <summary>칸 입력</summary>
        public MemorizeSlotHandler Handler => _handler;
    }
}
