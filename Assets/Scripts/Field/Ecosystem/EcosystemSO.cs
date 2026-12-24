using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 생태계의 바뀌지 않는 데이터: 종마다 사는 자리, 차원문 후보 열둘과 번진 만큼의 넓이. 기획 계산 모형의 자료(isle11.json)에서 옮긴 것이라 손으로 고치지 않고, 섬이 바뀌면 다시 옮김. 자리의 차례가 첫날 뽑는 차례</summary>
    [CreateAssetMenu(fileName = "Ecosystem", menuName = "Mage/Ecosystem")]
    public sealed class EcosystemSO : ScriptableObject
    {
        /// <summary>차원문 하나에 후보 자리 수</summary>
        public const int CandidatesPerPortal = 3;

        /// <summary>넓이를 잰 칸 수 (걸어서 17m마다)</summary>
        const int AreaSteps = 51;

        /// <summary>가장 멀리 읽는 칸 (마지막 칸 바로 앞)</summary>
        const double LastStep = 49.999;

        /// <summary>종마다 사는 자리</summary>
        [SerializeField] HabitatSiteEntry[] _sites;

        /// <summary>차원문 후보 자리 (수정 동굴 셋, 화산 셋, 하늘섬 셋, 가라앉은 신전 셋)</summary>
        [SerializeField] HabitatSiteEntry[] _candidates;

        /// <summary>후보마다 번짐이 걸어서 17m씩 넓어질 때의 넓이 (km². 후보 하나에 51칸씩 이어 붙임)</summary>
        [SerializeField] double[] _areas;

        /// <summary>종마다 사는 자리 (읽기 전용)</summary>
        public IReadOnlyList<HabitatSiteEntry> Sites => _sites;

        /// <summary>차원문 후보 자리 (읽기 전용)</summary>
        public IReadOnlyList<HabitatSiteEntry> Candidates => _candidates;

        #region AreaAt - 그 후보에서 번짐이 그만큼 왔을 때의 넓이 (km². 칸 사이는 곧게 이음)
        /// <param name="candidate">차원문 후보 번호 (0~11)</param>
        /// <param name="walk">번진 거리 (걸어서 1.7km = 1)</param>
        public double AreaAt(int candidate, double walk)
        {
            // 칸 번호 (마지막 칸 바로 앞에서 멈춤)
            double at = Math.Min(LastStep, walk * 100);
            int index = (int)Math.Floor(at);
            // 앞 칸의 넓이
            double from = _areas[candidate * AreaSteps + index];
            return from + (_areas[candidate * AreaSteps + index + 1] - from) * (at - index);
        }
        #endregion
    }
}
