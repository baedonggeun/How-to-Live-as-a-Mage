using UnityEngine;
using UnityEngine.Localization.Components;

namespace Mage
{
    /// <summary>화면 양피지 참조 (Parchment.prefab 루트. 전초기지·숲 HUD 캔버스에 하나씩). 그림 칸은 다 칸을 꽉 채우고 마법진 단위(반지름 198)를 칸 짧은 변에 맞춤</summary>
    public sealed class SpellDrawView : MonoBehaviour
    {
        /// <summary>마법진 장식·바탕 (주문을 받은 동안. 인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _frame;

        /// <summary>따라 그릴 룬 그림 (반투명 안내. 인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _guide;

        /// <summary>켜진 룬 그림 (인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _glyphs;

        /// <summary>그린 획 (인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _ink;

        /// <summary>펜 점 (그리는 동안만 켬. 칸 가운데 기준. 인스펙터에서만 연결)</summary>
        [SerializeField] RectTransform _pen;

        /// <summary>양피지 그림판 (주문을 받은 동안만 켬. 칸을 꽉 채움. 안 보이게 두려면 비움. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _board;

        /// <summary>칸 판정·완성·취소·갈무리 글 (키는 컨트롤러가 넣음. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _result;


        /// <summary>마법진 장식·바탕</summary>
        public StrokeDrawer Frame => _frame;

        /// <summary>따라 그릴 룬 그림</summary>
        public StrokeDrawer Guide => _guide;

        /// <summary>켜진 룬 그림</summary>
        public StrokeDrawer Glyphs => _glyphs;

        /// <summary>그린 획</summary>
        public StrokeDrawer Ink => _ink;

        /// <summary>펜 점</summary>
        public RectTransform Pen => _pen;

        /// <summary>양피지 그림판 (없으면 null)</summary>
        public GameObject Board => _board;

        /// <summary>칸 판정·완성·취소·갈무리 글</summary>
        public LocalizeStringEvent Result => _result;
    }
}