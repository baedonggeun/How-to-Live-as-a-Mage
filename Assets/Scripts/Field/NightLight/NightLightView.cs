using UnityEngine;

namespace Mage
{
    /// <summary>밤 불빛 하나 (모닥불·빛버섯 프리팹. 씬 오브젝트 이름은 도면 자리 id라 '섬 깔기'가 땅에 맞춤). 켜고 끄는 건 NightLightController</summary>
    public sealed class NightLightView : MonoBehaviour
    {
        /// <summary>켜졌을 때만 보이는 묶음 (빛과 스스로 빛나는 것들. 프리팹에선 꺼 둠. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _glow;

        /// <summary>둘레를 비추는 빛 (프리팹에 적힌 세기는 화면 밝기 1일 때의 값. 인스펙터에서만 연결)</summary>
        [SerializeField] Light _light;

        /// <summary>스스로 빛나는 것들 (불꽃과 번지는 빛, 빛버섯의 갓. 더해서 그리는 재질이라 색이 검으면 안 보임. 인스펙터에서만 연결)</summary>
        [SerializeField] Renderer[] _shines;

        /// <summary>일렁이는 불꽃 (빛버섯처럼 안 일렁이면 비움. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _flame;

        /// <summary>둘레가 제 색으로 보이는 거리 (m, 기획 시작값)</summary>
        [SerializeField, Min(0f)] float _range = 11f;

        /// <summary>이 불을 피우는 무리의 자리 (빛버섯은 비움. 인스펙터에서만 연결)</summary>
        [SerializeField] SpawnPointView _camp;

        /// <summary>켜졌을 때만 보이는 묶음</summary>
        public GameObject Glow => _glow;

        /// <summary>둘레를 비추는 빛</summary>
        public Light Light => _light;

        /// <summary>스스로 빛나는 것들</summary>
        public Renderer[] Shines => _shines;

        /// <summary>일렁이는 불꽃 (없으면 null)</summary>
        public Transform Flame => _flame;

        /// <summary>둘레가 제 색으로 보이는 거리 (m)</summary>
        public float Range => _range;

        /// <summary>이 불을 피우는 무리의 자리 (없으면 null)</summary>
        public SpawnPointView Camp => _camp;
    }
}
