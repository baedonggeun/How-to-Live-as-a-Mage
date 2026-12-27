using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>한 종의 무리가 어떻게 이루어지고 하루를 어떻게 보내는지: 섞이는 몬스터, 떨어져 서는 거리, 몇 마리가 한 조로 같이 움직이는지와 조마다 모이는 자리, 조마다 맡는 일. 몇 마리인지와 어느 단계인지는 생태계가 정함</summary>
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

        /// <summary>수가 적어도 이만큼의 조로 나눔 (한 조에 둘은 있게). 0이면 안 나눔</summary>
        [SerializeField, Min(0)] int _leastPacks;

        /// <summary>날아다니는 종인지 (걸어서 못 가는 곳으로도 나감)</summary>
        [SerializeField] bool _flies;

        /// <summary>조가 맡는 일 (조마다 차례로 하나씩 돌아가며 맡음. 우두머리의 조는 늘 사는 자리에 있음). 비우면 하루 내내 사는 자리 둘레를 돎</summary>
        [SerializeField] DutyEntry[] _duties = { };

        /// <summary>사냥하거나 시체를 찾으러 가는 가장 먼 거리 (m. 하는 일에 사냥이 있는 때만)</summary>
        [SerializeField, Min(0f)] float _huntReach;

        /// <summary>다른 종이 잡았거나 파티가 남긴 시체를 찾아가 먹는지 (먹던 짐승은 물러남)</summary>
        [SerializeField] bool _scavenges;

        /// <summary>보면 달아나는 종</summary>
        [SerializeField] HerdKind[] _fears = { };

        /// <summary>만나면 싸우는 종 (그 종이 겁내지 않을 만큼 모여 있을 때만)</summary>
        [SerializeField] HerdKind[] _rivals = { };

        /// <summary>무리가 이만큼 모이면 겁내던 종을 안 피함. 0이면 늘 겁냄</summary>
        [SerializeField, Min(0)] int _braveSize;

        /// <summary>제 몸보다 안 큰 시체를 둥지로 가져가 모아 두는지 (사냥하는 때에만)</summary>
        [SerializeField] bool _hoards;

        /// <summary>파티가 하나만 잡으면 남은 것이 밤에 파티를 찾아가는지</summary>
        [SerializeField] bool _avenges;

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

        /// <summary>수가 적어도 이만큼의 조로 나눔 (0이면 안 나눔)</summary>
        public int LeastPacks => _leastPacks;

        /// <summary>날아다니는 종인지</summary>
        public bool Flies => _flies;

        /// <summary>조가 맡는 일 (비었으면 하루 내내 사는 자리 둘레)</summary>
        public IReadOnlyList<DutyEntry> Duties => _duties;

        /// <summary>사냥하거나 시체를 찾으러 가는 가장 먼 거리 (m)</summary>
        public float HuntReach => _huntReach;

        /// <summary>시체를 찾아가 먹는지</summary>
        public bool Scavenges => _scavenges;

        /// <summary>보면 달아나는 종</summary>
        public IReadOnlyList<HerdKind> Fears => _fears;

        /// <summary>겁내던 종을 안 피하게 되는 수 (0이면 늘 겁냄)</summary>
        public int BraveSize => _braveSize;

        /// <summary>시체를 둥지로 가져가 모아 두는지</summary>
        public bool Hoards => _hoards;

        /// <summary>파티가 하나만 잡으면 남은 것이 밤에 파티를 찾아가는지</summary>
        public bool Avenges => _avenges;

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

        #region IsAfraidOf - 그 종을 보면 달아나는지
        /// <param name="kind">종</param>
        public bool IsAfraidOf(HerdKind kind) => Array.IndexOf(_fears, kind) >= 0;
        #endregion

        #region IsRival - 그 종을 만나면 싸우는지
        /// <param name="kind">종</param>
        public bool IsRival(HerdKind kind) => Array.IndexOf(_rivals, kind) >= 0;
        #endregion

        #region FindReach - 어느 조든 사는 자리에서 가장 멀리 나가는 거리 (m, 사냥하러 가고 파티를 찾아가는 거리까지)
        public float FindReach()
        {
            // 지금까지 가장 먼 거리
            float reach = _huntReach;
            foreach (DutyEntry duty in _duties) reach = Mathf.Max(reach, duty.Reach);
            return reach;
        }
        #endregion
    }
}
