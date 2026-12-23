#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    // 고블린 불러내기: 역할(고블린·전투병·사수·홉고블린·주술사)마다 정한 수를 한 무리로 섞어 마법사 앞에
    public sealed partial class TestGroundService
    {
        /// <summary>고블린 무리를 불러내는 거리 (m, 마법사 앞). 알아채는 거리 18m 밖</summary>
        const float GoblinDistance = 26f;

        /// <summary>고블린</summary>
        static readonly (string name, string prefab, string data) Goblin = ("고블린", "Goblin", "Goblin");

        /// <summary>고블린 전투병</summary>
        static readonly (string name, string prefab, string data) GoblinSoldier = ("고블린 전투병", "GoblinSoldier", "GoblinSoldier");

        /// <summary>고블린 사수</summary>
        static readonly (string name, string prefab, string data) GoblinArcher = ("고블린 사수", "GoblinArcher", "GoblinArcher");

        /// <summary>홉고블린</summary>
        static readonly (string name, string prefab, string data) Hobgoblin = ("홉고블린", "Hobgoblin", "Hobgoblin");

        /// <summary>고블린 주술사</summary>
        static readonly (string name, string prefab, string data) GoblinShaman = ("고블린 주술사", "GoblinShaman", "GoblinShaman");

        /// <summary>불러낼 고블린 수</summary>
        int _goblins = 3;

        /// <summary>불러낼 전투병 수</summary>
        int _soldiers = 2;

        /// <summary>불러낼 사수 수</summary>
        int _archers = 1;

        /// <summary>불러낼 홉고블린 수</summary>
        int _hobgoblins = 1;

        /// <summary>불러낼 주술사 수</summary>
        int _shamans = 1;

        #region DebugGoblins - 불러낼 고블린 수 (0 이상)
        [DebugControl("몬스터", "고블린 수")]
        int DebugGoblins
        {
            get => _goblins;
            set => _goblins = Mathf.Max(0, value);
        }
        #endregion

        #region DebugSoldiers - 불러낼 고블린 전투병 수 (0 이상)
        [DebugControl("몬스터", "고블린 전투병 수")]
        int DebugSoldiers
        {
            get => _soldiers;
            set => _soldiers = Mathf.Max(0, value);
        }
        #endregion

        #region DebugArchers - 불러낼 고블린 사수 수 (0 이상)
        [DebugControl("몬스터", "고블린 사수 수")]
        int DebugArchers
        {
            get => _archers;
            set => _archers = Mathf.Max(0, value);
        }
        #endregion

        #region DebugHobgoblins - 불러낼 홉고블린 수 (0 이상)
        [DebugControl("몬스터", "홉고블린 수")]
        int DebugHobgoblins
        {
            get => _hobgoblins;
            set => _hobgoblins = Mathf.Max(0, value);
        }
        #endregion

        #region DebugShamans - 불러낼 고블린 주술사 수 (0 이상)
        [DebugControl("몬스터", "고블린 주술사 수")]
        int DebugShamans
        {
            get => _shamans;
            set => _shamans = Mathf.Max(0, value);
        }
        #endregion

        #region DebugSpawnGoblins - 역할마다 정한 수를 한 무리로 마법사 앞 26m에
        [DebugControl("몬스터", "고블린 무리 불러내기")]
        string DebugSpawnGoblins()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 역할마다 수
            var roles = new[] { (Goblin, _goblins), (GoblinSoldier, _soldiers), (GoblinArcher, _archers), (Hobgoblin, _hobgoblins), (GoblinShaman, _shamans) };
            // 무리가 설 곳, 무리 번호, 불러낸 수
            Vector3 center = Ahead(GoblinDistance);
            int pack = _nextPack++;
            int total = 0;
            foreach (var (kind, count) in roles)
            {
                for (int i = 0; i < count; i++) Spawn(kind, center, pack);
                total += count;
            }
            if (total == 0) return "역할마다 수가 다 0임";
            return string.Format(CultureInfo.InvariantCulture, "고블린 {0}마리를 한 무리로 {1}에. 18m 안으로 가면 알아채고, 절반이 쓰러지면 달아남", total, Where(center));
        }
        #endregion
    }
}
#endif
