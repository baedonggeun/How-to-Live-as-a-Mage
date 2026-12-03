using UnityEngine;
using UnityEngine.Localization;

namespace Mage
{
    /// <summary>의뢰 하나 (길드 임무 게시판에 붙음). 목록 첫 칸은 첫 주 의뢰(튜토리얼), 나머지는 주마다 뽑혀 붙음</summary>
    [CreateAssetMenu(fileName = "Quest", menuName = "Mage/Quest")]
    public sealed class QuestSO : ScriptableObject
    {
        /// <summary>바뀌지 않는 id (forest_01 …)</summary>
        [SerializeField] string _id;

        /// <summary>의뢰 이름 (Quest 테이블 quest.{id}.title)</summary>
        [SerializeField] LocalizedString _title;

        /// <summary>의뢰 설명 (Quest 테이블 quest.{id}.desc)</summary>
        [SerializeField] LocalizedString _description;

        /// <summary>원정 기간 (일). 첫 출발 때 경비병이 (플레이어 + 용병) × 기간 인분 식량을 봄. 게시판에 보임</summary>
        [SerializeField, Min(1)] int _days = 3;

        /// <summary>소탕 대상 몬스터 (숲에서 이 몬스터를 다 쓰러뜨리면 의뢰 목표 달성). 비면 소탕 없음</summary>
        [SerializeField] MonsterSO _target;

        /// <summary>의뢰 기간 (일, 게시판에 붙는 날부터 셈. 마감날이 지난 뒤 보고하면 실패). 0이면 원정 기간(_days)과 같음 (튜토리얼 의뢰)</summary>
        [SerializeField, Min(0)] int _periodDays;

        /// <summary>숲에서 소탕하는 동안 목표 (임무 일지. 첫 의뢰는 ForestClear, 다른 의뢰는 QuestHunt)</summary>
        [SerializeField] ObjectiveSO _objective;

        /// <summary>보고하면 받는 금화 (임시)</summary>
        [SerializeField, Min(0)] int _rewardGold;

        /// <summary>보상 연구가 다중 룬 마법 연구인지 (어려운 의뢰. 줄 게 없으면 룬 주문 연구). 끄면 룬 주문 연구만 (줄 게 없으면 금화만)</summary>
        [SerializeField] bool _magicReward;

        /// <summary>바뀌지 않는 id</summary>
        public string Id => _id;

        /// <summary>의뢰 이름</summary>
        public LocalizedString Title => _title;

        /// <summary>의뢰 설명</summary>
        public LocalizedString Description => _description;

        /// <summary>원정 기간 (일)</summary>
        public int Days => _days;

        /// <summary>소탕 대상 몬스터 (없으면 null)</summary>
        public MonsterSO Target => _target;

        /// <summary>의뢰 기간 (일, 0이면 원정 기간)</summary>
        public int PeriodDays => _periodDays > 0 ? _periodDays : _days;

        /// <summary>숲에서 소탕하는 동안 목표 (없으면 null)</summary>
        public ObjectiveSO Objective => _objective;

        /// <summary>보고하면 받는 금화</summary>
        public int RewardGold => _rewardGold;

        /// <summary>보상 연구가 다중 룬 마법 연구인지</summary>
        public bool MagicReward => _magicReward;
    }
}
