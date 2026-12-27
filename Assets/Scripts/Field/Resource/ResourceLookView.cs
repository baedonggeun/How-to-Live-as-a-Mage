using UnityEngine;

namespace Mage
{
    /// <summary>낮과 밤에 모습이 다른 자원 하나 (달맞이꽃·벼락 맞은 나무·별똥돌 프리팹의 루트, 로직 없음). 바꾸는 건 ResourceController</summary>
    public sealed class ResourceLookView : MonoBehaviour
    {
        /// <summary>해가 떠 있을 때만 보이는 묶음 (없으면 비움. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _day;

        /// <summary>해가 졌을 때만 보이는 묶음 (없으면 비움. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _night;

        /// <summary>해가 떠 있을 때만 보이는 묶음 (없으면 null)</summary>
        public GameObject Day => _day;

        /// <summary>해가 졌을 때만 보이는 묶음 (없으면 null)</summary>
        public GameObject Night => _night;
    }
}
