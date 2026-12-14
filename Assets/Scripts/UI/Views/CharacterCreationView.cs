using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Mage
{
    /// <summary>캐릭터 생성 화면 참조</summary>
    public sealed class CharacterCreationView : MonoBehaviour
    {
        /// <summary>마법사 이름 입력 칸 (인스펙터에서만 연결)</summary>
        [SerializeField] TMP_InputField _nameInput;

        /// <summary>확정 버튼 (인스펙터에서만 연결)</summary>
        [SerializeField] Button _confirmButton;

        /// <summary>룬 카드가 생길 자리 (가로 레이아웃. 인스펙터에서만 연결)</summary>
        [SerializeField, FormerlySerializedAs("_elementGrid")] RectTransform _runeGrid;

        /// <summary>룬 카드 프리팹 (인스펙터에서만 연결)</summary>
        [SerializeField, FormerlySerializedAs("_elementCardPrefab")] RuneCardView _runeCardPrefab;

        /// <summary>고른 룬 수 글자 (키 creation.rune_count, {0}/{1}. 인스펙터에서만 연결)</summary>
        [SerializeField, FormerlySerializedAs("_elementCountText")] LocalizeStringEvent _runeCountText;

        /// <summary>첫 획득 코덱스 카드가 생길 자리 (가로 레이아웃. 인스펙터에서만 연결)</summary>
        [SerializeField] RectTransform _codexGrid;

        /// <summary>첫 획득 코덱스 카드 프리팹 (인스펙터에서만 연결)</summary>
        [SerializeField] CodexCardView _codexCardPrefab;

        /// <summary>생성 화면 배경음. 비면 무음 (인스펙터에서만 연결)</summary>
        [SerializeField] SoundDataSO _bgm;

        /// <summary>마법사 이름 입력 칸</summary>
        public TMP_InputField NameInput => _nameInput;

        /// <summary>확정 버튼</summary>
        public Button ConfirmButton => _confirmButton;

        /// <summary>룬 카드가 생길 자리</summary>
        public RectTransform RuneGrid => _runeGrid;

        /// <summary>룬 카드 프리팹</summary>
        public RuneCardView RuneCardPrefab => _runeCardPrefab;

        /// <summary>고른 룬 수 글자 ({0} 고른 수, {1} 골라야 할 수)</summary>
        public LocalizeStringEvent RuneCountText => _runeCountText;

        /// <summary>첫 획득 코덱스 카드가 생길 자리</summary>
        public RectTransform CodexGrid => _codexGrid;

        /// <summary>첫 획득 코덱스 카드 프리팹</summary>
        public CodexCardView CodexCardPrefab => _codexCardPrefab;

        /// <summary>생성 화면 배경음. 비면 null</summary>
        public SoundDataSO Bgm => _bgm;
    }
}
