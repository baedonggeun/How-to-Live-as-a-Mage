#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    // 오크 불러내기: 역할(전사·사냥꾼·광전사·멧돼지 기수·주술사)마다 정한 수를 한 무리로 섞어 마법사 앞에
    public sealed partial class TestGroundService
    {
        /// <summary>오크 무리를 불러내는 거리 (m, 마법사 앞). 알아채는 거리 20m 밖</summary>
        const float OrcDistance = 28f;

        /// <summary>오크 전사</summary>
        static readonly (string name, string prefab, string data) OrcWarrior = ("오크 전사", "OrcWarrior", "OrcWarrior");

        /// <summary>오크 사냥꾼</summary>
        static readonly (string name, string prefab, string data) OrcHunter = ("오크 사냥꾼", "OrcHunter", "OrcHunter");

        /// <summary>오크 광전사</summary>
        static readonly (string name, string prefab, string data) OrcBerserker = ("오크 광전사", "OrcBerserker", "OrcBerserker");

        /// <summary>오크 멧돼지 기수</summary>
        static readonly (string name, string prefab, string data) OrcBoarRider = ("오크 멧돼지 기수", "OrcBoarRider", "OrcBoarRider");

        /// <summary>오크 주술사</summary>
        static readonly (string name, string prefab, string data) OrcShaman = ("오크 주술사", "OrcShaman", "OrcShaman");

        /// <summary>불러낼 오크 전사 수</summary>
        int _orcWarriors = 1;

        /// <summary>불러낼 오크 사냥꾼 수</summary>
        int _orcHunters = 1;

        /// <summary>불러낼 오크 광전사 수</summary>
        int _orcBerserkers = 1;

        /// <summary>불러낼 오크 멧돼지 기수 수</summary>
        int _orcBoarRiders = 1;

        /// <summary>불러낼 오크 주술사 수</summary>
        int _orcShamans = 1;

        #region DebugOrcWarriors - 불러낼 오크 전사 수 (0 이상)
        [DebugControl("몬스터", "오크 전사 수")]
        int DebugOrcWarriors
        {
            get => _orcWarriors;
            set => _orcWarriors = Mathf.Max(0, value);
        }
        #endregion

        #region DebugOrcHunters - 불러낼 오크 사냥꾼 수 (0 이상)
        [DebugControl("몬스터", "오크 사냥꾼 수")]
        int DebugOrcHunters
        {
            get => _orcHunters;
            set => _orcHunters = Mathf.Max(0, value);
        }
        #endregion

        #region DebugOrcBerserkers - 불러낼 오크 광전사 수 (0 이상)
        [DebugControl("몬스터", "오크 광전사 수")]
        int DebugOrcBerserkers
        {
            get => _orcBerserkers;
            set => _orcBerserkers = Mathf.Max(0, value);
        }
        #endregion

        #region DebugOrcBoarRiders - 불러낼 오크 멧돼지 기수 수 (0 이상)
        [DebugControl("몬스터", "오크 멧돼지 기수 수")]
        int DebugOrcBoarRiders
        {
            get => _orcBoarRiders;
            set => _orcBoarRiders = Mathf.Max(0, value);
        }
        #endregion

        #region DebugOrcShamans - 불러낼 오크 주술사 수 (0 이상)
        [DebugControl("몬스터", "오크 주술사 수")]
        int DebugOrcShamans
        {
            get => _orcShamans;
            set => _orcShamans = Mathf.Max(0, value);
        }
        #endregion

        #region DebugSpawnOrcs - 역할마다 정한 수를 한 무리로 마법사 앞 28m에
        [DebugControl("몬스터", "오크 무리 불러내기")]
        string DebugSpawnOrcs()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 역할마다 수
            var roles = new[] { (OrcWarrior, _orcWarriors), (OrcHunter, _orcHunters), (OrcBerserker, _orcBerserkers), (OrcBoarRider, _orcBoarRiders), (OrcShaman, _orcShamans) };
            // 무리가 설 곳, 무리 번호, 불러낸 수
            Vector3 center = Ahead(OrcDistance);
            int pack = _nextPack++;
            int total = 0;
            foreach (var (kind, count) in roles)
            {
                for (int i = 0; i < count; i++) Spawn(kind, center, pack);
                total += count;
            }
            if (total == 0) return "역할마다 수가 다 0임";
            return string.Format(CultureInfo.InvariantCulture, "오크 {0}마리를 한 무리로 {1}에. 20m 안으로 가면 알아채고, 절반이 쓰러지면 달아남 (북의 효과가 남은 동안은 안 달아남)", total, Where(center));
        }
        #endregion
    }
}
#endif
