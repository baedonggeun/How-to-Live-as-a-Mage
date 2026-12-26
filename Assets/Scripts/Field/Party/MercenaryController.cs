using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>숲 용병 하나: 명령 없이 마법사 뒤 대형을 따라오다가(마법사가 뛰어내린 5m 안쪽 턱은 따라 뛰어내림), 자기 13m 안·마법사 22m 안의 적과 싸움 (v1 따라와 규칙). 마법사가 서면 등 뒤에 자리를 잡고 서서, 마법사가 멀어지거나 부딪칠 만큼 걸어올 때까지 안 움직임 (돌아보면 마주 봄). 레인저는 13m에서 활(횃불을 들면 붙어서), 나머지는 붙어서. 체력 0이면 죽은 시체. 마법사가 죽으면 Flee로 숲 입구까지 도망 (닿으면 무사)</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed partial class MercenaryController : MonoBehaviour
    {
        /// <summary>자기에게서 이 안의 적과 싸움 (m, v1)</summary>
        const float FoeRange = 13f;

        /// <summary>마법사에게서 이 안의 적만 상대 (m, v1)</summary>
        const float LeaderGuardRange = 22f;

        /// <summary>활 사거리 (m, v1 사냥꾼)</summary>
        const float RangedReach = 13f;

        /// <summary>붙어 싸울 때 닿는 거리 (m, 두 몸 반지름 밖)</summary>
        const float MeleeReach = 1.3f;

        /// <summary>공격 간격 (초, v1)</summary>
        const float AttackSeconds = 1f;

        /// <summary>체력 기본 (v1: 50 + 전투 × 15)</summary>
        const float HpBase = 50f;

        /// <summary>전투 수치 1당 체력 (v1)</summary>
        const float HpPerCombat = 15f;

        /// <summary>공격 기본 피해 (v1: 3 + 전투 × 1.5)</summary>
        const float DamageBase = 3f;

        /// <summary>전투 수치 1당 피해 (v1)</summary>
        const float DamagePerCombat = 1.5f;

        /// <summary>대형 자리에서 이만큼 멀면 빨리 따라옴 (m, v1)</summary>
        const float CatchUpDistance = 10f;

        /// <summary>빨리 따라올 때 속도 배율 (v1)</summary>
        const float CatchUpScale = 1.45f;

        /// <summary>대형 자리에서 이 안이면 멈춤 (m, v1)</summary>
        const float FollowSlack = 1f;

        /// <summary>자리를 잡고 선 뒤 마법사가 이보다 멀어지면 다시 따라감 (m)</summary>
        const float LeashDistance = 5f;

        /// <summary>자리를 잡고 선 뒤 마법사가 걸어서 이 안으로 다가오면 비키며 다시 따라감 (m)</summary>
        const float GiveWayDistance = 1f;

        /// <summary>마법사와 높이가 이보다 다르면 벼랑 위아래로 떨어진 것 (m). 대형 자리 말고 마법사에게로 감</summary>
        const float ApartHeight = 5f;

        /// <summary>마법사가 이보다 빨리 움직이면 걷는 것으로 침 (m/s)</summary>
        const float LeaderWalkSpeed = 0.5f;

        /// <summary>도망칠 때 속도 배율 (v1 겁쟁이 도망)</summary>
        const float FleeSpeedScale = 1.15f;

        /// <summary>도망칠 곳에 닿았다고 칠 거리 (m)</summary>
        const float ArriveDistance = 4f;

        /// <summary>싸울 적을 다시 고르는 간격 (초)</summary>
        const float RetargetSeconds = 0.5f;

        /// <summary>길을 다시 구하는 간격 (초)</summary>
        const float RepathSeconds = 0.25f;

        /// <summary>화살 속도 (m/s)</summary>
        const float ArrowSpeed = 30f;

        /// <summary>화살이 날아가는 최대 시간 (초)</summary>
        const float ArrowLifeSeconds = 1.5f;

        /// <summary>시체가 누운 높이 (m)</summary>
        const float CorpseLift = 0.3f;

        /// <summary>대형 자리 (마법사 기준 오른쪽 x·앞 z, v1)</summary>
        static readonly Vector3[] FormationOffsets = { new(-2.3f, 0f, -2.4f), new(2.3f, 0f, -2.4f), new(0f, 0f, -3.8f) };

        /// <summary>화살 색</summary>
        static readonly Color ArrowColor = new(0.55f, 0.4f, 0.25f);

        /// <summary>움직임 (같은 오브젝트. 인스펙터에서만 연결)</summary>
        [SerializeField] NavMeshAgent _agent;

        /// <summary>체력·편 (같은 오브젝트. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldUnitController _unit;

        /// <summary>회색 도형 묶음 (죽으면 눕힘. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _visual;

        /// <summary>몸 콜라이더 (죽으면 끔. 인스펙터에서만 연결)</summary>
        [SerializeField] Collider _collider;

        /// <summary>화살이 나가는 곳 (인스펙터에서만 연결)</summary>
        [SerializeField] Transform _muzzle;

        /// <summary>화살 프리팹 (Arrow.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellProjectileController _arrowPrefab;

        /// <summary>현장 규칙 (Init에서 받음)</summary>
        FieldService _service;

        /// <summary>따라갈 마법사</summary>
        Transform _leader;

        /// <summary>이 용병의 대형 자리</summary>
        Vector3 _offset;

        /// <summary>지난 프레임 마법사 자리 (걷는지 볼 때 씀)</summary>
        Vector3 _leaderLast;

        /// <summary>자리를 잡고 서 있는지</summary>
        bool _settled;

        /// <summary>프리팹 걷기 속도 (m/s)</summary>
        float _walkSpeed;

        /// <summary>다음 공격까지 (초)</summary>
        float _cooldown;

        /// <summary>다음 적 고르기까지 (초)</summary>
        float _retarget;

        /// <summary>다음 길 구하기까지 (초)</summary>
        float _repath;

        /// <summary>싸우는 적 (없으면 null)</summary>
        FieldUnitController _foe;

        /// <summary>화살이 닿는 적인지 묻기 (적을 고를 때마다 새로 안 만들게 담아 둠)</summary>
        System.Predicate<FieldUnitController> _canHit;

        /// <summary>도망칠 곳 (도망 중이 아니면 null)</summary>
        Transform _fleeTarget;

        /// <summary>죽었는지</summary>
        bool _dead;

        /// <summary>판 데이터의 용병</summary>
        public MercenaryEntry Entry { get; private set; }

        /// <summary>체력·편</summary>
        public FieldUnitController Unit => _unit;

        /// <summary>도망쳐 입구에 닿았거나 쫓는 적이 없어 무사한지</summary>
        public bool IsSafe { get; private set; }

        /// <summary>죽음 (이 용병)</summary>
        public event System.Action<MercenaryController> Died;

        #region Init - 판 데이터 용병·현장 규칙·마법사를 받고 체력(50 + 전투 × 15)·대형 자리를 정해 등록 (용병은 다 무기를 듦: 무기 강화를 받을 수 있음)
        /// <param name="entry">판 데이터 용병</param>
        /// <param name="service">현장 규칙</param>
        /// <param name="leader">따라갈 마법사</param>
        /// <param name="index">파티 안 순서 (대형 자리)</param>
        public void Init(MercenaryEntry entry, FieldService service, Transform leader, int index)
        {
            Entry = entry ?? throw new System.ArgumentNullException(nameof(entry));
            _service = service ?? throw new System.ArgumentNullException(nameof(service));
            if (leader == null) throw new System.ArgumentNullException(nameof(leader));
            _leader = leader;
            _leaderLast = leader.position;
            _offset = FormationOffsets[Mathf.Abs(index) % FormationOffsets.Length];
            _walkSpeed = _agent.speed;
            _canHit = CanHit;
            _unit.Init(HpBase + entry.Combat * HpPerCombat);
            _unit.SetArmed(true);
            _unit.Died += OnUnitDied;
            _unit.Pushed += OnPushed;
            _unit.HeldChanged += OnHeldChanged;
            service.Register(_unit);
        }
        #endregion

        #region Update - 멈췄거나 죽었거나 무사하거나 몬스터에게 잡혔으면 안 함 (거미줄에 감긴 채 남았으면 스스로 풀지만 정함). 도망 중이면 입구로, 아니면 싸울 적이 있으면 싸우고(뚫으라고 시킨 덤불이 있으면 그것부터) 없으면 따라감
        void Update()
        {
            if (_service == null || _dead || IsSafe) return;
            // 이번 프레임 시간 (초)
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (_unit.IsHeld)
            {
                UpdateWebbed();
                return;
            }
            if (_falling)
            {
                UpdateFall(dt);
                return;
            }
            if (_leapSeconds > 0f)
            {
                UpdateLeap(dt);
                return;
            }
            _cooldown -= dt * _unit.AttackRate;
            _repath -= dt;
            Slide(dt);
            UpdateTorch(dt);
            if (_unit.IsCharmed)
            {
                WalkCharmed(dt);
                return;
            }
            if (!_agent.enabled && (_foe != null || _ledgeOut == Vector3.zero)) StandUp();
            // 마법사가 걷는 중인지
            bool leaderWalks = LeaderWalks(dt);
            if (_fleeTarget != null)
            {
                UpdateFlee();
                return;
            }
            _retarget -= dt;
            if (_retarget <= 0f || _foe == null || !_foe.IsAlive)
            {
                _retarget = RetargetSeconds;
                _foe = PickFoe();
            }
            if (_foe != null && _bramble == null) Fight();
            else if (!JumpDown(dt) && !BurnWebs(dt) && !CutBrambles(dt) && !FreeWebbed() && !JumpAfter(_leader.position)) Follow(leaderWalks);
        }
        #endregion

        #region PickFoe - 자기 13m 안 가장 가까운 적이 마법사 22m 안이면 그 적 (v1). 활을 쏘면 화살이 닿는 적만 침 (다 가려졌으면 싸울 적이 없는 것이라 마법사를 따라감). 없으면 null
        FieldUnitController PickFoe()
        {
            // 가장 가까운 적
            FieldUnitController foe = _service.Nearest(FieldTeam.Enemy, transform.position, FoeRange, only: Shoots ? _canHit : null);
            if (foe == null) return null;
            return (foe.transform.position - _leader.position).sqrMagnitude <= LeaderGuardRange * LeaderGuardRange ? foe : null;
        }
        #endregion

        #region Fight - 닿으면 멈춰서 1초마다 공격 (활을 쏘면 화살. 상태 이상이면 공격도 느려지고 빙결이면 못 때림), 아니면 다가감. 벼랑 위아래로는 안 닿음
        void Fight()
        {
            _settled = false;
            // 이 용병이 닿는 거리
            float reach = Shoots ? RangedReach : MeleeReach + _unit.Radius + _foe.Radius;
            if (FieldService.Distance(transform.position, _foe.transform.position) > reach)
            {
                if (!JumpAfter(_foe.transform.position)) MoveTo(_foe.transform.position, _walkSpeed);
                return;
            }
            Halt();
            if (_unit.AttackRate <= 0f) return;
            // 적까지 평면 벡터
            Vector3 to = Vector3.ProjectOnPlane(_foe.transform.position - transform.position, Vector3.up);
            if (to.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(to);
            if (_cooldown > 0f) return;
            _cooldown = AttackSeconds;
            // 한 번 공격 피해 (v1)
            float damage = DamageBase + Entry.Combat * DamagePerCombat;
            if (Shoots) Shoot(damage);
            else _foe.TakeCut(damage, _unit);
        }
        #endregion

        #region CanHit - 이 자리에서 그 적을 보고 쏘면 화살이 땅·바위·나무에 안 막히고 적 몸에 닿는지
        /// <param name="foe">쏠 적</param>
        bool CanHit(FieldUnitController foe)
        {
            // 적까지 평면 벡터, 적을 보고 섰을 때 화살이 나가는 곳
            Vector3 to = Vector3.ProjectOnPlane(foe.transform.position - transform.position, Vector3.up);
            Vector3 from = _unit.AimPoint;
            if (_muzzle != null) from = transform.position + (to.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(to) : transform.rotation) * transform.InverseTransformPoint(_muzzle.position);
            return !_service.IsBlocked(from, Vector3.MoveTowards(foe.AimPoint, from, foe.Radius), _arrowPrefab != null ? _arrowPrefab.Radius : 0f);
        }
        #endregion

        #region Shoot - 화살을 적 겨눌 점으로 쏨 (화살 프리팹이 없으면 바로 피해)
        /// <param name="damage">피해</param>
        void Shoot(float damage)
        {
            if (_arrowPrefab == null)
            {
                _foe.TakeDamage(damage, _unit);
                return;
            }
            // 화살이 나가는 곳
            Vector3 from = _muzzle != null ? _muzzle.position : _unit.AimPoint;
            // 화살 방향
            Vector3 direction = (_foe.AimPoint - from).normalized;
            // 쏜 화살
            SpellProjectileController arrow = Instantiate(_arrowPrefab, from, Quaternion.LookRotation(direction));
            arrow.Launch(direction, ArrowSpeed, ArrowLifeSeconds, damage, 0f, 0f, FieldTeam.Enemy, _unit, _service, ArrowColor);
        }
        #endregion

        #region Follow - 마법사 기준 대형 자리로 감 (10m 넘게 멀면 빨리). 가까우면 멈춤. 마법사가 서 있고 그 등 뒤 5m 안이면 자리를 잡고 서서, 5m 넘게 멀어지거나 걸어서 1m 안으로 다가올 때까지 그대로 있음 (돌아보기만 해도 등 뒤로 돌아가면 마주 보고 횃불을 주고받을 수 없음). 마법사와 벼랑 위아래로 떨어졌으면 마법사에게로 빨리 감
        /// <param name="leaderWalks">마법사가 걷는 중인지</param>
        void Follow(bool leaderWalks)
        {
            // 마법사에서 이 용병까지 평면 벡터와 거리
            Vector3 fromLeader = Vector3.ProjectOnPlane(transform.position - _leader.position, Vector3.up);
            float leaderDistance = fromLeader.magnitude;
            // 마법사와 벼랑 위아래로 떨어졌는지
            bool apart = Mathf.Abs(transform.position.y - _leader.position.y) > ApartHeight;
            if (apart || leaderDistance > LeashDistance || (leaderWalks && leaderDistance < GiveWayDistance)) _settled = false;
            else if (!leaderWalks && Vector3.Dot(_leader.forward, fromLeader) < 0f) _settled = true;
            if (_settled)
            {
                Halt();
                return;
            }
            if (apart)
            {
                MoveTo(_leader.position, _walkSpeed * CatchUpScale);
                return;
            }
            // 대형 자리 (월드)
            Vector3 slot = Slot();
            // 대형 자리까지 평면 거리
            float distance = Vector3.ProjectOnPlane(slot - transform.position, Vector3.up).magnitude;
            if (distance <= FollowSlack)
            {
                Halt();
                return;
            }
            MoveTo(slot, distance > CatchUpDistance ? _walkSpeed * CatchUpScale : _walkSpeed);
        }
        #endregion

        #region LeaderWalks - 지난 프레임보다 마법사가 걸을 만큼 움직였는지 (매 프레임 부름)
        /// <param name="dt">이번 프레임 시간 (초)</param>
        bool LeaderWalks(float dt)
        {
            // 마법사가 움직인 평면 거리 (m)
            float moved = Vector3.ProjectOnPlane(_leader.position - _leaderLast, Vector3.up).magnitude;
            _leaderLast = _leader.position;
            return moved > LeaderWalkSpeed * dt;
        }
        #endregion

        #region Flee - 싸움을 그만두고 그 곳으로 도망 (마법사가 죽었을 때)
        /// <param name="target">도망칠 곳 (숲 입구)</param>
        public void Flee(Transform target)
        {
            if (_dead || target == null) return;
            _fleeTarget = target;
            _foe = null;
            _repath = 0f;
        }
        #endregion

        #region UpdateFlee - 입구에 닿으면 무사, 아니면 빨리 감
        void UpdateFlee()
        {
            if ((transform.position - _fleeTarget.position).sqrMagnitude <= ArriveDistance * ArriveDistance)
            {
                MarkSafe();
                return;
            }
            MoveTo(_fleeTarget.position, _walkSpeed * FleeSpeedScale);
        }
        #endregion

        #region MarkSafe - 무사함 (입구에 닿았거나 쫓는 적이 없음). 멈춤
        public void MarkSafe()
        {
            IsSafe = true;
            Halt();
        }
        #endregion

        #region WarpTo - 살아 있으면 그 곳으로 순간이동 (던전 드나들 때 마법사를 따라옴). 몬스터에게 잡혀 있었으면 풀려남
        /// <param name="position">갈 곳 (NavMesh 위)</param>
        public void WarpTo(Vector3 position)
        {
            if (_dead) return;
            _unit.Free(position);
            StandUp();
            _agent.Warp(position);
            _push = Vector3.zero;
            _foe = null;
            _settled = false;
            _repath = 0f;
        }
        #endregion

        #region MoveTo - 길 구하는 간격이 됐으면 그 속도(상태 이상·산 오르막 배율을 곱함)로 그 곳까지 길을 구함. 못 움직이는 상태 이상이면 멈춤
        /// <param name="point">갈 곳</param>
        /// <param name="speed">속도 (m/s, 배율 전)</param>
        void MoveTo(Vector3 point, float speed)
        {
            if (!_agent.isOnNavMesh) return;
            if (_unit.MoveScale <= 0f)
            {
                Halt();
                return;
            }
            _agent.speed = speed * _unit.MoveScale;
            _agent.isStopped = false;
            if (_repath > 0f) return;
            _repath = RepathSeconds;
            FieldService.SetGoal(_agent, point);
        }
        #endregion

        #region Halt - NavMesh 위면 멈춤
        void Halt()
        {
            if (_agent.isOnNavMesh) _agent.isStopped = true;
        }
        #endregion

        #region OnUnitDied - 죽음: 싸움·도망 그만, 움직임·콜라이더 끄고 눕힘 (떠 있었으면 바로 아래 땅에), 죽음 알림
        /// <param name="unit">죽은 몸 (이 용병)</param>
        void OnUnitDied(FieldUnitController unit)
        {
            _dead = true;
            _foe = null;
            _fleeTarget = null;
            Halt();
            _agent.enabled = false;
            if (_falling || _leapSeconds > 0f) transform.position = FieldService.Below(transform.position);
            _collider.enabled = false;
            _visual.localRotation = Quaternion.Euler(0f, 0f, 90f);
            _visual.localPosition = Vector3.up * CorpseLift;
            Died?.Invoke(this);
        }
        #endregion

        #region OnDestroy - 몸 알림 구독 해제
        void OnDestroy()
        {
            if (_unit == null) return;
            _unit.Died -= OnUnitDied;
            _unit.Pushed -= OnPushed;
            _unit.HeldChanged -= OnHeldChanged;
        }
        #endregion
    }
}
