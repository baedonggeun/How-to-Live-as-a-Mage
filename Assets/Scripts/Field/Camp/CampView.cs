using UnityEngine;

namespace Mage
{
    /// <summary>무리가 세운 건물 (고블린 동굴의 목책과 망루, 고블린 초소, 오크 야영지. 사는 자리의 자식, 로직 없음). 묶음의 자식 하나하나가 건물 조각이고, 켜고 끄기와 땅에 맞추기는 CampService가 함</summary>
    public sealed class CampView : MonoBehaviour
    {
        /// <summary>이 건물을 세운 무리의 자리 (인스펙터에서만 연결)</summary>
        [SerializeField] SpawnPointView _point;

        /// <summary>단계마다 새로 서는 건물 묶음 (0번 = 누가 살면 늘, 1번 = 1단계부터 …. 앞 단계 것은 그대로 있음. 새로 서는 것이 없는 단계는 비움)</summary>
        [SerializeField] GameObject[] _stages;

        /// <summary>불탄 뒤에 남는 묶음 (안 타는 건물이면 비움)</summary>
        [SerializeField] GameObject _ruin;

        /// <summary>모닥불 (NightLights 자식. 서 있을 때도 불탄 뒤에도 보임. 없으면 비움)</summary>
        [SerializeField] GameObject _hearth;

        /// <summary>이 건물을 세운 무리의 자리</summary>
        public SpawnPointView Point => _point;

        /// <summary>단계마다 새로 서는 건물 묶음 (빈 칸은 null)</summary>
        public GameObject[] Stages => _stages;

        /// <summary>불탄 뒤에 남는 묶음 (없으면 null)</summary>
        public GameObject Ruin => _ruin;

        /// <summary>모닥불 (없으면 null)</summary>
        public GameObject Hearth => _hearth;
    }
}
