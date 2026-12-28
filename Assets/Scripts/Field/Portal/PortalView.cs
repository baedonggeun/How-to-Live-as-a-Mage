using UnityEngine;

namespace Mage
{
    /// <summary>차원문 표지 (Portal.prefab 루트, 로직 없음). 차원문 캡슐이 후보 자리 중 그 판에 열린 곳으로 옮김. 자식으로 둔 적 자리(변이 짐승)도 같이 옮겨짐. 판 데이터 키는 id</summary>
    public sealed class PortalView : MonoBehaviour
    {
        /// <summary>차원문 id (씬 안에서 겹치지 않게. 판 데이터 키. 인스펙터에서만 정함)</summary>
        [SerializeField] string _id;

        /// <summary>있는 지역 (1~3. 인스펙터에서만 정함)</summary>
        [SerializeField, Min(1)] int _region = 1;

        /// <summary>후보 자리 (바닥 높이, 앞 = 문이 보는 쪽. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform[] _sites;

        /// <summary>둘레의 변이한 지역 (이 표지의 자식. 없으면 비움. 인스펙터에서만 연결)</summary>
        [SerializeField] MutatedAreaView _area;

        /// <summary>차원문 id</summary>
        public string Id => _id;

        /// <summary>있는 지역</summary>
        public int Region => _region;

        /// <summary>후보 자리</summary>
        public Transform[] Sites => _sites;

        /// <summary>둘레의 변이한 지역 (없으면 null)</summary>
        public MutatedAreaView Area => _area;
    }
}
