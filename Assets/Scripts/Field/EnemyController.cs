using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>현장 적 하나 (v1 규칙): 프리팹에 기믹(EnemyGimmick)이 붙어 있으면 위에서부터 보고 지금 할 수 있는 첫 기믹을 하고, 할 기믹이 없으면 기본 행동을 함. 기본 행동은 집 둘레를 돌다가 알아채는 거리 안에 파티가 오면 무리째 깨어 쫓아옴 → 닿으면 0.26초 준비 뒤 때림. 대상이 46m 넘게 떨어지면 포기하고 그 자리를 집으로. 죽으면 누운 시체. 상태 이상이면 이동·공격이 느려지거나 멈추고 그 색이 섞임. 북의 효과가 남은 동안은 빨라지고 표시를 켬. 수치는 MonsterSO, 편·체력·상태 이상은 같은 오브젝트의 FieldUnitController</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed partial class EnemyController : MonoBehaviour
    {
        /// <summary>쫓던 대상이 이보다 멀면 포기 (m, v1)</summary>
        public const float GiveUpDistance = 46f;

        /// <summary>쉴 때 걷는 속도 배율 (v1)</summary>
        const float WanderSpeedScale = 0.3f;

        /// <summary>다음 돌아다닐 곳을 고르기까지 최소 시간 (초, v1)</summary>
        const float WanderWaitMin = 2f;

        /// <summary>다음 돌아다닐 곳을 고르기까지 최대 시간 (초, v1)</summary>
        const float WanderWaitMax = 5f;

        /// <summary>둘레를 살피는 간격 (초). 알아채기와 기믹 고르기를 이때만 함</summary>
        const float SenseSeconds = 0.2f;

        /// <summary>쫓는 길을 다시 구하는 간격 (초)</summary>
        const float RepathSeconds = 0.25f;

        /// <summary>크기 1일 때 몸 반지름 (m)</summary>
        const float BaseRadius = 0.5f;

        /// <summary>크기 1일 때 몸 높이 (m)</summary>
        const float BaseHeight = 1.6f;

        /// <summary>크기 1일 때 콜라이더 반지름 (m)</summary>
        const float BaseColliderRadius = 0.45f;

        /// <summary>상태 이상 색을 섞는 비율 (0 몬스터 색 ~ 1 상태 이상 색)</summary>
        const float StatusTintAmount = 0.6f;

        /// <summary>회색 도형 색 셰이더 속성 (URP)</summary>
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>상태 이상마다 섞을 색 (앞이 먼저 보임: 빙결 > 구속 > 진흙 > 감전 > 화상 > 식음)</summary>
        static readonly (FieldStatus status, Color color)[] StatusTints =
        {
            (FieldStatus.Freeze, new Color(0.6f, 0.85f, 1f)),
            (FieldStatus.Root, new Color(0.35f, 0.8f, 0.35f)),
            (FieldStatus.Mud, new Color(0.45f, 0.32f, 0.2f)),
            (FieldStatus.Shock, new Color(1f, 0.95f, 0.3f)),
            (FieldStatus.Burn, new Color(1f, 0.35f, 0.1f)),
            (FieldStatus.Chill, new Color(0.28f, 0.33f, 0.42f)),
        };

        /// <summary>적 상태</summary>
        enum EnemyState
        {
            /// <summary>집 둘레를 돌며 쉼</summary>
            Idle,

            /// <summary>대상을 쫓거나 때림</summary>
            Chase,

            /// <summary>떨어진 금화로 감 (줍는 몬스터)</summary>
            Fetch,

            /// <summary>주운 금화를 보관 장소로 가져감</summary>
            Carry,

            /// <summary>죽음 (시체)</summary>
            Dead,
        }

        /// <summary>움직임 (같은 오브젝트. 인스펙터에서만 연결)</summary>
        [SerializeField] NavMeshAgent _agent;

        /// <summary>체력·편 (같은 오브젝트. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldUnitController _unit;

        /// <summary>회색 도형 묶음 (크기·눕힘. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _visual;

        /// <summary>색을 칠할 도형 (인스펙터에서만 연결)</summary>
        [SerializeField] Renderer[] _renderers;

        /// <summary>몸 콜라이더 (크기에 맞춤, 죽으면 끔. 인스펙터에서만 연결)</summary>
        [SerializeField] CapsuleCollider _collider;

        /// <summary>쉴 때 집 둘레에서 돌아다니는 반지름 (m, v1). 0이면 안 돌아다니고 그 자리에 엎드려 숨어 있음 (표범)</summary>
        [SerializeField, Min(0f)] float _wanderRadius = 8f;

        /// <summary>무리의 어른인지 (부모 늑대·어른 멧돼지. 어른이 다 쓰러지면 달아나는 무리가 있음)</summary>
        [SerializeField] bool _leader;

        /// <summary>도형이 프리팹 재질 색을 그대로 쓰는지 (종마다 재질을 따로 둔 프리팹). 끄면 몬스터 데이터 색을 칠함</summary>
        [SerializeField] bool _ownMaterial;

        /// <summary>현장 규칙 (Init에서 받음. 시체는 null)</summary>
        FieldService _service;

        /// <summary>지금 상태</summary>
        EnemyState _state;

        /// <summary>집 (쉴 때 이 둘레를 돎. 포기하면 그 자리로 바뀜)</summary>
        Vector3 _home;

        /// <summary>쫓는 대상 (없으면 null)</summary>
        FieldUnitController _target;

        /// <summary>다음 공격까지 남은 시간 (초)</summary>
        float _cooldown;

        /// <summary>공격 준비 남은 시간 (초, 0이면 준비 안 함)</summary>
        float _wind;

        /// <summary>다음 돌아다닐 곳을 고르기까지 (초)</summary>
        float _wanderWait;

        /// <summary>다음 길 구하기까지 (초)</summary>
        float _repath;

        /// <summary>다음 살피기까지 (초). 적마다 처음 값을 달리 해서 한 프레임에 안 몰림</summary>
        float _senseLeft;

        /// <summary>마지막으로 정한 걷는 속도 (m/s, 상태 이상 배율 전)</summary>
        float _moveSpeed;

        /// <summary>26m 안의 마법사를 노리는 적인지 (태어날 때 정함)</summary>
        bool _focusMage;

        /// <summary>색 칠하기 (처음 쓸 때 만듦)</summary>
        MaterialPropertyBlock _block;

        /// <summary>몬스터 데이터</summary>
        public MonsterSO Monster { get; private set; }

        /// <summary>적 자리 키 ({자리 id}.{번호}). 쓰러지면 판 데이터에 이 키로 남음</summary>
        public string SpawnKey { get; private set; }

        /// <summary>무리 번호 (같은 적 자리에서 나온 적끼리 같음)</summary>
        public int Pack { get; private set; }

        /// <summary>집 (지도 목표 표시에 씀)</summary>
        public Vector3 Home => _home;

        /// <summary>체력·편</summary>
        public FieldUnitController Unit => _unit;

        /// <summary>쫓는 대상 (쫓는 중이 아니거나, 달아나기처럼 안 싸우는 기믹을 하는 중이면 null)</summary>
        public FieldUnitController Target => Fighting ? _target : null;

        /// <summary>이번 프레임이 둘레를 살필 차례인지 (0.2초마다)</summary>
        public bool Sensing { get; private set; }

        /// <summary>들고 있는 금화 (줍는 몬스터)</summary>
        public int CarriedGold { get; private set; }

        /// <summary>죽음 (이 적)</summary>
        public event System.Action<EnemyController> Died;

        #region Init - 살아 있는 적으로 시작: 크기·색, 체력, 속도, 마법사 노림 여부를 정하고 현장 규칙에 등록
        /// <param name="monster">몬스터 데이터</param>
        /// <param name="service">현장 규칙</param>
        /// <param name="spawnKey">적 자리 키</param>
        /// <param name="pack">무리 번호</param>
        public void Init(MonsterSO monster, FieldService service, string spawnKey, int pack)
        {
            if (monster == null) throw new System.ArgumentNullException(nameof(monster));
            if (service == null) throw new System.ArgumentNullException(nameof(service));
            Setup(monster, spawnKey, pack);
            _service = service;
            BindGimmicks();
            _senseLeft = Random.Range(0f, SenseSeconds);
            _home = transform.position;
            _unit.Init(monster.MaxHp);
            _focusMage = Random.value < monster.MageFocusChance;
            _wanderWait = Random.Range(0f, WanderWaitMax);
            _state = EnemyState.Idle;
            _unit.Damaged += OnDamaged;
            _unit.Died += OnUnitDied;
            _unit.StatusChanged += OnStatusChanged;
            _unit.Pushed += Push;
            service.RegisterEnemy(this);
        }
        #endregion

        #region InitCorpse - 이미 쓰러진 적으로 시작 (다시 들어갈 때 시체): 움직임·콜라이더를 끄고 눕힘. 현장 규칙에 등록 안 함
        /// <param name="monster">몬스터 데이터</param>
        /// <param name="spawnKey">적 자리 키</param>
        /// <param name="pack">무리 번호</param>
        public void InitCorpse(MonsterSO monster, string spawnKey, int pack)
        {
            if (monster == null) throw new System.ArgumentNullException(nameof(monster));
            Setup(monster, spawnKey, pack);
            _unit.InitDead(monster.MaxHp);
            _state = EnemyState.Dead;
            _agent.enabled = false;
            _collider.enabled = false;
            LieDown();
        }
        #endregion

        #region Setup - 데이터·키·무리를 받고 붙은 기믹을 모은 뒤, 크기(도형·반지름·높이·콜라이더)와 색, 무기를 들었는지를 맞춤
        /// <param name="monster">몬스터 데이터</param>
        /// <param name="spawnKey">적 자리 키</param>
        /// <param name="pack">무리 번호</param>
        void Setup(MonsterSO monster, string spawnKey, int pack)
        {
            Monster = monster;
            SpawnKey = spawnKey ?? string.Empty;
            Pack = pack;
            _gimmicks = GetComponents<EnemyGimmick>();
            _limbs = GetComponentsInChildren<LimbSequence>(true);
            // 이 적의 몸 반지름·높이 (m)
            float radius = BaseRadius * monster.Size;
            float height = BaseHeight * monster.Size;
            _unit.SetRadius(radius);
            _agent.radius = radius;
            _agent.height = height;
            _moveSpeed = monster.Speed * WanderSpeedScale;
            _agent.speed = _moveSpeed;
            _collider.radius = BaseColliderRadius * monster.Size;
            _collider.height = height;
            _collider.center = Vector3.up * (height * 0.5f);
            _visual.localScale = Vector3.one * monster.Size;
            _unit.SetArmed(monster.Armed);
            Paint();
        }
        #endregion

        #region Paint - 도형에 몬스터 색을 칠함 (상태 이상이면 그 색을 섞음: 빙결 > 구속 > 진흙 > 감전 > 화상 > 식음 중 하나). 제 재질 색을 쓰는 프리팹은 섞을 색이 없으면 안 칠함 (칠하면 URP가 묶어서 못 그림)
        void Paint()
        {
            if (Monster == null) return;
            // 칠할 색
            Color color = Monster.Color;
            // 상태 이상 색을 섞었는지
            bool tinted = false;
            foreach (var (status, tint) in StatusTints)
            {
                if (!_unit.HasStatus(status)) continue;
                color = Color.Lerp(color, tint, StatusTintAmount);
                tinted = true;
                break;
            }
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColorId, color);
            foreach (Renderer shape in _renderers)
                if (shape != null) shape.SetPropertyBlock(_ownMaterial && !tinted ? null : _block);
        }
        #endregion

        #region OnStatusChanged - 상태 이상이나 북의 효과가 걸리거나 풀림 (몸 알림): 색을 다시 칠하고 북의 효과 표시를 맞춘 뒤, 못 움직이면 멈추고 아니면 걷는 속도를 맞추고 길을 다시 구함
        /// <param name="unit">이 적의 몸</param>
        void OnStatusChanged(FieldUnitController unit)
        {
            Paint();
            ShowDrum();
            if (_state == EnemyState.Dead || !_agent.isOnNavMesh) return;
            if (_unit.MoveScale <= 0f)
            {
                Halt();
                return;
            }
            _agent.speed = _moveSpeed * _unit.MoveScale;
            _repath = 0f;
        }
        #endregion

        #region Update - 매 프레임 게임 시간으로 돌림
        void Update() => Tick(Time.deltaTime);
        #endregion

        #region Tick - 멈췄거나(로딩창·메뉴) 죽었으면 안 함. 공격 간격은 상태 이상 공격 빠르기로 흐름. 할 기믹이 있으면 그것만 하고, 없으면 기본 행동을 상태마다: 쉼(알아채기·줍기·돌아다니기), 줍기, 가져가기, 쫓기·때리기
        /// <param name="dt">프레임 시간 (초)</param>
        void Tick(float dt)
        {
            if (_service == null || dt <= 0f) return;
            if (_state == EnemyState.Dead)
            {
                if (IsAloft) Drop(dt);
                return;
            }
            if (!IsAloft) GroundedSeconds += dt;
            _cooldown -= dt * _unit.AttackRate;
            _repath -= dt;
            _senseLeft -= dt;
            Sensing = _senseLeft <= 0f;
            if (Sensing)
            {
                _senseLeft = SenseSeconds;
                FeelSpread();
            }
            if (_gimmicks.Length > 0)
            {
                UpdatePose(dt);
                if (UpdateGimmick(dt)) return;
            }
            switch (_state)
            {
                case EnemyState.Idle: UpdateIdle(dt); break;
                case EnemyState.Fetch: UpdateFetch(); break;
                case EnemyState.Carry: UpdateCarry(); break;
                default: UpdateChase(dt); break;
            }
        }
        #endregion

        #region FlatDistance - 그 곳까지 평면 거리
        /// <param name="point">곳</param>
        public float FlatDistance(Vector3 point) => Vector3.ProjectOnPlane(point - transform.position, Vector3.up).magnitude;
        #endregion

        #region DistanceTo - 그 곳까지 거리 (사람 키를 넘는 높이 차이도 넣음). 때리고 알아채고 쫓고 줍는 거리는 이것으로 잼
        /// <param name="point">곳</param>
        public float DistanceTo(Vector3 point) => FieldService.Distance(transform.position, point);
        #endregion

        #region MoveTo - NavMesh 위면 그 속도(상태 이상 이동 빠르기를 곱함)로 그 곳까지 길을 구함. 상태 이상으로 못 움직이면 멈춤
        /// <param name="point">갈 곳</param>
        /// <param name="speed">속도 (m/s, 상태 이상 배율 전)</param>
        void MoveTo(Vector3 point, float speed)
        {
            if (!_agent.isOnNavMesh) return;
            _moveSpeed = speed;
            if (_unit.MoveScale <= 0f)
            {
                Halt();
                return;
            }
            _agent.speed = speed * _unit.MoveScale;
            _agent.isStopped = false;
            FieldService.SetGoal(_agent, point);
        }
        #endregion

        #region Halt - NavMesh 위면 멈춤
        public void Halt()
        {
            if (_agent.isOnNavMesh) _agent.isStopped = true;
        }
        #endregion

        #region OnDestroy - 잡고 있던 사람을 놓고 몸 알림 구독 해제
        void OnDestroy()
        {
            if (_unit == null) return;
            LetGo();
            _unit.Damaged -= OnDamaged;
            _unit.Died -= OnUnitDied;
            _unit.StatusChanged -= OnStatusChanged;
            _unit.Pushed -= Push;
        }
        #endregion
    }
}
