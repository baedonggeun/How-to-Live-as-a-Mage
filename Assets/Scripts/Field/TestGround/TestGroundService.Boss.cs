#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    // 보스 불러내기: 고블린 족장은 고블린과 한 무리로. 체력을 1/4씩 깎아 체력에 따라 하는 행동을 바로 봄
    public sealed partial class TestGroundService
    {
        /// <summary>보스를 불러내는 거리 (m, 마법사 앞). 알아채는 거리 18m 밖</summary>
        const float BossDistance = 26f;

        /// <summary>한 번에 깎는 보스 체력 (전체 대비)</summary>
        const float BossCut = 0.25f;

        /// <summary>고블린 족장</summary>
        static readonly (string name, string prefab, string data) GoblinChief = ("고블린 족장", "GoblinChief", "GoblinChief");

        /// <summary>족장과 같이 나올 고블린 수</summary>
        int _chiefGoblins = 4;

        #region DebugChiefGoblins - 족장과 같이 나올 고블린 수 (0 이상)
        [DebugControl("몬스터", "족장의 고블린 수")]
        int DebugChiefGoblins
        {
            get => _chiefGoblins;
            set => _chiefGoblins = Mathf.Max(0, value);
        }
        #endregion

        #region DebugSpawnChief - 고블린 족장과 정한 수의 고블린을 한 무리로 마법사 앞 26m에
        [DebugControl("몬스터", "고블린 족장 불러내기")]
        string DebugSpawnChief()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 무리가 설 곳, 무리 번호
            Vector3 center = Ahead(BossDistance);
            int pack = _nextPack++;
            Spawn(GoblinChief, center, pack, 0f);
            for (int i = 0; i < _chiefGoblins; i++) Spawn(Goblin, center, pack);
            return string.Format(CultureInfo.InvariantCulture, "고블린 족장과 고블린 {0}마리를 {1}에. 18m 안으로 가면 알아챔. 6~8초마다 내 자리에 붉은 원을 띄우고, 체력이 절반이 되면 부하 셋을 부름", _chiefGoblins, Where(center));
        }
        #endregion

        #region DebugCutBoss - 불러낸 몬스터 중 가장 튼튼한 것(보스)의 체력을 1/4 깎음
        [DebugControl("몬스터", "보스 체력 1/4 깎기")]
        string DebugCutBoss()
        {
            // 가장 튼튼한 몬스터
            EnemyController boss = null;
            foreach (EnemyController enemy in _spawned)
                if (enemy != null && enemy.Unit.IsAlive && (boss == null || enemy.Unit.MaxHp > boss.Unit.MaxHp)) boss = enemy;
            if (boss == null) return "불러낸 몬스터가 없음";
            boss.Unit.TakeDamage(boss.Unit.MaxHp * BossCut, null);
            return string.Format(CultureInfo.InvariantCulture, "{0} 체력 {1:F0} / {2:F0}", boss.name, boss.Unit.Hp, boss.Unit.MaxHp);
        }
        #endregion
    }
}
#endif
