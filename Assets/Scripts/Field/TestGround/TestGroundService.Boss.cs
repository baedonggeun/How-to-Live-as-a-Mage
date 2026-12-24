#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    // 보스 불러내기: 고블린 족장은 고블린과 한 무리로, 슬라임 퀸은 둘레에 슬라임을 깔아 두고. 체력을 1/4씩 깎아 체력에 따라 하는 행동을 바로 봄
    public sealed partial class TestGroundService
    {
        /// <summary>보스를 불러내는 거리 (m, 마법사 앞). 알아채는 거리 18m 밖</summary>
        const float BossDistance = 26f;

        /// <summary>퀸 둘레에 슬라임을 까는 거리 (m)</summary>
        const float QueenSlimeRing = 10f;

        /// <summary>한 번에 깎는 보스 체력 (전체 대비)</summary>
        const float BossCut = 0.25f;

        /// <summary>고블린 족장</summary>
        static readonly (string name, string prefab, string data) GoblinChief = ("고블린 족장", "GoblinChief", "GoblinChief");

        /// <summary>슬라임 퀸</summary>
        static readonly (string name, string prefab, string data) SlimeQueen = ("슬라임 퀸", "SlimeQueen", "SlimeQueen");

        /// <summary>족장과 같이 나올 고블린 수</summary>
        int _chiefGoblins = 4;

        /// <summary>퀸 둘레에 깔릴 슬라임 수</summary>
        int _queenSlimes = 6;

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

        #region DebugQueenSlimes - 퀸 둘레에 깔릴 슬라임 수 (0 이상)
        [DebugControl("몬스터", "퀸 둘레의 슬라임 수")]
        int DebugQueenSlimes
        {
            get => _queenSlimes;
            set => _queenSlimes = Mathf.Max(0, value);
        }
        #endregion

        #region DebugSpawnQueen - 슬라임 퀸을 마법사 앞 26m에, 그 둘레 10m에 정한 수의 슬라임을 고르게 깔아 둠 (저마다 다른 무리라서 하나를 잡아도 퀸은 모름)
        [DebugControl("몬스터", "슬라임 퀸 불러내기")]
        string DebugSpawnQueen()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 퀸이 설 곳
            Vector3 center = Ahead(BossDistance);
            Spawn(SlimeQueen, center, _nextPack++, 0f);
            for (int i = 0; i < _queenSlimes; i++) Spawn(Slime, OnGround(GimmickCalculator.OnRing(center, GimmickCalculator.RingSlot(0f, i, _queenSlimes), QueenSlimeRing)), _nextPack++, 0f);
            return string.Format(CultureInfo.InvariantCulture, "슬라임 퀸을 {1}에, 둘레 10m에 슬라임 {0}마리. 16m 안으로 가면 알아챔. 멀리 있으면 그림자를 드리우고 뛰어올라 덮치고, 가까이 있으면 삼킴. 20초마다 슬라임을 불러 합쳐 체력을 되찾고, 체력이 1/4 줄 때마다 슬라임 셋이 떨어져 나옴", _queenSlimes, Where(center));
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
