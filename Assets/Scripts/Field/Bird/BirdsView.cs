using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>섬의 새 씬 참조 (BirdSites 프리팹 루트, 로직 없음): 앉는 자리, 독수리 둥지, 떠돌아다니는 새의 데이터</summary>
    public sealed class BirdsView : MonoBehaviour
    {
        /// <summary>새 떼가 앉는 자리</summary>
        [SerializeField] BirdSpotView[] _spots;

        /// <summary>독수리 둥지</summary>
        [SerializeField] EagleNestView[] _nests;

        /// <summary>독수리</summary>
        [SerializeField] EagleSO _eagle;

        /// <summary>까마귀 (시체와 떨어진 물건 위를 맴돎)</summary>
        [SerializeField] BirdSO _crow;

        /// <summary>박쥐 (저녁에 동굴에서 나옴)</summary>
        [SerializeField] BirdSO _bat;

        /// <summary>작은 새 (몬스터가 다가오는 쪽의 나무와 풀숲에서 날아오름)</summary>
        [SerializeField] BirdSO _small;

        /// <summary>새 떼가 앉는 자리</summary>
        public IReadOnlyList<BirdSpotView> Spots => _spots;

        /// <summary>독수리 둥지</summary>
        public IReadOnlyList<EagleNestView> Nests => _nests;

        /// <summary>독수리</summary>
        public EagleSO Eagle => _eagle;

        /// <summary>까마귀</summary>
        public BirdSO Crow => _crow;

        /// <summary>박쥐</summary>
        public BirdSO Bat => _bat;

        /// <summary>작은 새</summary>
        public BirdSO Small => _small;
    }
}
