using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Mage
{
    /// <summary>임무 게시판 창 참조 (Boot 씬 UICanvas/QuestBoard 루트. 켜고 끄는 단위는 이 오브젝트): 받은 의뢰 칸, 이번 주 의뢰 칸, 카드 프리팹</summary>
    public sealed class QuestBoardView : MonoBehaviour
    {
        /// <summary>받은 의뢰 칸 제목 (받은 의뢰·받은 의뢰 없음. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _heldLabel;

        /// <summary>받은 의뢰 카드 자리 (VerticalLayoutGroup. 인스펙터에서만 연결)</summary>
        [SerializeField] RectTransform _heldList;

        /// <summary>이번 주 의뢰 칸 제목 (이번 주 의뢰·더 없음. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _boardLabel;

        /// <summary>이번 주 의뢰 카드 자리 (VerticalLayoutGroup. 인스펙터에서만 연결)</summary>
        [SerializeField] RectTransform _list;

        /// <summary>의뢰 카드 프리팹 (QuestCard. 인스펙터에서만 연결)</summary>
        [SerializeField] QuestCardView _cardPrefab;

        /// <summary>닫기 버튼 (인스펙터에서만 연결)</summary>
        [SerializeField] Button _closeButton;

        /// <summary>받은 의뢰 칸 제목</summary>
        public LocalizeStringEvent HeldLabel => _heldLabel;

        /// <summary>받은 의뢰 카드 자리</summary>
        public RectTransform HeldList => _heldList;

        /// <summary>이번 주 의뢰 칸 제목</summary>
        public LocalizeStringEvent BoardLabel => _boardLabel;

        /// <summary>이번 주 의뢰 카드 자리</summary>
        public RectTransform List => _list;

        /// <summary>의뢰 카드 프리팹</summary>
        public QuestCardView CardPrefab => _cardPrefab;

        /// <summary>닫기 버튼</summary>
        public Button CloseButton => _closeButton;
    }
}
