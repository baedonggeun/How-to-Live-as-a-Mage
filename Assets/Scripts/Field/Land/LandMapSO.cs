using UnityEngine;

namespace Mage
{
    /// <summary>섬 땅 지도 데이터 ('섬 깔기'가 도면 파일로 만듦. 손으로 안 고침): 칸마다 땅 번호와 바닥, 땅마다 지역. 읽는 건 LandMapService</summary>
    public sealed class LandMapSO : ScriptableObject
    {
        /// <summary>칸마다 한 바이트 (아래 네 비트 땅 번호, 위 네 비트 바닥 종류. 줄은 남→북, 칸은 서→동)</summary>
        [SerializeField] TextAsset _cells;

        /// <summary>칸 한 변 (m)</summary>
        [SerializeField, Min(0.1f)] float _cellSize = 4f;

        /// <summary>지도가 덮는 네모 (x = 동쪽, y = 북쪽, m)</summary>
        [SerializeField] Rect _area;

        /// <summary>땅 번호마다의 지역 (1~3)</summary>
        [SerializeField] int[] _regions;

        /// <summary>오르막에서 느려지는 땅 번호 (하늘섬 산)</summary>
        [SerializeField] int _mountain;

        /// <summary>땅 번호마다의 이름 (디버그 패널에만 보임. 화면 글 아님)</summary>
        [SerializeField] string[] _names;

        /// <summary>칸마다 한 바이트</summary>
        public TextAsset Cells => _cells;

        /// <summary>칸 한 변 (m)</summary>
        public float CellSize => _cellSize;

        /// <summary>지도가 덮는 네모 (x = 동쪽, y = 북쪽, m)</summary>
        public Rect Area => _area;

        /// <summary>땅 번호마다의 지역</summary>
        public int[] Regions => _regions;

        /// <summary>오르막에서 느려지는 땅 번호</summary>
        public int Mountain => _mountain;

        /// <summary>땅 번호마다의 이름 (디버그용)</summary>
        public string[] Names => _names;

#if UNITY_EDITOR
        #region Fill - 도면에서 읽은 값을 채움 (에디터 전용, 섬 만들기 창이 부름)
        /// <param name="cells">칸마다 한 바이트</param>
        /// <param name="cellSize">칸 한 변 (m)</param>
        /// <param name="area">지도가 덮는 네모</param>
        /// <param name="regions">땅 번호마다의 지역</param>
        /// <param name="mountain">오르막에서 느려지는 땅 번호</param>
        /// <param name="names">땅 번호마다의 이름</param>
        public void Fill(TextAsset cells, float cellSize, Rect area, int[] regions, int mountain, string[] names)
        {
            _cells = cells;
            _cellSize = cellSize;
            _area = area;
            _regions = regions;
            _mountain = mountain;
            _names = names;
        }
        #endregion
#endif
    }
}
