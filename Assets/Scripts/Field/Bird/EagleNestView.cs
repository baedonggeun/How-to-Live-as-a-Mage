using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>독수리 둥지 (산양 절벽마다 하나. 씬 표지, 로직 없음)</summary>
    public sealed class EagleNestView : MonoBehaviour
    {
        /// <summary>앉는 자리 (자리마다 한 마리. 앞 = 둥지에서 내다보는 쪽)</summary>
        [SerializeField] Transform[] _seats;

        /// <summary>앉는 자리</summary>
        public IReadOnlyList<Transform> Seats => _seats;
    }
}
