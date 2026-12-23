#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    // 나는 몬스터 불러내기: 와이번은 마법사 앞에, 하피 무리는 높은 둥지 바위 위에
    public sealed partial class TestGroundService
    {
        /// <summary>와이번을 불러내는 거리 (m, 마법사 앞)</summary>
        const float WyvernDistance = 30f;

        /// <summary>와이번</summary>
        static readonly (string name, string prefab, string data) Wyvern = ("와이번", "Wyvern", "Wyvern");

        /// <summary>하피</summary>
        static readonly (string name, string prefab, string data) Harpy = ("하피", "Harpy", "Harpy");

        /// <summary>불러낼 하피 수</summary>
        int _harpies = 4;

        #region OpenTrees - 평지의 나무를 현장 규칙에 등록함 (평지를 꺼낼 때. 나무 밑으로는 하늘에서 못 내려옴)
        void OpenTrees()
        {
            foreach (TreeView tree in _ground.GetComponentsInChildren<TreeView>()) _field.RegisterTree(tree);
        }
        #endregion

        #region DebugSpawnWyvern - 와이번 한 마리를 마법사 앞 30m에
        [DebugControl("몬스터", "와이번 불러내기")]
        string DebugSpawnWyvern()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            Spawn(Wyvern, Ahead(WyvernDistance), _nextPack++, 0f);
            return string.Format(CultureInfo.InvariantCulture, "와이번을 앞 {0:F0}m에. 날아올라 그림자로 두 번 지나간 다음 한 사람을 채 올렸다가 떨어뜨리고, 그다음부터 내리꽂음. 하늘에 있을 때 전기 주문을 맞히면 떨어짐. 나무 밑으로는 못 내려옴", WyvernDistance);
        }
        #endregion

        #region DebugHarpies - 불러낼 하피 수 (1마리 이상)
        [DebugControl("몬스터", "하피 수")]
        int DebugHarpies
        {
            get => _harpies;
            set => _harpies = Mathf.Max(1, value);
        }
        #endregion

        #region DebugSpawnHarpies - 정한 수의 하피 무리를 둥지 바위 위에
        [DebugControl("몬스터", "하피 무리 불러내기 (둥지)")]
        string DebugSpawnHarpies()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 둥지 바위 위, 벼랑 위, 무리 번호
            Vector3 nest = _ground.Find("Nest/Top").position;
            int pack = _nextPack++;
            for (int i = 0; i < _harpies; i++) Spawn(Harpy, nest, pack, _harpies > 1 ? 2f : 0f);
            return string.Format(CultureInfo.InvariantCulture, "하피 {0}마리를 둥지({1})에. 30m 안으로 가면 하나가 노래로 모험가 둘을 홀리고, 하나가 사람을 채 둥지로 데려감. 비탈로 올라가는 벼랑({2}) 위에서 싸우면 홀린 모험가가 벼랑에서 떨어짐", _harpies, Where(nest), Where(_ground.Find("Bluff/Top").position));
        }
        #endregion
    }
}
#endif
