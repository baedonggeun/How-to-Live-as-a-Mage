using UnityEngine;
using UnityEngine.Localization.Components;

namespace Mage
{
    /// <summary>주문 그리기 칸 참조 (그리기 칸 루트. 책상·손에 든 코덱스 주문 연습과 숲 HUD가 같이 씀). 그림 칸은 다 칸을 꽉 채우고 마법진 단위(반지름 198)를 칸 짧은 변에 맞춤</summary>
    public sealed class SpellDrawView : MonoBehaviour
    {
        /// <summary>마법진 장식·바탕 (늘 보임. 인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _frame;

        /// <summary>따라 그릴 룬 그림 (반투명 안내. 인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _guide;

        /// <summary>켜진 룬 그림 (인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _glyphs;

        /// <summary>그린 획 (인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _ink;

        /// <summary>펜 점 (그리는 동안만 켬. 칸 가운데 기준. 인스펙터에서만 연결)</summary>
        [SerializeField] RectTransform _pen;

        /// <summary>양피지 그림판 (그리는 동안만 켬. 칸을 꽉 채움. 안 보이게 두려면 비움. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _board;

        /// <summary>칸 판정·완성·취소·갈무리 글 (키는 컨트롤러가 넣음. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _result;

        /// <summary>안내 글 (주문 선택 전 Cast/cast.select, 고른 뒤 Cast/cast.hint. 키는 컨트롤러가 넣음. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _hint;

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

        /// <summary>안내 글</summary>
        public LocalizeStringEvent Hint => _hint;
    }
}