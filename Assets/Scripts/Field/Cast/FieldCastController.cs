using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;
using UnityEngine.Serialization;

namespace Mage
{
    /// <summary>현장 시전 (전초기지 밖): 메모라이즈한 주문의 단축키와 펼친 코덱스에서 누른 주문(상태가 둘 다 Begin으로 넘김)을 HUD 양피지에 띄워 바로 그림. 두루마리·효과 없는 주문·혼자 효과 없는 룬·마나 모자람은 알림만 (양피지가 안 뜸). 완성하면 성공 사운드 → 대상 룬대로 조준 (시간 제한 없음, 방향·목표·땅 자리·범위 자리 차례, 좌클릭으로 고르고 마지막에 발사, 목표 없이 좌클릭하면 안 나감) → 효과 (룬 조합이 정함: 탄·바로·필드·입히기는 SpellEffectService, 방호막·지속 마나 회복은 여기서, 순간이동은 알림만. 효과 프리팹이 있으면 입힘). 대상 룬이 자신뿐이면 조준 없이 바로 (마나 회복은 붙잡는 동안 마나가 차고 움직이거나 다른 입력을 하면 풀림). 끝나는 법 넷: 안 그리고 우클릭(마나·갈무리 없음), 그리다 우클릭(갈무리, 양피지가 함), 조준 중 우클릭(마나를 쓰고 룬 수 × 1초 갈무리), 발사(마나를 씀). 양피지·조준이 끝날 때까지 다른 시전을 안 받음 (상태가 CanBegin으로 물음). 그리는 중엔 이동·시점·상호작용, 조준 중엔 이동·상호작용, 갈무리 중엔 다 막고, 잠금·순간이동은 알림만 냄 (플레이어·감지기는 상태가). 마나는 마나 캡슐 (저절로 안 참). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함. 코덱스를 펼친 동안엔 조준점을 숨김</summary>
    public sealed partial class FieldCastController : MonoBehaviour
    {
        /// <summary>발사 입력 액션 경로 (전역 액션, 왼쪽 버튼. 조준 중에만)</summary>
        const string FireActionPath = "Player/Attack";

        /// <summary>조준 취소 입력 액션 경로 (전역 액션, 오른쪽 버튼. 조준 중에만. 그리는 중 우클릭은 양피지가 받음)</summary>
        const string CancelActionPath = "Player/CancelCast";

        /// <summary>이동 입력 액션 경로 (마나 회복이 풀림)</summary>
        const string MoveActionPath = "Player/Move";

        /// <summary>알림 글이 남는 시간 (초)</summary>
        const float NoteSeconds = 1.6f;

        /// <summary>마나 회복을 푸는 입력 경로 (누르는 순간): 점프·앉기·달리기·상호작용·코덱스·좌클릭·우클릭</summary>
        static readonly string[] BreakActionPaths = { "Player/Jump", "Player/Crouch", "Player/Sprint", "Player/Interact", "Player/Codex", FireActionPath, CancelActionPath };

        /// <summary>숲 문구 테이블</summary>
        static readonly TableReference Table = "Field";

        /// <summary>시전 상태</summary>
        enum CastState
        {
            /// <summary>Init 전</summary>
            Off,

            /// <summary>시전 안 함 (갈무리 중일 수 있음)</summary>
            Idle,

            /// <summary>HUD 양피지에 그리는 중</summary>
            Drawing,

            /// <summary>완성 뒤 조준 (시간 제한 없음)</summary>
            Aiming,

            /// <summary>마나 회복을 붙잡는 중</summary>
            Channeling,
        }

        /// <summary>HUD 양피지 (시전 그리기·갈무리 시간·글. 손에 든 코덱스 연구 따라 그리기도 씀. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellDrawController _draw;

        /// <summary>숲 HUD (조준점·조준 원·조준 글·알림 글·방호막 화면. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldHudView _hud;

        /// <summary>겨누는 눈 (플레이어 Head, 카메라가 붙음. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _eye;

        /// <summary>주문 탄 프리팹 (SpellProjectile.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellProjectileController _projectilePrefab;

        /// <summary>주문 필드 프리팹 (SpellField.prefab. 인스펙터에서만 연결)</summary>
        [FormerlySerializedAs("_wallPrefab")]
        [SerializeField] SpellFieldController _fieldPrefab;

        /// <summary>땅 조준 표시 프리팹 (AimMarker.prefab, 지름 1. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _aimMarkerPrefab;

        /// <summary>마나 회복을 푸는 입력 (찾은 것만)</summary>
        readonly List<InputAction> _breakActions = new();

        /// <summary>조준 단계 차례 (지금 단계 = _steps[_step])</summary>
        readonly List<SpellAimStep> _steps = new();

        /// <summary>탄·필드 효과</summary>
        SpellEffectService _effects;

