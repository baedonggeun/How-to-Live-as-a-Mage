using System;
using UnityEngine;

namespace Mage
{
    /// <summary>섬의 사는 자리 하나 (EcosystemSO 칸): 어느 종이 어디에 사는지. 바뀌지 않는 것만 있고, 몇 마리인지는 HabitatEntry</summary>
    [Serializable]
    public sealed class HabitatSiteEntry
    {
        /// <summary>자리 id (섬 씬의 자리 id와 같음)</summary>
        [SerializeField] string _id;

        /// <summary>사는 종</summary>
        [SerializeField] HerdKind _kind;

        /// <summary>지역 (1~3)</summary>
        [SerializeField, Min(1)] int _region = 1;

        /// <summary>남다른 점</summary>
        [SerializeField] HabitatTraits _traits;

        /// <summary>정문에서 동쪽으로 (km)</summary>
        [SerializeField] double _east;

        /// <summary>정문에서 북쪽으로 (km)</summary>
        [SerializeField] double _north;

        /// <summary>여기까지 변이한 지역이 뻗는 차원문 후보 번호 (0~11. 거의 다 비어 있음. '섬 만들기' 창이 잼)</summary>
        [SerializeField] int[] _mutators;

        /// <summary>자리 id</summary>
        public string Id => _id;

        /// <summary>사는 종</summary>
        public HerdKind Kind => _kind;

        /// <summary>지역 (1~3)</summary>
        public int Region => _region;

        /// <summary>정문에서 동쪽으로 (km)</summary>
        public double East => _east;

        /// <summary>정문에서 북쪽으로 (km)</summary>
        public double North => _north;

        #region Has - 그 남다른 점이 있는지
        /// <param name="trait">남다른 점</param>
        public bool Has(HabitatTraits trait) => (_traits & trait) != 0;
        #endregion

        #region IsMutatedBy - 그 차원문 후보 둘레의 변이한 지역 안인지
        /// <param name="candidate">차원문 후보 번호 (0~11)</param>
        public bool IsMutatedBy(int candidate) => Array.IndexOf(_mutators, candidate) >= 0;
        #endregion

#if UNITY_EDITOR
        #region SetMutators - 여기까지 변이한 지역이 뻗는 차원문 후보를 적음 (에디터 전용, 섬 만들기 창이 부름)
        /// <param name="candidates">차원문 후보 번호</param>
        public void SetMutators(int[] candidates) => _mutators = candidates;
        #endregion
#endif
    }
}
