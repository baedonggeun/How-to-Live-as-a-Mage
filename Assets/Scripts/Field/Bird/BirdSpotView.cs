using UnityEngine;

namespace Mage
{
    /// <summary>새 한 떼가 앉는 자리 (씬 표지, 로직 없음). 땅마다 네댓 곳</summary>
    public sealed class BirdSpotView : MonoBehaviour
    {
        /// <summary>어떤 새인지</summary>
        [SerializeField] BirdSO _bird;

        /// <summary>몇 마리가 앉는지</summary>
        [SerializeField, Min(1)] int _count = 1;

        /// <summary>어떤 새인지</summary>
        public BirdSO Bird => _bird;

        /// <summary>몇 마리가 앉는지</summary>
        public int Count => _count;
    }
}
