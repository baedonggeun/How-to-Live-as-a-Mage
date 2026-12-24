using UnityEngine;

namespace Mage
{
    /// <summary>무리가 사는 자리 하나 (로직 없음). 바깥 자리는 id만 쓰고 몇 마리가 나올지는 생태계가 정함. 던전 자리는 여기 적은 몬스터를 그 수만큼 놓음. 의뢰는 자리 id로 잡을 무리를 가리킴</summary>
    public sealed class SpawnPointView : MonoBehaviour
    {
        /// <summary>자리 id (씬 안에서 겹치지 않게. 바깥은 생태계의 자리 id와 같음. 의뢰가 이 이름을 씀. 인스펙터에서만 정함)</summary>
        [SerializeField] string _id;

        /// <summary>놓을 몬스터와 수 (던전 자리만. 인스펙터에서만 연결)</summary>
        [SerializeField] SpawnEntry[] _members;

        /// <summary>자리에서 흩어 놓는 반지름 (m, 던전 자리만)</summary>
        [SerializeField, Min(0f)] float _spread = 5f;

        /// <summary>자리 id</summary>
        public string Id => _id;

        /// <summary>놓을 몬스터와 수 (던전 자리만)</summary>
        public SpawnEntry[] Members => _members;

        /// <summary>자리에서 흩어 놓는 반지름 (m, 던전 자리만)</summary>
        public float Spread => _spread;
    }
}
