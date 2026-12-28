using UnityEngine;

namespace Mage
{
    /// <summary>현장 화면·씬 참조 (Island 씬 Field 오브젝트)</summary>
    public sealed class FieldView : MonoBehaviour
    {
        /// <summary>1인칭 조작 (씬의 Player. 인스펙터에서만 연결)</summary>
        [SerializeField] PlayerController _player;

        /// <summary>바라본 지점 찾기 (씬의 Player. 인스펙터에서만 연결)</summary>
        [SerializeField] InteractDetector _detector;

        /// <summary>마법사 몸 (씬의 Player. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldUnitController _playerUnit;

        /// <summary>현장 시전 (씬의 Player. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldCastController _cast;

        /// <summary>안개 밝히기 (씬의 Player. 인스펙터에서만 연결)</summary>
        [SerializeField] FogRevealController _fogReveal;

        /// <summary>숲 HUD 참조 (Canvas/Hud. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldHudView _hud;

        /// <summary>숲 HUD 바인더 (Canvas/Hud. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldHudUIBinder _hudBinder;

        /// <summary>들어오면 서는 곳 (숲 가운데 전초기지 정문 밖, 숲을 봄. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _entry;

        /// <summary>죽은 뒤 용병이 도망치는 곳 (닫힌 정문 앞. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _exitPoint;

        /// <summary>차원문 표지 (Portals 자식. 자리는 차원문 캡슐이 정함. 인스펙터에서만 연결)</summary>
        [SerializeField] PortalView[] _portals;

        /// <summary>섬 땅 지도 데이터 (어느 땅·지역·바닥인지. 인스펙터에서만 연결)</summary>
        [SerializeField] LandMapSO _landMap;

        /// <summary>무리가 사는 자리 (던전 자리는 뺌. 인스펙터에서만 연결)</summary>
        [SerializeField] SpawnPointView[] _spawnPoints;

        /// <summary>종마다 무리가 어떻게 이루어지는지 (Data/Herds. 인스펙터에서만 연결)</summary>
        [SerializeField] HerdSO[] _herds;

        /// <summary>무리가 세운 건물 (고블린 동굴·초소·오크 야영지. SpawnPoints 자리의 자식. 인스펙터에서만 연결)</summary>
        [SerializeField] CampView[] _camps;

        /// <summary>거미굴 (SpawnPoints 자리의 자식. 인스펙터에서만 연결)</summary>
        [SerializeField] DenView[] _dens;

        /// <summary>드라이어드 숲(맨 앞)과 거미굴 둘레의 나무 묶음 (SpawnPoints 자리의 자식. 인스펙터에서만 연결)</summary>
        [SerializeField] GroveController[] _groves;

        /// <summary>동물이 숨는 곳 (토끼 굴·산양 절벽·비버 물가. 인스펙터에서만 연결)</summary>
        [SerializeField] HideoutView[] _hideouts;

        /// <summary>섬의 새 (BirdSites 프리팹. 앉는 자리·독수리 둥지. 인스펙터에서만 연결)</summary>
        [SerializeField] BirdsView _birds;

        /// <summary>적 프리팹 (Enemy.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] EnemyController _enemyPrefab;

        /// <summary>용병 프리팹 (Mercenary.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] MercenaryController _mercenaryPrefab;

        /// <summary>두고 온 용병을 다시 묶을 때 몸에 감을 거미줄 프리팹 (Cocoon.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] CocoonController _cocoonPrefab;

        /// <summary>떨어진 금화 프리팹 (GoldPile.prefab, 지점 id gold. 인스펙터에서만 연결)</summary>
        [SerializeField] InteractPointView _goldPilePrefab;

        /// <summary>횃불 프리팹 (Torch.prefab, 지점 id torch. 인스펙터에서만 연결)</summary>
        [SerializeField] TorchView _torchPrefab;

        /// <summary>소탕을 끝낸 뒤 목표 (정문으로 돌아가기. 인스펙터에서만 연결)</summary>
        [SerializeField] ObjectiveSO _returnObjective;

        /// <summary>숲 시계 (Field 오브젝트. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldClockController _clock;

        /// <summary>하늘·빛·날씨 (Sky 프리팹. 인스펙터에서만 연결)</summary>
        [SerializeField] SkyController _sky;

        /// <summary>풀 (섬 지형에만 있음. 없으면 비움)</summary>
        [SerializeField] GrassController _grass;

        /// <summary>밤 불빛 (모닥불·빛버섯. NightLights 오브젝트. 인스펙터에서만 연결)</summary>
        [SerializeField] NightLightController _nightLights;

