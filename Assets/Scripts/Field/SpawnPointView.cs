using UnityEngine;

namespace Mage
{
    /// <summary>적 자리 하나 = 무리 하나 (로직 없음). 현장에 들어올 때 몬스터 칸마다 수만큼 이 둘레에 놓고, 같은 자리에 놓인 적은 한 무리. 의뢰는 자리 id로 잡을 무리를 가리킴</summary>
    public sealed class SpawnPointView : MonoBehaviour
    {
        /// <summary>자리 id (씬 안에서 겹치지 않게. 쓰러뜨린 기록과 의뢰가 이 이름을 씀. 인스펙터에서만 정함)</summary>
        [SerializeField] string _id;

        /// <summary>놓을 몬스터와 수 (인스펙터에서만 연결)</summary>
        [SerializeField] SpawnEntry[] _members;

        /// <summary>자리에서 흩어 놓는 반지름 (m)</summary>
        [SerializeField, Min(0f)] float _spread = 5f;

        /// <summary>쓰러뜨린 뒤 며칠 뒤에 이 자리에 다시 생기는지 (일. 던전 안 자리는 안 씀)</summary>
        [SerializeField, Min(1)] int _returnDays = 6;

        /// <summary>자리 id</summary>
        public string Id => _id;

        /// <summary>놓을 몬스터와 수</summary>
        public SpawnEntry[] Members => _members;

        /// <summary>자리에서 흩어 놓는 반지름 (m)</summary>
        public float Spread => _spread;

        /// <summary>쓰러뜨린 뒤 며칠 뒤에 다시 생기는지 (일)</summary>
        public int ReturnDays => _returnDays;
    }
}
