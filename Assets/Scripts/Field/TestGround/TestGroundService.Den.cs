#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Mage
{
    // 거미굴: 굴과 거미줄을 현장 규칙에 잇고, 거대 거미를 굴 둘레 나무 위와 굴 안에 나눠 불러냄
    public sealed partial class TestGroundService
    {
        /// <summary>나무 위에 올릴 수 있는 수</summary>
        const int TreeSpiders = 3;

        /// <summary>거대 거미</summary>
        static readonly (string name, string prefab, string data) GiantSpider = ("거대 거미", "GiantSpider", "GiantSpider");

        /// <summary>평지의 거미굴</summary>
        DenView _den;

        /// <summary>불러낼 거대 거미 수</summary>
        int _spiders = 6;

        #region OpenDen - 평지의 거미굴과 거미줄을 현장 규칙에 이음 (평지를 꺼낼 때)
        void OpenDen()
        {
            _den = _ground.GetComponentInChildren<DenView>();
            _field.RegisterDen(_den);
            foreach (WebController web in _ground.GetComponentsInChildren<WebController>()) web.Init(_field);
        }
        #endregion

        #region DebugSpiders - 불러낼 거대 거미 수 (1마리 이상)
        [DebugControl("몬스터", "거대 거미 수")]
        int DebugSpiders
        {
            get => _spiders;
            set => _spiders = Mathf.Max(1, value);
        }
        #endregion

        #region DebugSpawnSpiders - 정한 수의 거대 거미를 굴 어귀에서 가까운 나무 위(절반, 3마리까지)와 굴 안에
        [DebugControl("몬스터", "거대 거미 불러내기 (거미굴)")]
        string DebugSpawnSpiders()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 어귀에서 가까운 차례의 나무, 무리 번호, 나무 위에 올릴 수
            List<TreeView> trees = _ground.GetComponentsInChildren<TreeView>().OrderBy(tree => (tree.transform.position - _den.Mouth.position).sqrMagnitude).ToList();
            int pack = _nextPack++;
            int perched = Mathf.Min(TreeSpiders, (_spiders + 1) / 2);
            for (int i = 0; i < _spiders; i++)
            {
                if (i < perched) Spawn(GiantSpider, trees[i].transform.position, pack, 0f);
                else Spawn(GiantSpider, _den.transform.position, pack);
            }
            return string.Format(CultureInfo.InvariantCulture, "거대 거미 {0}마리를 거미굴({1})에. {2}마리는 어귀 앞 나무 위에 숨음. 맨 앞 사람이 그 밑을 지나면 감아서 굴로 끌고 가고, 나머지는 길을 막음. 감기면 F로 풀거나 불 주문을 쓸 것",
                _spiders, _den.Mouth.position.ToString("F0"), perched);
        }
        #endregion

        #region DebugReweave - 탄 거미줄을 다시 침
        [DebugControl("몬스터", "거미줄 다시 치기")]
        string DebugReweave()
        {
            if (_ground == null) return "먼저 [시험용 평지로]";
            // 평지의 거미줄
            WebController[] webs = _ground.GetComponentsInChildren<WebController>(true);
            foreach (WebController web in webs) web.Weave();
            return string.Format(CultureInfo.InvariantCulture, "거미줄 {0}곳을 다시 침", webs.Length);
        }
        #endregion
    }
}
#endif
