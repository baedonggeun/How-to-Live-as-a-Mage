using UnityEngine;

namespace Mage
{
    /// <summary>차원문 둘레의 변이한 지역 하나 (씬 참조): 이 자리(문)에서 땅 표면을 따라 크기만큼까지. 모양은 후보 자리마다 미리 재어 둔 것 가운데 차원문 캡슐이 고르고, 재어 둔 모양이 없으면 둥긂 (시험용 평지). 어떤 자리가 문에서 얼마나 먼지와 안인지만 답함. 현장 규칙(FieldService)에 등록해서 씀</summary>
    public sealed partial class MutatedAreaView : MonoBehaviour
    {
        /// <summary>크기 (문에서 땅 표면을 따라 이만큼까지, m. 섬에서 고치면 '섬 만들기' 창에서 다시 잼)</summary>
        [SerializeField, Min(0f)] float _size = 14f;

        /// <summary>어느 차원문 둘레인지 (0 수정 동굴, 1 화산, 2 하늘섬, 3 가라앉은 신전). 바닥 겉모습과 모양이 이 차례</summary>
        [SerializeField, Range(0, 3)] int _look = 1;

        /// <summary>재어 둔 모양 (위의 차례로 후보 자리 셋씩, 장마다 칸은 MutatedAreaCalculator. 둥글면 비움)</summary>
        [SerializeField] Texture2DArray _shapes;

        /// <summary>지금 열린 후보의 모양 (둥글면 null)</summary>
        ushort[] _cells;

        /// <summary>크기 (m)</summary>
        public float Size => _size;

        /// <summary>어느 차원문 둘레인지</summary>
        public int Look => _look;

        /// <summary>재어 둔 모양 (둥글면 null)</summary>
        public Texture2DArray Shapes => _shapes;

        /// <summary>지금 열린 후보의 모양이 몇째 장인지</summary>
        public int Shape { get; private set; }

        #region Open - 열린 후보 자리의 모양을 고름 (재어 둔 모양이 없으면 둥근 채로)
        /// <param name="site">이 차원문의 후보 자리 가운데 몇째인지</param>
        public void Open(int site)
        {
            Shape = _look * EcosystemSO.CandidatesPerPortal + site;
            _cells = _shapes != null ? _shapes.GetPixelData<ushort>(0, Shape).ToArray() : null;
        }
        #endregion

        #region DistanceTo - 문에서 그 자리까지 (m. 땅 표면을 따라 잰 거리, 둥글면 평면 거리)
        /// <param name="position">볼 자리</param>
        public float DistanceTo(Vector3 position)
        {
            // 문에서 그 자리까지
            Vector3 away = position - transform.position;
            return _cells != null ? MutatedAreaCalculator.DistanceAt(_cells, away.x, away.z) : new Vector2(away.x, away.z).magnitude;
        }
        #endregion

        #region Contains - 그 자리가 변이한 지역 안인지
        /// <param name="position">볼 자리</param>
        public bool Contains(Vector3 position) => DistanceTo(position) <= _size;
        #endregion
    }
}
