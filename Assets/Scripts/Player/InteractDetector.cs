using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    /// <summary>눈 앞 일정 거리 안에서 바라보는 상호작용 지점을 찾고, 상호작용 키(Player/Interact, 기본 F)를 누르는 순간 알림 (F는 상호작용만). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함. 켜고 끄는 것과 따로 막을 수도 있음 (몬스터에게 잡힌 동안)</summary>
    public sealed class InteractDetector : MonoBehaviour
    {
        /// <summary>상호작용 입력 액션 경로 (전역 액션, 기본 F)</summary>
        const string InteractActionPath = "Player/Interact";

        /// <summary>키 이름을 읽을 바인딩 그룹 (키보드·마우스)</summary>
        const string KeyboardMouseGroup = "Keyboard&Mouse";

        /// <summary>레이를 쏠 눈 (플레이어 머리. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _eye;

        /// <summary>닿는 거리 (m)</summary>
        [SerializeField, Min(0.1f)] float _range = 2.5f;

        /// <summary>레이가 맞을 레이어</summary>
        [SerializeField] LayerMask _mask = ~0;

        /// <summary>상호작용 입력. 없으면 null (Awake에서 에러 로그)</summary>
        InputAction _interact;

        /// <summary>레이에 맞은 것 (순서 없음. 매 프레임 다시 씀)</summary>
        readonly RaycastHit[] _hits = new RaycastHit[8];

        /// <summary>막혔는지</summary>
        bool _blocked;

        /// <summary>어디를 보든 바라보는 것으로 칠 지점 (없으면 null)</summary>
        InteractPointView _forced;

        /// <summary>막혔는지 (몬스터에게 잡힌 동안). 막히면 바라보던 지점을 비우고, 풀릴 때까지 아무 지점도 안 찾음</summary>
        public bool Blocked
        {
            get => _blocked;
            set
            {
                _blocked = value;
                if (value) SetTarget(_forced);
            }
        }

        /// <summary>정해 두면 어디를 보든, 막혀 있어도 이 지점을 바라보는 것으로 침 (내 몸에 감긴 거미줄. 없으면 null)</summary>
        public InteractPointView Forced
        {
            get => _forced;
            set
            {
                _forced = value;
                if (enabled) SetTarget(value);
            }
        }

        /// <summary>지금 바라보는 지점. 없으면 null</summary>
        public InteractPointView Target { get; private set; }

        /// <summary>바라보는 지점이나 그 이름이 바뀜 (없어지면 null)</summary>
        public event Action<InteractPointView> TargetChanged;

        /// <summary>지점을 바라보며 상호작용 키를 누름</summary>
        public event Action<InteractPointView> Interacted;

        /// <summary>상호작용 키 이름 (안내 글용, 키보드 기준. 액션이 없으면 빈 문자열)</summary>
        public string KeyName => _interact != null
            ? _interact.GetBindingDisplayString(InputBinding.MaskByGroup(KeyboardMouseGroup))
            : string.Empty;

        #region Awake - 연결 확인, 상호작용 액션 찾기, 처음엔 꺼 둠 (Reveal에서 상태가 켬)
        void Awake()
        {
            if (_eye == null) Debug.LogError("[Interact] 눈 연결 안 됨");
            _interact = InputSystem.actions.FindAction(InteractActionPath);
            if (_interact == null) Debug.LogError($"[Interact] {InteractActionPath} 액션 없음");
            enabled = false;
        }
        #endregion

        #region OnEnable - 상호작용 키 누름 구독
        void OnEnable()
        {
            if (_interact != null) _interact.performed += OnInteract;
        }
        #endregion

        #region OnDisable - 구독 해제, 바라보던 지점 비움 (알림)
        void OnDisable()
        {
            if (_interact != null) _interact.performed -= OnInteract;
            SetTarget(null);
        }
        #endregion

        #region Update - 눈 앞으로 레이를 쏴서 맞은 것 중 자기 몸(플레이어 아래 콜라이더)을 뺀 가장 가까운 콜라이더(트리거 포함)의 지점 표지를 대상으로. 아래를 볼 때 자기 CharacterController에 먼저 맞아서
        void Update()
        {
            if (_forced != null) SetTarget(_forced);
            if (_eye == null || _blocked || _forced != null) return;
            // 레이에 맞은 수
            int count = Physics.RaycastNonAlloc(_eye.position, _eye.forward, _hits, _range, _mask, QueryTriggerInteraction.Collide);
            // 자기 몸을 뺀 가장 가까운 콜라이더와 거리
            Collider nearest = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                // 이번에 맞은 콜라이더
                Collider hit = _hits[i].collider;
                if (hit == null || hit.transform.IsChildOf(transform) || _hits[i].distance >= best) continue;
                best = _hits[i].distance;
                nearest = hit;
            }
            SetTarget(nearest != null ? nearest.GetComponentInParent<InteractPointView>() : null);
        }
        #endregion

        #region Refresh - 바라보는 지점의 이름이 바뀌었을 때 다시 알림 (바라보는 곳이 없으면 무시)
        public void Refresh()
        {
            if (Target != null) TargetChanged?.Invoke(Target);
        }
        #endregion

        #region SetTarget - 대상이 바뀌었을 때만 바꾸고 알림 (주워서 지워진 지점도 '없음'으로 바뀐 것으로 침. Unity의 ==로 보면 지워진 것과 null이 같아 안내 글이 남음)
        /// <param name="target">새 대상 (없으면 null)</param>
        void SetTarget(InteractPointView target)
        {
            if (ReferenceEquals(target, Target)) return;
            Target = target;
            TargetChanged?.Invoke(target);
        }
        #endregion

        #region OnInteract - 상호작용 키를 누름: 바라보는 지점에 바로 알림
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnInteract(InputAction.CallbackContext context)
        {
            if (Target != null) Interacted?.Invoke(Target);
        }
        #endregion
    }
}