        /// <summary>마나 캡슐</summary>
        ManaService _mana;

        /// <summary>발사 입력</summary>
        InputAction _fireAction;

        /// <summary>조준 취소 입력</summary>
        InputAction _cancelAction;

        /// <summary>이동 입력 (마나 회복이 풀림)</summary>
        InputAction _moveAction;

        /// <summary>눈의 카메라 (목표 조준 원을 화면에 옮김. 없으면 원은 가운데)</summary>
        Camera _camera;

        /// <summary>지금 시전 상태</summary>
        CastState _state;

        /// <summary>그리는·조준하는·붙잡는 주문</summary>
        FieldCastSpec _cast;

        /// <summary>조준 글에 마지막으로 넣은 키 (바뀔 때만 다시 씀. 숨겼으면 null)</summary>
        string _aimShownKey;

        /// <summary>조준 글에 마지막으로 넣은 목표</summary>
        FieldUnitController _aimShownTarget;

        /// <summary>알림 글을 숨길 때까지 (초)</summary>
        float _noteLeft;

        /// <summary>손에 든 코덱스를 펼친 중인지 (조준점을 숨김)</summary>
        bool _reading;

        /// <summary>지금 마나 (HUD)</summary>
        public float Mana => _mana != null ? _mana.Value : 0f;

        /// <summary>최대 마나 (HUD)</summary>
        public float ManaMax => ManaEntry.Max;

        /// <summary>양피지에 그리거나 조준하는 중인지 (Esc가 일시정지 메뉴를 엶, 그림·조준은 남음)</summary>
        public bool IsBusy => _state == CastState.Drawing || _state == CastState.Aiming;

        /// <summary>완성한 주문을 받아들임 (조준·바로 나가기 전. 상태가 성공 사운드를 냄)</summary>
        public event Action<FieldCastSpec> CastAccepted;

        /// <summary>양피지·조준이 끝남 (발사·취소, 바로 나가는 주문은 완성 때). 상태가 메모라이즈 칸 테두리를 끔</summary>
        public event Action CastEnded;

        /// <summary>조작 잠금이 바뀜 (이동 잠금, 시점 잠금). 상태가 손에 넣음</summary>
        public event Action<bool, bool> ControlLockChanged;

        /// <summary>상호작용 잠금이 바뀜 (그리기·조준·갈무리 동안 잠금). 상태가 상호작용 감지기를 끄고 켬</summary>
        public event Action<bool> InteractLockChanged;

        /// <summary>방호막이 켜지거나 끝남 (마법사 몸이 받는 피해 배율, 끝나면 1). 상태가 몸에 넣음</summary>
        public event Action<float> ShieldChanged;

        /// <summary>순간이동 주문을 냄 (마법사가 옮겨 갈 땅 자리). 상태가 플레이어를 옮김</summary>
        public event Action<Vector3> Teleported;

        #region DebugOverrideFlight - 디버그 날아가는 법 시험 (FieldCastController.Debug.cs, 에디터 전용. 빌드에선 부르는 줄이 빠짐)
        /// <param name="cast">그릴 주문 (날아가는 법을 바꿀 수 있음)</param>
        /// <param name="steps">정한 조준 단계 (바꿀 수 있음)</param>
        partial void DebugOverrideFlight(ref FieldCastSpec cast, List<SpellAimStep> steps);
        #endregion

        #region Awake - 연결 확인, 입력 액션·눈 카메라 찾기, 처음엔 꺼 둠 (Reveal에서 상태가 켬)
        void Awake()
        {
            if (_draw == null || _hud == null || _eye == null || _projectilePrefab == null || _fieldPrefab == null || _aimMarkerPrefab == null)
                Debug.LogError("[Cast] 양피지·HUD·눈·탄·필드·땅 조준 표시 연결 안 됨", this);
            _fireAction = FindAction(FireActionPath);
            _cancelAction = FindAction(CancelActionPath);
            _moveAction = FindAction(MoveActionPath);
            foreach (string path in BreakActionPaths)
            {
                // 푸는 입력 (없으면 null)
                InputAction action = FindAction(path);
                if (action != null) _breakActions.Add(action);
            }
            _camera = _eye != null ? _eye.GetComponent<Camera>() : null;
            enabled = false;
        }
        #endregion

        #region FindAction - 전역 입력 액션 찾기. 없으면 에러 로그 후 null
        /// <param name="path">액션 경로 (묶음/이름)</param>
        static InputAction FindAction(string path)
        {
            // 찾은 액션 (없으면 null)
            var action = InputSystem.actions.FindAction(path);
            if (action == null) Debug.LogError($"[Cast] {path} 액션 없음");
            return action;
        }
        #endregion

