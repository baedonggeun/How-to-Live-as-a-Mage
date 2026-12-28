using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 생태계의 바뀌지 않는 데이터: 종마다 사는 자리, 차원문 후보 열둘과 둘레의 변이한 지역의 넓이. 자리는 기획 계산 모형의 자료에서 옮긴 것이라 손으로 고치지 않고, 섬의 자리가 바뀌면 다시 옮김. 변이한 지역은 '섬 만들기' 창이 재어 적음. 자리의 차례가 첫날 뽑는 차례</summary>
    [CreateAssetMenu(fileName = "Ecosystem", menuName = "Mage/Ecosystem")]
    public sealed class EcosystemSO : ScriptableObject
    {
        /// <summary>차원문 하나에 후보 자리 수</summary>
        public const int CandidatesPerPortal = 3;

        /// <summary>종마다 사는 자리</summary>
        [SerializeField] HabitatSiteEntry[] _sites;

        /// <summary>차원문 후보 자리 (수정 동굴 셋, 화산 셋, 하늘섬 셋, 가라앉은 신전 셋)</summary>
        [SerializeField] HabitatSiteEntry[] _candidates;

        /// <summary>후보마다 둘레의 변이한 지역의 넓이 (km², 바다는 뺌)</summary>
        [SerializeField] double[] _areas;

        /// <summary>종마다 사는 자리 (읽기 전용)</summary>
        public IReadOnlyList<HabitatSiteEntry> Sites => _sites;

        /// <summary>차원문 후보 자리 (읽기 전용)</summary>
        public IReadOnlyList<HabitatSiteEntry> Candidates => _candidates;

        #region AreaOf - 그 후보 둘레의 변이한 지역의 넓이 (km²)
        /// <param name="candidate">차원문 후보 번호 (0~11)</param>
        public double AreaOf(int candidate) => _areas[candidate];
        #endregion

#if UNITY_EDITOR
        #region SetAreas - 섬의 땅에서 잰 변이한 지역을 적음 (에디터 전용, 섬 만들기 창이 부름)
        /// <param name="areas">후보마다의 넓이 (km²)</param>
        /// <param name="mutates">그 후보 둘레의 변이한 지역이 그 자리까지 뻗는지</param>
        public void SetAreas(double[] areas, Func<int, HabitatSiteEntry, bool> mutates)
        {
            _areas = areas;
            foreach (HabitatSiteEntry site in _sites.Concat(_candidates))
                site.SetMutators(Enumerable.Range(0, areas.Length).Where(candidate => mutates(candidate, site)).ToArray());
        }
        #endregion
#endif
    }
}
