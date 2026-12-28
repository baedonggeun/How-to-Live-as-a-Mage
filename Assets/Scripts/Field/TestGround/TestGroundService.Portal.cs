#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    // 차원문 몬스터 불러내기: 슬라임과 크리스탈 웜은 마법사 앞에, 샐러맨더는 화산 둘레처럼 변이한 붉은 땅 가운데에
    public sealed partial class TestGroundService
    {
        /// <summary>슬라임을 불러내는 거리 (m, 마법사 앞). 밟아야 깨어남</summary>
        const float SlimeDistance = 8f;

        /// <summary>크리스탈 웜을 불러내는 거리 (m, 마법사 앞). 걷는 소리는 여기서부터 안 들림</summary>
        const float WormDistance = 20f;

        /// <summary>슬라임</summary>
        static readonly (string name, string prefab, string data) Slime = ("슬라임", "Slime", "Slime");

        /// <summary>크리스탈 웜</summary>
        static readonly (string name, string prefab, string data) CrystalWorm = ("크리스탈 웜", "CrystalWorm", "CrystalWorm");

        /// <summary>샐러맨더</summary>
        static readonly (string name, string prefab, string data) Salamander = ("샐러맨더", "Salamander", "Salamander");

        /// <summary>불러낼 슬라임 수</summary>
        int _slimes = 1;

        /// <summary>평지의 붉은 땅 (작고 둥근 변이한 지역. 평지를 꺼낼 때 찾음)</summary>
        MutatedAreaView _redGround;

        #region OpenMutatedArea - 평지의 붉은 땅을 현장 규칙에 등록함 (평지를 꺼낼 때)
        void OpenMutatedArea()
        {
            _redGround = _ground.GetComponentInChildren<MutatedAreaView>();
            _field.RegisterMutatedArea(_redGround);
        }
        #endregion

        #region DebugSlimes - 불러낼 슬라임 수 (1마리 이상)
        [DebugControl("몬스터", "슬라임 수")]
        int DebugSlimes
        {
            get => _slimes;
            set => _slimes = Mathf.Max(1, value);
        }
        #endregion

        #region DebugSpawnSlimes - 정한 수의 슬라임을 마법사 앞 8m에 깔아 둠
        [DebugControl("몬스터", "슬라임 불러내기")]
        string DebugSpawnSlimes()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 무리가 깔릴 곳, 무리 번호
            Vector3 center = Ahead(SlimeDistance);
            int pack = _nextPack++;
            for (int i = 0; i < _slimes; i++) Spawn(Slime, center, pack, _slimes > 1 ? PackSpread : 0f);
            return string.Format(CultureInfo.InvariantCulture, "슬라임 {0}마리를 앞 {1:F0}m에 물웅덩이처럼 깔아 둠. 밟으면 부풀었다가 삼킴. 불이나 얼음 주문을 쓰면 뱉음", _slimes, SlimeDistance);
        }
        #endregion

        #region DebugSpawnWorm - 크리스탈 웜 한 마리를 마법사 앞 20m 땅속에
        [DebugControl("몬스터", "크리스탈 웜 불러내기")]
        string DebugSpawnWorm()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            Spawn(CrystalWorm, Ahead(WormDistance), _nextPack++, 0f);
            return string.Format(CultureInfo.InvariantCulture, "크리스탈 웜을 앞 {0:F0}m 땅속에. 걷거나 뛰면 발소리를 쫓아오고, 멈춰 서면 못 찾음. 바위 주문을 떨어뜨리면 그리로 솟음", WormDistance);
        }
        #endregion

        #region DebugSpawnSalamander - 샐러맨더 한 마리를 붉은 땅 가운데에
        [DebugControl("몬스터", "샐러맨더 불러내기")]
        string DebugSpawnSalamander()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 붉은 땅 가운데
            Vector3 center = _redGround.transform.position;
            Spawn(Salamander, center, _nextPack++, 0f);
            return string.Format(CultureInfo.InvariantCulture, "샐러맨더를 붉은 땅 가운데({0})에. 붉은 땅(반지름 {1:F0}m) 안으로 들어가면 쫓아오고, 가까이 가면 둘레에 불을 뿜음", Where(center), _redGround.Size);
        }
        #endregion

        #region OnEnemyRegistered - 현장에 몬스터가 새로 생김 (현장 규칙 알림): 평지 위면 불러낸 것으로 셈 (둘로 나뉜 작은 슬라임도 치우기와 세기에 들어감)
        /// <param name="enemy">새 몬스터</param>
        void OnEnemyRegistered(EnemyController enemy)
        {
            if (Contains(enemy.transform.position)) _spawned.Add(enemy);
        }
        #endregion
    }
}
#endif
