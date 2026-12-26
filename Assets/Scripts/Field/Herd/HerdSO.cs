using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>한 종의 무리가 어떻게 이루어지는지: 섞이는 몬스터, 떨어져 서는 거리, 몇 마리가 한 조로 같이 움직이는지와 조마다 모이는 자리. 몇 마리인지와 어느 단계인지는 생태계가 정함</summary>
    [CreateAssetMenu(fileName = "Herd", menuName = "Mage/Herd")]
    public sealed class HerdSO : ScriptableObject
    {
        /// <summary>어느 종의 무리인지</summary>
        [SerializeField] HerdKind _kind;

        /// <summary>무리를 이루는 몬스터 (앞에 적은 것이 가운데에 섬)</summary>
        [SerializeField] HerdRoleEntry[] _roles = { };

        /// <summary>서로 떨어져 서는 거리 (m)</summary>
        [SerializeField, Min(0.5f)] float _spacing = 2.5f;

        /// <summary>한 조의 수 (하나가 알아채면 그 조가 같이 덤빔). 0이면 무리가 다 한 조, 1이면 저마다 따로 (슬라임)</summary>
        [SerializeField, Min(0)] int _packSize;

        /// <summary>조마다 모이는 자리 (사는 자리에서 본 m, +Z가 앞. 조 차례). 비우면 조와 상관없이 다 사는 자리 둘레에 섬</summary>
        [SerializeField] Vector3[] _packSpots = { };

        /// <summary>어느 종의 무리인지</summary>
        public HerdKind Kind => _kind;

        /// <summary>무리를 이루는 몬스터</summary>
        public IReadOnlyList<HerdRoleEntry> Roles => _roles;

        /// <summary>서로 떨어져 서는 거리 (m)</summary>
        public float Spacing => _spacing;

        /// <summary>한 조의 수 (0이면 다 한 조)</summary>
        public int PackSize => _packSize;

        /// <summary>조마다 모이는 자리 (비었으면 다 사는 자리 둘레)</summary>
        public IReadOnlyList<Vector3> PackSpots => _packSpots;

        #region SightOf - 그 무리가 나타나는 거리 (지금 나올 몬스터 가운데 가장 큰 것에 맞춤)
        /// <param name="habitat">무리의 지금 모습</param>
        public float SightOf(HabitatSpec habitat)
        {
            // 가장 먼 거리
            float sight = 0f;
            foreach (HerdRoleEntry role in _roles)
                if (role.IsRest || role.CountIn(habitat) > 0) sight = Mathf.Max(sight, role.Sight);
            return sight;
        }
        #endregion
    }
}
