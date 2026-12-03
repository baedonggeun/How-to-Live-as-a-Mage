using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Mage
{
    /// <summary>게시판 의뢰 카드 참조 (QuestCard 프리팹 루트): 이름·설명·원정·기간·보상 줄·상태 줄(받은 의뢰만)·버튼(이번 주 의뢰만)</summary>
    public sealed class QuestCardView : MonoBehaviour
    {
        /// <summary>의뢰 이름 (인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _title;

        /// <summary>의뢰 설명 (인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _description;

        /// <summary>원정·기간·보상 줄 (Hub/hub.board.info. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _info;

        /// <summary>상태 줄 (받은 의뢰: 남은 기간·소탕 끝냄·기간 지남. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _status;

        /// <summary>받기·바꾸기 버튼 (인스펙터에서만 연결)</summary>
        [SerializeField] Button _button;

        /// <summary>버튼 글자 (인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _buttonLabel;

        /// <summary>의뢰 이름</summary>
        public LocalizeStringEvent Title => _title;

        /// <summary>의뢰 설명</summary>
        public LocalizeStringEvent Description => _description;

        /// <summary>원정·기간·보상 줄</summary>
        public LocalizeStringEvent Info => _info;

        /// <summary>상태 줄</summary>
        public LocalizeStringEvent Status => _status;

        /// <summary>받기·바꾸기 버튼</summary>
        public Button Button => _button;

        /// <summary>버튼 글자</summary>
        public LocalizeStringEvent ButtonLabel => _buttonLabel;
    }
}
