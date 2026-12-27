using UnityEngine;

namespace Mage
{
    /// <summary>자원 군락 하나 (ResourceSites 프리팹의 자식, 로직 없음). 섬 만들기 창이 도면 자리마다 놓고 칸을 채움. 모양만 있고 아직 못 주움. 보이고 숨기는 건 ResourceController</summary>
    public sealed class ResourceView : MonoBehaviour
    {
        /// <summary>종류 이름 (도면. 화면에는 안 나옴)</summary>
        [SerializeField] string _kind;

        /// <summary>딸린 차원문 id (없으면 빔: 늘 보임)</summary>
        [SerializeField] string _portal;

        /// <summary>그 차원문의 몇째 후보에 딸렸는지 (0부터. 딸린 차원문이 없으면 안 씀)</summary>
        [SerializeField, Min(0)] int _candidate;

        /// <summary>낮과 밤에 모습이 다른 것 (없으면 비움)</summary>
        [SerializeField] ResourceLookView[] _looks;

        /// <summary>종류 이름</summary>
        public string Kind => _kind;

        /// <summary>딸린 차원문 id (없으면 빔)</summary>
        public string Portal => _portal;

        /// <summary>그 차원문의 몇째 후보에 딸렸는지</summary>
        public int Candidate => _candidate;

        /// <summary>낮과 밤에 모습이 다른 것</summary>
        public ResourceLookView[] Looks => _looks;
    }
}
