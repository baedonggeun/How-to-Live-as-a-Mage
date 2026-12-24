using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>한 종의 무리가 어떻게 이루어지는지: 섞이는 몬스터, 떨어져 서는 거리, 몇 마리가 같이 움직이는지. 몇 마리인지는 생태계가 정함</summary>
    [CreateAssetMenu(fileName = "Herd", menuName = "Mage/Herd")]
    public sealed class HerdSO : ScriptableObject
    {
        /// <summary>어느 종의 무리인지</summary>
        [SerializeField] HerdKind _kind;

        /// <summary>무리를 이루는 몬스터 (앞에 적은 것이 가운데에 섬)</summary>
        [SerializeField] HerdRoleEntry[] _roles = { };

        /// <summary>서로 떨어져 서는 거리 (m)</summary>
        [SerializeField, Min(0.5f)] float _spacing = 2.5f;

        /// <summary>같이 움직이는 수 (하나가 알아채면 같이 덤빔). 0이면 무리가 다 같이, 1이면 저마다 따로 (슬라임)</summary>
        [SerializeField, Min(0)] int _packSize;

        /// <summary>어느 종의 무리인지</summary>
        public HerdKind Kind => _kind;

        /// <summary>무리를 이루는 몬스터</summary>
        public IReadOnlyList<HerdRoleEntry> Roles => _roles;

        /// <summary>서로 떨어져 서는 거리 (m)</summary>
        public float Spacing => _spacing;

        /// <summary>같이 움직이는 수 (0이면 다 같이)</summary>
        public int PackSize => _packSize;

        #region Sight - 무리가 나타나는 거리 (가장 큰 몬스터에 맞춤)
        public float Sight
        {
            get
            {
                // 가장 먼 거리
                float sight = 0f;
                foreach (HerdRoleEntry role in _roles) sight = Mathf.Max(sight, role.Sight);
                return sight;
            }
        }
        #endregion
    }
}