        #region Init - 현장 규칙·마법사 몸(탄·필드의 피해 출처)·마나 캡슐을 받아 탄·필드 효과를 만들고, HUD 조준·방호막 표시를 끔
        /// <param name="service">현장 규칙 (탄·필드·조준 보정이 씀)</param>
        /// <param name="unit">마법사 몸 (탄·필드의 피해 출처·발 높이)</param>
        /// <param name="mana">마나 캡슐 (쓰고, 마나 회복으로 채움)</param>
        public void Init(FieldService service, FieldUnitController unit, ManaService mana)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            _mana = mana ?? throw new ArgumentNullException(nameof(mana));
            _effects = new SpellEffectService(_projectilePrefab, _fieldPrefab, _eye, unit, service);
            _state = CastState.Idle;
            if (_hud == null) return;
            HideAim();
            _hud.NoteText.gameObject.SetActive(false);
            if (_hud.Shield != null) _hud.Shield.SetActive(false);
            RefreshCrosshair();
        }
        #endregion

        #region OnEnable - 발사·취소 입력 구독, 양피지 갈무리·취소 알림 구독
        void OnEnable()
        {
            if (_state == CastState.Off || _draw == null) return;
            if (_fireAction != null) _fireAction.performed += OnFirePressed;
            if (_cancelAction != null) _cancelAction.performed += OnCancelPressed;
            _draw.Locked += OnLocked;
            _draw.Unlocked += OnUnlocked;
            _draw.Canceled += OnDrawCanceled;
        }
        #endregion

        #region OnDisable - 구독 해제, 양피지를 끝내고 (그리던 것·갈무리도 그만둠) 조준·마나 회복을 끝내고 이동·시점 잠금을 풂 (상태가 끄거나 마법사가 죽을 때. 상호작용 감지기는 상태가 같이 끄고 켬)
        void OnDisable()
        {
            if (_fireAction != null) _fireAction.performed -= OnFirePressed;
            if (_cancelAction != null) _cancelAction.performed -= OnCancelPressed;
            if (_draw != null)
            {
                _draw.Locked -= OnLocked;
                _draw.Unlocked -= OnUnlocked;
                _draw.Canceled -= OnDrawCanceled;
                _draw.End();
            }
            if (_state == CastState.Off) return;
            // 양피지·조준 중이었는지 (메모라이즈 칸 테두리를 끔)
            bool busy = IsBusy;
            StopChannel();
            HideAim();
            _state = CastState.Idle;
            RefreshCrosshair();
            UnlockAll();
            HideShield();
            if (busy) CastEnded?.Invoke();
        }
        #endregion

        #region Update - 멈췄으면 안 함. 방호막, 지속 마나 회복, 알림 글 지우기, 조준 중엔 조준 표시, 마나 회복 중엔 풀리는지 보고 마나를 채움
        void Update()
        {
            if (_state == CastState.Off) return;
            // 이번 프레임 시간 (초). 일시정지 중엔 0
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            UpdateShield(dt);
            UpdateRegen(dt);
            if (_noteLeft > 0f)
            {
                _noteLeft -= dt;
                if (_noteLeft <= 0f) _hud.NoteText.gameObject.SetActive(false);
            }
            if (_state == CastState.Aiming) UpdateAim();
            else if (_state == CastState.Channeling) UpdateChannel(dt);
        }
        #endregion

        #region Cancel - 하던 시전을 그만둠 (몬스터에게 잡힘). 마나와 갈무리는 우클릭으로 취소한 것과 같고, 붙잡던 마나 회복은 풀림
        public void Cancel()
        {
            if (_state == CastState.Drawing) _draw.CancelRecover();
            else if (_state == CastState.Aiming) CancelAim();
            else if (_state == CastState.Channeling) BreakChannel();
        }
        #endregion

        #region SetReading - 손에 든 코덱스를 펼쳤는지 (펼친 동안 조준점을 숨김. 조준 원은 그대로)
        /// <param name="reading">펼쳤는지</param>
        public void SetReading(bool reading)
        {
            _reading = reading;
            RefreshCrosshair();
        }
        #endregion

        #region RefreshCrosshair - 조준점은 코덱스를 안 펼쳤고 그리거나 조준하지 않을 때만
        void RefreshCrosshair()
        {
            if (_hud == null) return;
            _hud.Crosshair.SetActive(!_reading && !IsBusy);
        }
        #endregion

        #region Note - 조준점 아래 알림 글을 잠깐 띄움 (숲 테이블)
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값</param>
        void Note(string key, params object[] args)
        {
            // 알림 글의 String Reference (자리 값 먼저: 키를 바꾸는 순간 바로 다시 쓰므로, 앞 글의 자리 값이 모자라면 에러)
            var text = _hud.NoteText.StringReference;
            text.Arguments = args;
            text.SetReference(Table, key);
            _hud.NoteText.gameObject.SetActive(true);
            _hud.NoteText.RefreshString();
            _noteLeft = NoteSeconds;
        }
        #endregion
    }
}
