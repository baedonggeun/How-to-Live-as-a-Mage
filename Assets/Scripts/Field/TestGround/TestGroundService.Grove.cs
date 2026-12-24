#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    // 드라이어드 숲: 평지의 숲을 현장 규칙에 잇고, 거기 사는 드라이어드와 트렌트를 불러냄
    public sealed partial class TestGroundService
    {
        /// <summary>트렌트를 세우는 곳 (숲 반지름 대비)</summary>
        const float TreantRing = 0.7f;

        /// <summary>드라이어드</summary>
        static readonly (string name, string prefab, string data) Dryad = ("드라이어드", "Dryad", "Dryad");

        /// <summary>트렌트</summary>
        static readonly (string name, string prefab, string data) Treant = ("트렌트", "Treant", "Treant");

        /// <summary>평지의 드라이어드 숲과 그 무리 번호</summary>
        GroveController _grove;
        int _grovePack;

        /// <summary>불러낼 드라이어드 수</summary>
        int _dryads = 2;

        /// <summary>불러낼 트렌트 수</summary>
        int _treants = 1;

        #region OpenGrove - 평지의 드라이어드 숲을 현장 규칙에 이음 (평지를 꺼낼 때)
        void OpenGrove()
        {
            _grove = _ground.GetComponentInChildren<GroveController>();
            _grovePack = _nextPack++;
            _grove.Init(_field, _grovePack);
            _field.RegisterGrove(_grove);
        }
        #endregion

        #region DebugDryads - 불러낼 드라이어드 수 (0 이상)
        [DebugControl("몬스터", "드라이어드 수")]
        int DebugDryads
        {
            get => _dryads;
            set => _dryads = Mathf.Max(0, value);
        }
        #endregion

        #region DebugTreants - 불러낼 트렌트 수 (0 이상)
        [DebugControl("몬스터", "트렌트 수")]
        int DebugTreants
        {
            get => _treants;
            set => _treants = Mathf.Max(0, value);
        }
        #endregion

        #region DebugSpawnGrove - 정한 수의 드라이어드를 숲 가운데에(가까운 나무에 깃듦), 트렌트를 숲 둘레에
        [DebugControl("몬스터", "드라이어드·트렌트 불러내기 (숲)")]
        string DebugSpawnGrove()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            for (int i = 0; i < _dryads; i++) Spawn(Dryad, _grove.transform.position, _grovePack);
            for (int i = 0; i < _treants; i++) Spawn(Treant, GimmickCalculator.OnRing(_grove.transform.position, 360f * i / _treants, _grove.Radius * TreantRing), _grovePack, 0f);
            return string.Format(CultureInfo.InvariantCulture, "드라이어드 {0}·트렌트 {1}을 숲({2})에. 그냥 지나가면 안 덤빔. 나무를 불 주문으로 태우거나 트렌트를 때리면 숲이 닫히고 덤빔. 꽃이 핀 나무를 주문으로 맞히면 드라이어드가 떨어짐. 숲을 벗어나면 5초 뒤에 돌아감",
                _dryads, _treants, _grove.transform.position.ToString("F0"));
        }
        #endregion

        #region DebugRegrow - 숲의 싸움을 끝내고, 타거나 트렌트로 깬 나무를 되돌림
        [DebugControl("몬스터", "드라이어드 숲 되돌리기")]
        string DebugRegrow()
        {
            if (_ground == null) return "먼저 [시험용 평지로]";
            _grove.Regrow();
            return "타거나 트렌트로 깬 나무를 다 되돌림";
        }
        #endregion
    }
}
#endif
