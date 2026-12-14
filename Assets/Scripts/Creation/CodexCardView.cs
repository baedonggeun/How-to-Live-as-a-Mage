using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Mage
{
    /// <summary>첫 획득 코덱스 카드 참조 (CodexCard 프리팹 루트에 붙음)</summary>
    public sealed class CodexCardView : MonoBehaviour
    {
        /// <summary>고르기 토글. 켜면 금색 테두리 (인스펙터에서만 연결)</summary>
        [SerializeField] Toggle _toggle;

        /// <summary>코덱스 이름 글자. 테이블·키는 생성 캡슐이 넣음 (인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _nameText;

        /// <summary>마우스를 올리면 코덱스 이름·실린 룬·주문 툴팁 (내용은 생성 캡슐이 넣음. 인스펙터에서만 연결)</summary>
        [SerializeField] TooltipHandler _tooltip;

        /// <summary>고르기 토글</summary>
        public Toggle Toggle => _toggle;

        /// <summary>코덱스 이름 글자</summary>
        public LocalizeStringEvent NameText => _nameText;

        /// <summary>코덱스 툴팁</summary>
        public TooltipHandler Tooltip => _tooltip;
    }
}
