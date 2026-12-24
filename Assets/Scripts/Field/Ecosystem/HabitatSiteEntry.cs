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

        /// <summary>차원문 후보 열둘에서 번짐이 여기까지 오는 거리 (걸어서 1.7km = 1)</summary>
        [SerializeField] double[] _portalWalks;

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

        #region PortalWalk - 그 차원문 후보에서 번짐이 여기까지 오는 거리 (걸어서 1.7km = 1)
        /// <param name="candidate">차원문 후보 번호 (0~11)</param>
        public double PortalWalk(int candidate) => _portalWalks[candidate];
        #endregion
    }
}