        /// <summary>자원 군락 (ResourceSites 프리팹. 인스펙터에서만 연결)</summary>
        [SerializeField] ResourceController _resources;

        /// <summary>고블린 던전 씬 참조 (Dungeon 오브젝트. 인스펙터에서만 연결)</summary>
        [SerializeField] DungeonView _dungeon;

        /// <summary>두 손 (씬의 Player/Head/Hands. 인스펙터에서만 연결)</summary>
        [SerializeField] HandsController _hands;

        /// <summary>메모라이즈 칸 줄 (MemorizeBar 프리팹, 화면 가운데 아래. 인스펙터에서만 연결)</summary>
        [SerializeField] MemorizeBarController _memorizeBar;

        /// <summary>화면 양피지 (Parchment 프리팹, Canvas/Hud/Parchment. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellDrawController _draw;

        /// <summary>1인칭 조작</summary>
        public PlayerController Player => _player;

        /// <summary>바라본 지점 찾기</summary>
        public InteractDetector Detector => _detector;

        /// <summary>마법사 몸</summary>
        public FieldUnitController PlayerUnit => _playerUnit;

        /// <summary>현장 시전</summary>
        public FieldCastController Cast => _cast;

        /// <summary>안개 밝히기</summary>
        public FogRevealController FogReveal => _fogReveal;

        /// <summary>숲 HUD 참조</summary>
        public FieldHudView Hud => _hud;

        /// <summary>숲 HUD 바인더</summary>
        public FieldHudUIBinder HudBinder => _hudBinder;

        /// <summary>들어오면 서는 곳</summary>
        public Transform Entry => _entry;

        /// <summary>죽은 뒤 용병이 도망치는 곳</summary>
        public Transform ExitPoint => _exitPoint;

        /// <summary>차원문 표지</summary>
        public PortalView[] Portals => _portals;

        /// <summary>섬 땅 지도 데이터</summary>
        public LandMapSO LandMap => _landMap;

        /// <summary>무리가 사는 자리</summary>
        public SpawnPointView[] SpawnPoints => _spawnPoints;

        /// <summary>종마다 무리 데이터</summary>
        public HerdSO[] Herds => _herds;

        /// <summary>무리가 세운 건물</summary>
        public CampView[] Camps => _camps;

        /// <summary>거미굴</summary>
        public DenView[] Dens => _dens;

        /// <summary>드라이어드 숲(맨 앞)과 거미굴 둘레의 나무 묶음</summary>
        public GroveController[] Groves => _groves;

        /// <summary>동물이 숨는 곳</summary>
        public HideoutView[] Hideouts => _hideouts;

        /// <summary>섬의 새</summary>
        public BirdsView Birds => _birds;

        /// <summary>적 프리팹</summary>
        public EnemyController EnemyPrefab => _enemyPrefab;

        /// <summary>용병 프리팹</summary>
        public MercenaryController MercenaryPrefab => _mercenaryPrefab;

        /// <summary>두고 온 용병을 다시 묶을 때 몸에 감을 거미줄 프리팹</summary>
        public CocoonController CocoonPrefab => _cocoonPrefab;

        /// <summary>떨어진 금화 프리팹</summary>
        public InteractPointView GoldPilePrefab => _goldPilePrefab;

        /// <summary>횃불 프리팹</summary>
        public TorchView TorchPrefab => _torchPrefab;

        /// <summary>소탕을 끝낸 뒤 목표</summary>
        public ObjectiveSO ReturnObjective => _returnObjective;

        /// <summary>숲 시계</summary>
        public FieldClockController Clock => _clock;

        /// <summary>하늘·빛·날씨</summary>
        public SkyController Sky => _sky;

        /// <summary>풀 (없으면 null)</summary>
        public GrassController Grass => _grass;

        /// <summary>밤 불빛 (모닥불·빛버섯)</summary>
        public NightLightController NightLights => _nightLights;

        /// <summary>자원 군락</summary>
        public ResourceController Resources => _resources;

        /// <summary>고블린 던전 씬 참조</summary>
        public DungeonView Dungeon => _dungeon;

        /// <summary>두 손 (왼손 코덱스, 오른손 지팡이)</summary>
        public HandsController Hands => _hands;

        /// <summary>메모라이즈 칸 줄</summary>
        public MemorizeBarController MemorizeBar => _memorizeBar;

        /// <summary>화면 양피지</summary>
        public SpellDrawController Draw => _draw;
    }
}
