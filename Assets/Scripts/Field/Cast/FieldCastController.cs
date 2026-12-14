using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>현장 시전 (숲): 메모라이즈한 주문은 단축키(상태가 Begin으로 넘김)로 HUD 양피지에 그 주문을 띄워 바로 그리고, 코덱스 '마법 발동'으로 완성한 주문은 Accept로 받음. 두루마리·효과 없는 주문·혼자 효과 없는 룬·마나 모자람은 알림만 (양피지가 안 뜸). 완성하면 성공 사운드 → 대상 룬대로 조준 (시간 제한 없음, 방향·목표·땅 자리·범위 자리 차례, 좌클릭으로 고르고 마지막에 발사, 목표 없이 좌클릭하면 안 나감) → 효과 (투사체·불벽은 SpellEffectService, 방호막은 여기서, 효과 프리팹이 있으면 입힘). 대상 룬이 자신뿐이면 조준 없이 바로 (마나 회복은 붙잡는 동안 마나가 차고 움직이거나 다른 입력을 하면 풀림). 끝나는 법 넷: 안 그리고 우클릭(마나·갈무리 없음), 그리다 우클릭(갈무리, 양피지가 함), 조준 중 우클릭(마나를 쓰고 룬 수 × 1초 갈무리), 발사(마나를 씀). 양피지·조준이 끝날 때까지 다른 시전을 안 받음 (상태가 CanBegin으로 물음). 그리는 중엔 이동·시점·상호작용, 조준 중엔 이동·상호작용, 갈무리 중엔 다 막고, 잠금은 알림만 냄 (플레이어·감지기는 상태가). 마나는 마나 캡슐 (저절로 안 참). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함. 코덱스를 펼친 동안엔 조준점을 숨김</summary>
    public sealed partial class FieldCastController : MonoBehaviour
    {
        /// <summary>발사 입력 액션 경로 (전역 액션, 왼쪽 버튼. 조준 중에만)</summary>
        const string FireActionPath = "Player/Attack";

        /// <summary>조준 취소 입력 액션 경로 (전역 액션, 오른쪽 버튼. 조준 중에만. 그리는 중 우클릭은 양피지가 받음)</summary>
        const string CancelActionPath = "Player/CancelCast";

        /// <summary>이동 입력 액션 경로 (마나 회복이 풀림)</summary>
        const string MoveActionPath = "Player/Move";

        /// <summary>이동 입력이 이만큼 넘으면 움직인 것 (마나 회복이 풀림)</summary>
        const float MoveDeadZone = 0.1f;

        /// <summary>알림 글이 남는 시간 (초)</summary>
        const float NoteSeconds = 1.6f;

        /// <summary>좌표 조준 표시 지름 (m, 임시)</summary>
        const float PointMarkerSize = 1f;

        /// <summary>범위 조준 표시 지름 (m, 임시. 범위 크기는 주문 기획 때)</summary>
        const float AreaMarkerSize = 3f;

        /// <summary>조준 글 키: 방향 ({0} 이름)</summary>
        const string AimDirectionKey = "field.aim.direction";

        /// <summary>조준 글 키: 목표를 겨눔, 좌클릭 발사 ({0} 이름, {1} 목표 이름)</summary>
        const string AimTargetKey = "field.aim.target";

        /// <summary>조준 글 키: 목표를 겨눔, 좌클릭으로 고르고 다음 자리 ({0} 이름, {1} 목표 이름)</summary>
        const string AimTargetPickKey = "field.aim.target_pick";

        /// <summary>조준 글 키: 겨눈 목표 없음 ({0} 이름)</summary>
        const string AimTargetNoneKey = "field.aim.target_none";

        /// <summary>조준 글 키: 땅 자리 ({0} 이름)</summary>
        const string AimPointKey = "field.aim.point";

        /// <summary>조준 글 키: 범위 자리 ({0} 이름)</summary>
        const string AimAreaKey = "field.aim.area";

        /// <summary>마나 회복 유지 글 키 ({0} 이름)</summary>
        const string ChannelKey = "field.channel";

        /// <summary>알림: 마나 모자람</summary>
        const string NoManaKey = "field.note.no_mana";

        /// <summary>알림: 두루마리는 현장에서 안 만듦</summary>
        const string ScrollKey = "field.note.scroll";

        /// <summary>알림: 혼자서는 효과 없는 룬 ({0} 룬 주문 이름)</summary>
        const string RuneAloneKey = "field.note.rune_alone";

        /// <summary>알림: 현장 효과가 아직 없는 주문 ({0} 주문 이름)</summary>
        const string NoEffectKey = "field.note.no_effect";

        /// <summary>알림: 목표 없이 좌클릭</summary>
        const string NoTargetKey = "field.note.no_target";

        /// <summary>알림: 마나 회복으로 가득 참</summary>
        const string ManaFullKey = "field.note.mana_full";

        /// <summary>알림: 마나 회복이 풀림 ({0} 주문 이름)</summary>
        const string ChannelBrokenKey = "field.note.channel_broken";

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

        /// <summary>HUD 양피지 (단축키 시전 그리기·갈무리 시간·글. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellDrawController _draw;

        /// <summary>숲 HUD (조준점·조준 원·조준 글·알림 글·방호막 화면. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldHudView _hud;

        /// <summary>겨누는 눈 (플레이어 Head, 카메라가 붙음. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _eye;

        /// <summary>주문 탄 프리팹 (SpellProjectile.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellProjectileController _projectilePrefab;

        /// <summary>화염 벽 프리팹 (FlameWall.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] FlameWallController _wallPrefab;

        /// <summary>땅 조준 표시 프리팹 (AimMarker.prefab, 지름 1. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _aimMarkerPrefab;

        /// <summary>마나 회복을 푸는 입력 (찾은 것만)</summary>
        readonly List<InputAction> _breakActions = new();

        /// <summary>조준 단계 차례 (지금 단계 = _steps[_step])</summary>
        readonly List<SpellAimStep> _steps = new();

        /// <summary>탄·벽 효과</summary>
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

        /// <summary>지금 조준 단계 번호</summary>
        int _step;

        /// <summary>고른 목표 (목표 단계를 지났을 때. 없으면 null)</summary>
        FieldUnitController _aimTarget;

        /// <summary>고른 땅 자리 (자리 단계를 지났을 때. 없으면 null)</summary>
        Vector3? _aimPoint;

        /// <summary>땅 조준 표시 (처음 쓸 때 만듦. 숲 씬과 같이 지워짐)</summary>
        GameObject _aimMarker;

        /// <summary>조준 글에 마지막으로 넣은 키 (바뀔 때만 다시 씀. 숨겼으면 null)</summary>
        string _aimShownKey;

        /// <summary>조준 글에 마지막으로 넣은 목표</summary>
        FieldUnitController _aimShownTarget;

        /// <summary>알림 글을 숨길 때까지 (초)</summary>
        float _noteLeft;

        /// <summary>방호막 남은 시간 (초)</summary>
        float _shieldLeft;

        /// <summary>방호막에 입힌 효과 프리팹 (없으면 null)</summary>
        GameObject _shieldFx;

        /// <summary>손에 든 코덱스를 펼친 중인지 (조준점을 숨김)</summary>
        bool _reading;

        /// <summary>마지막으로 알린 이동 잠금</summary>
        bool _moveLocked;

        /// <summary>마지막으로 알린 시점 잠금</summary>
        bool _lookLocked;

        /// <summary>마지막으로 알린 상호작용 잠금</summary>
        bool _interactLocked;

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

        #region DebugOverrideSteps - 디버그 조준 시험 (FieldCastController.Debug.cs, 에디터 전용. 빌드에선 부르는 줄이 빠짐)
        /// <param name="steps">정한 조준 단계 (바꿀 수 있음)</param>
        partial void DebugOverrideSteps(List<SpellAimStep> steps);
        #endregion

        #region Awake - 연결 확인, 입력 액션·눈 카메라 찾기, 처음엔 꺼 둠 (Reveal에서 상태가 켬)
        void Awake()
        {
            if (_draw == null || _hud == null || _eye == null || _projectilePrefab == null || _wallPrefab == null || _aimMarkerPrefab == null)
                Debug.LogError("[Cast] 양피지·HUD·눈·탄·벽·땅 조준 표시 연결 안 됨", this);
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

        #region Init - 현장 규칙·마법사 몸(탄·벽의 피해 출처)·마나 캡슐을 받아 탄·벽 효과를 만들고, HUD 조준·방호막 표시를 끔
        /// <param name="service">현장 규칙 (탄·벽·조준 보정이 씀)</param>
        /// <param name="unit">마법사 몸 (탄·벽의 피해 출처·벽 높이)</param>
        /// <param name="mana">마나 캡슐 (쓰고, 마나 회복으로 채움)</param>
        public void Init(FieldService service, FieldUnitController unit, ManaService mana)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            _mana = mana ?? throw new ArgumentNullException(nameof(mana));
            _effects = new SpellEffectService(_projectilePrefab, _wallPrefab, _eye, unit, service);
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

        #region UnlockAll - 꺼질 때: 잠금 기억을 비우고 이동·시점 잠금만 풀라고 알림 (상호작용 감지기는 상태가 조작과 같이 끔: 여기서 켜면 꺼 둔 감지기가 다시 켜짐)
        void UnlockAll()
        {
            _moveLocked = false;
            _lookLocked = false;
            _interactLocked = false;
            ControlLockChanged?.Invoke(false, false);
        }
        #endregion

        #region Update - 멈췄으면 안 함. 방호막, 알림 글 지우기, 조준 중엔 조준 표시, 마나 회복 중엔 풀리는지 보고 마나를 채움
        void Update()
        {
            if (_state == CastState.Off) return;
            // 이번 프레임 시간 (초). 일시정지 중엔 0
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            UpdateShield(dt);
            if (_noteLeft > 0f)
            {
                _noteLeft -= dt;
                if (_noteLeft <= 0f) _hud.NoteText.gameObject.SetActive(false);
            }
            if (_state == CastState.Aiming) UpdateAim();
            else if (_state == CastState.Channeling) UpdateChannel(dt);
        }
        #endregion

        #region CanBegin - 단축키 시전을 받을 수 있는지: 켜져 있고 양피지·조준 중이 아니고 갈무리 중이 아닐 때 (마나 회복 중은 됨, 새 시전이 풂). 두루마리·효과 없음·혼자 효과 없는 룬·마나 모자람이면 알림 후 false (양피지가 안 뜸)
        /// <param name="spell">메모라이즈한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">메모라이즈한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public bool CanBegin(SpellSO spell, RuneSO rune)
        {
            if (!isActiveAndEnabled || IsBusy || _state == CastState.Off || _draw.IsLocked) return false;
            return TryMakeCast(spell, rune, out FieldCastSpec cast) && CanAfford(cast);
        }
        #endregion

        #region Begin - 단축키 시전: 받을 수 있으면 (마나 회복 중이면 풀고) HUD 양피지에 그 주문을 띄워 바로 그리기 시작 (펜은 가운데), 이동·시점·상호작용을 막음. 시작했으면 true
        /// <param name="spell">메모라이즈한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">메모라이즈한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public bool Begin(SpellSO spell, RuneSO rune)
        {
            if (!CanBegin(spell, rune)) return false;
            if (_state == CastState.Channeling) BreakChannel();
            TryMakeCast(spell, rune, out _cast);
            SetSteps(spell, rune);
            _state = CastState.Drawing;
            _draw.BeginNow(RunesOf(spell, rune), _cast.Name, OnDrawn);
            RefreshCrosshair();
            RefreshLocks();
            return true;
        }
        #endregion

        #region Accept - 코덱스 '마법 발동'으로 완성한 마법을 받음 (다중 룬 마법이나 룬 주문 중 하나): 켜져 있고 양피지·조준·갈무리 중이 아닐 때만 (마나 회복 중이면 풂). 막을 이유가 없으면 대상 룬대로 조준·바로 나가기 (코덱스를 펼친 채 조준)
        /// <param name="spell">완성한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">완성한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public void Accept(SpellSO spell, RuneSO rune)
        {
            if (!isActiveAndEnabled || IsBusy || _state == CastState.Off || _draw.IsLocked) return;
            if (!TryMakeCast(spell, rune, out FieldCastSpec cast) || !CanAfford(cast)) return;
            if (_state == CastState.Channeling) BreakChannel();
            _cast = cast;
            SetSteps(spell, rune);
            Release();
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

        #region OnDrawn - HUD 양피지가 완성됨: 양피지를 비우고 (완성 글은 잠깐 남음) 대상 룬대로 조준·바로 나가기
        void OnDrawn()
        {
            if (_state != CastState.Drawing) return;
            _state = CastState.Idle;
            _draw.ShowEmpty();
            Release();
        }
        #endregion

        #region OnDrawCanceled - HUD 양피지를 우클릭으로 취소함 (선을 그었으면 양피지가 갈무리): 마나는 안 씀, 양피지를 비우고 끝냄
        void OnDrawCanceled()
        {
            if (_state != CastState.Drawing) return;
            _state = CastState.Idle;
            _draw.ShowEmpty();
            EndFlow();
        }
        #endregion

        #region Release - 완성한 주문을 냄: 성공 사운드 알림 → 조준 단계가 있으면 조준, 없으면(자신) 마나 회복은 붙잡기·나머지는 바로 시전
        void Release()
        {
            PlaySuccess(_cast);
            if (_steps.Count > 0)
            {
                StartAim();
                return;
            }
            if (_cast.Effect == SpellFieldEffect.ManaRecovery) StartChannel();
            else Cast(_cast, default);
            EndFlow();
        }
        #endregion

        #region EndFlow - 양피지·조준이 끝남: 조준점·잠금을 맞추고 끝을 알림
        void EndFlow()
        {
            RefreshCrosshair();
            RefreshLocks();
            CastEnded?.Invoke();
        }
        #endregion

        #region RefreshCrosshair - 조준점은 코덱스를 안 펼쳤고 그리거나 조준하지 않을 때만
        void RefreshCrosshair()
        {
            if (_hud == null) return;
            _hud.Crosshair.SetActive(!_reading && !IsBusy);
        }
        #endregion

        #region RefreshLocks - 지금 상태로 잠금을 정해 바뀐 것만 알림: 갈무리 중엔 다, 그리는 중엔 이동·시점·상호작용, 조준 중엔 이동·상호작용 (시점은 됨), 마나 회복 중·쉴 땐 없음
        void RefreshLocks()
        {
            // 갈무리 중인지
            bool locked = _draw != null && _draw.IsLocked;
            // 이동 잠금
            bool move = locked || IsBusy;
            // 시점 잠금
            bool look = locked || _state == CastState.Drawing;
            if (move != _moveLocked || look != _lookLocked)
            {
                _moveLocked = move;
                _lookLocked = look;
                ControlLockChanged?.Invoke(move, look);
            }
            if (move == _interactLocked) return;
            _interactLocked = move;
            InteractLockChanged?.Invoke(move);
        }
        #endregion

        #region OnLocked - 갈무리 시작 (양피지 알림): 잠금을 맞춤
        /// <param name="seconds">갈무리 초 (안 씀)</param>
        void OnLocked(float seconds) => RefreshLocks();
        #endregion

        #region OnUnlocked - 갈무리 끝 (양피지 알림): 잠금을 맞춤
        void OnUnlocked() => RefreshLocks();
        #endregion

        #region OnFirePressed - 좌클릭: 조준 중이면 지금 단계를 고름 (목표 단계는 겨눈 목표가 있어야 함, 자리 단계는 시선이 닿은 땅). 마지막 단계면 발사
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnFirePressed(InputAction.CallbackContext context)
        {
            if (_state != CastState.Aiming) return;
            // 지금 단계
            SpellAimStep step = _steps[_step];
            if (step == SpellAimStep.Target)
            {
                // 겨눈 목표 (주문이 겨눌 수 있는 몸, 없으면 null)
                FieldUnitController target = _effects.AssistTarget(SpellAimCalculator.TargetKind(_cast.Effect));
                if (target == null)
                {
                    Note(NoTargetKey);
                    return;
                }
                _aimTarget = target;
            }
            else if (step != SpellAimStep.Direction) _aimPoint = _effects.GroundPoint();
            _step++;
            if (_step < _steps.Count) return;
            Fire();
        }
        #endregion

        #region OnCancelPressed - 우클릭: 조준 중이면 조준을 취소 (완성했으니 마나를 쓰고) 그 마법의 룬 수 × 1초 갈무리
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnCancelPressed(InputAction.CallbackContext context)
        {
            if (_state != CastState.Aiming) return;
            // 취소한 주문
            FieldCastSpec cast = _cast;
            HideAim();
            _state = CastState.Idle;
            _mana.Spend(cast.ManaCost);
            _draw.Recover(cast.Tier);
            EndFlow();
        }
        #endregion

        #region PlaySuccess - 받아들인 주문을 알림 (상태가 성공 사운드를 2D로 냄. 소리를 안 넣었으면 조용히 넘어감)
        /// <param name="cast">받아들여진 주문</param>
        void PlaySuccess(FieldCastSpec cast) => CastAccepted?.Invoke(cast);
        #endregion

        #region TryMakeCast - 주문으로 현장 값을 만듦. 두루마리·현장 효과 없는 주문·혼자 효과 없는 룬이면 알림 후 false
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 null)</param>
        /// <param name="cast">만든 현장 값</param>
        bool TryMakeCast(SpellSO spell, RuneSO rune, out FieldCastSpec cast)
        {
            cast = default;
            if (spell != null)
            {
                // 주문 이름 (지금 언어)
                string name = spell.Name.GetLocalizedString();
                if (spell.Kind == SpellKind.Scroll)
                {
                    Note(ScrollKey);
                    return false;
                }
                if (spell.FieldEffect == SpellFieldEffect.None)
                {
                    Note(NoEffectKey, name);
                    return false;
                }
                cast = FieldCastSpec.FromSpell(spell, name, spell.Runes.Count);
                return true;
            }
            if (rune == null) return false;
            // 룬 주문 이름 (지금 언어)
            string runeName = CodexService.RuneSpellName(rune);
            if (rune.SoloEffect == SpellFieldEffect.None)
            {
                Note(RuneAloneKey, runeName);
                return false;
            }
            cast = FieldCastSpec.FromRune(rune, runeName, 1);
            return true;
        }
        #endregion

        #region CanAfford - 마나가 모자라면 알림 후 false (마나가 안 드는 주문은 늘 됨)
        /// <param name="cast">쓸 주문</param>
        bool CanAfford(FieldCastSpec cast)
        {
            if (_mana.CanAfford(cast.ManaCost)) return true;
            Note(NoManaKey);
            return false;
        }
        #endregion

        #region SetSteps - 주문 룬으로 조준 단계를 정함 (디버그 조준 시험이 켜져 있으면 바꿈)
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void SetSteps(SpellSO spell, RuneSO rune)
        {
            _steps.Clear();
            _steps.AddRange(SpellAimCalculator.Steps(RunesOf(spell, rune)));
            DebugOverrideSteps(_steps);
        }
        #endregion

        #region RunesOf - 주문 룬 (룬 주문이면 그 룬 하나)
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 null)</param>
        static IReadOnlyList<RuneSO> RunesOf(SpellSO spell, RuneSO rune) => spell != null ? spell.Runes : new[] { rune };
        #endregion

        #region StartAim - 조준 시작 (시간 제한 없음): 첫 단계부터, 이동·상호작용만 잠그고 시점은 풂, 조준 표시를 켬
        void StartAim()
        {
            _step = 0;
            _aimTarget = null;
            _aimPoint = null;
            _state = CastState.Aiming;
            RefreshCrosshair();
            RefreshLocks();
            UpdateAim();
        }
        #endregion

        #region UpdateAim - 지금 단계 조준 표시: 방향은 가운데 조준 원, 목표는 겨눈 목표에 조준 원 (없으면 가운데), 자리·범위는 시선이 닿은 땅에 표시. 조준 글
        void UpdateAim()
        {
            // 지금 단계
            SpellAimStep step = _steps[_step];
            if (step == SpellAimStep.Point || step == SpellAimStep.Area)
            {
                _hud.AimRing.SetActive(false);
                ShowMarker(step == SpellAimStep.Area ? AreaSize() : PointMarkerSize);
                ShowAimText(step == SpellAimStep.Area ? AimAreaKey : AimPointKey, null);
                return;
            }
            HideMarker();
            // 겨눈 목표 (방향 단계는 안 봄. 주문이 겨눌 수 있는 몸)
            FieldUnitController target = step == SpellAimStep.Target ? _effects.AssistTarget(SpellAimCalculator.TargetKind(_cast.Effect)) : null;
            PlaceRing(target);
            if (step == SpellAimStep.Direction) ShowAimText(AimDirectionKey, null);
            else if (target == null) ShowAimText(AimTargetNoneKey, null);
            else ShowAimText(_step == _steps.Count - 1 ? AimTargetKey : AimTargetPickKey, target);
        }
        #endregion

        #region PlaceRing - 조준 원을 켜고 목표가 있으면 그 겨눌 점이 비친 화면 자리로, 없으면 (또는 뒤에 있으면) 가운데로
        /// <param name="target">겨눈 목표 (없으면 null)</param>
        void PlaceRing(FieldUnitController target)
        {
            _hud.AimRing.SetActive(true);
            // 조준 원 (HUD 가운데 앵커)
            var ring = (RectTransform)_hud.AimRing.transform;
            // 목표가 비친 화면 자리 (z는 앞 거리)
            Vector3 screen = target != null && _camera != null ? _camera.WorldToScreenPoint(target.AimPoint) : Vector3.zero;
            if (screen.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)ring.parent, screen, null, out Vector2 local))
            {
                ring.anchoredPosition = Vector2.zero;
                return;
            }
            ring.anchoredPosition = local;
        }
        #endregion

        #region AreaSize - 범위 조준 표시 지름 (m): 범위에 바로 내는 주문이면 그 범위 지름, 아니면 기본
        float AreaSize() => _cast.Effect == SpellFieldEffect.Burst && _cast.Area > 0f ? _cast.Area * 2f : AreaMarkerSize;
        #endregion

        #region ShowMarker - 땅 조준 표시를 시선이 닿은 땅에 그 지름으로 (처음이면 만듦)
        /// <param name="size">지름 (m)</param>
        void ShowMarker(float size)
        {
            if (_aimMarker == null && _aimMarkerPrefab != null) _aimMarker = Instantiate(_aimMarkerPrefab);
            if (_aimMarker == null) return;
            _aimMarker.transform.position = _effects.GroundPoint();
            _aimMarker.transform.localScale = new Vector3(size, 1f, size);
            _aimMarker.SetActive(true);
        }
        #endregion

        #region HideMarker - 땅 조준 표시를 끔
        void HideMarker()
        {
            if (_aimMarker != null) _aimMarker.SetActive(false);
        }
        #endregion

        #region ShowAimText - 조준·유지 글 (키·목표가 바뀔 때만 다시 씀): {0} 주문 이름, 목표가 있으면 {1} 목표 이름
        /// <param name="key">문구 키</param>
        /// <param name="target">겨눈 목표 (없으면 null)</param>
        void ShowAimText(string key, FieldUnitController target)
        {
            if (key == _aimShownKey && target == _aimShownTarget) return;
            _aimShownKey = key;
            _aimShownTarget = target;
            // 조준 글의 String Reference
            var text = _hud.AimText.StringReference;
            text.SetReference(Table, key);
            text.Arguments = target != null ? new object[] { _cast.Name, TargetName(target) } : new object[] { _cast.Name };
            _hud.AimText.gameObject.SetActive(true);
            _hud.AimText.RefreshString();
        }
        #endregion

        #region TargetName - 목표 이름 (지금 언어. 몬스터 이름, 용병이면 용병 이름, 아니면 빈 글)
        /// <param name="target">목표</param>
        static string TargetName(FieldUnitController target)
        {
            if (target.TryGetComponent(out EnemyController enemy) && enemy.Monster != null) return enemy.Monster.Name.GetLocalizedString();
            return target.TryGetComponent(out MercenaryController mercenary) && mercenary.Entry != null ? mercenary.Entry.Name.GetLocalizedString() : string.Empty;
        }
        #endregion

        #region Fire - 조준을 끝내고, 마나를 다시 보고 되면 고른 목표·자리로 시전
        void Fire()
        {
            // 쏠 주문
            FieldCastSpec cast = _cast;
            // 고른 것 (HideAim이 비우기 전에 꺼냄)
            var aim = new FieldAimSpec(_aimTarget, _aimPoint);
            HideAim();
            _state = CastState.Idle;
            if (CanAfford(cast)) Cast(cast, aim);
            EndFlow();
        }
        #endregion

        #region HideAim - 조준 표시를 끔: 조준 원(가운데로)·땅 표시·조준 글, 고른 것을 비움
        void HideAim()
        {
            _aimTarget = null;
            _aimPoint = null;
            _aimShownKey = null;
            _aimShownTarget = null;
            HideMarker();
            if (_hud == null) return;
            ((RectTransform)_hud.AimRing.transform).anchoredPosition = Vector2.zero;
            _hud.AimRing.SetActive(false);
            _hud.AimText.gameObject.SetActive(false);
        }
        #endregion

        #region Cast - 마나를 쓰고 효과를 냄: 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽·바로·범위·무기 강화·돌 피부는 효과 서비스가 (고른 목표·자리로), 방호막(마나 방패도)은 여기서. 효과 프리팹이 있으면 입힘
        /// <param name="cast">쓸 주문</param>
        /// <param name="aim">조준해서 고른 목표·자리</param>
        void Cast(FieldCastSpec cast, FieldAimSpec aim)
        {
            _mana.Spend(cast.ManaCost);
            if (cast.Effect != SpellFieldEffect.Shield)
            {
                _effects.Apply(cast, cast.Power, aim);
                return;
            }
            _shieldLeft = cast.Duration;
            ShieldChanged?.Invoke(cast.Power);
            ShowShield(cast.EffectPrefab);
        }
        #endregion

        #region StartChannel - 마나 회복을 붙잡기 시작 (마나를 쓰지 않음): 유지 글
        void StartChannel()
        {
            _state = CastState.Channeling;
            ShowAimText(ChannelKey, null);
        }
        #endregion

        #region UpdateChannel - 마나 회복: 움직이거나 푸는 입력을 눌렀으면 풀고, 아니면 초당 위력만큼 채움. 가득 차면 끝 (알림)
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateChannel(float dt)
        {
            if (Broken())
            {
                BreakChannel();
                return;
            }
            _mana.Gain(_cast.Power * dt);
            if (!_mana.IsFull) return;
            StopChannel();
            Note(ManaFullKey);
        }
        #endregion

        #region Broken - 마나 회복이 풀릴 입력: 이동 입력이 있거나 푸는 입력을 이번 프레임에 누름 (시점 돌리기는 됨)
        bool Broken()
        {
            if (_moveAction != null && _moveAction.ReadValue<Vector2>().sqrMagnitude > MoveDeadZone * MoveDeadZone) return true;
            foreach (InputAction action in _breakActions)
                if (action.WasPressedThisFrame()) return true;
            return false;
        }
        #endregion

        #region BreakChannel - 마나 회복이 풀림 (움직임·입력·새 시전): 끝내고 알림
        void BreakChannel()
        {
            StopChannel();
            Note(ChannelBrokenKey, _cast.Name);
        }
        #endregion

        #region StopChannel - 마나 회복을 끝냄: 유지 글을 끔 (붙잡는 중이 아니면 무시)
        void StopChannel()
        {
            if (_state != CastState.Channeling) return;
            _state = CastState.Idle;
            _aimShownKey = null;
            _aimShownTarget = null;
            if (_hud != null) _hud.AimText.gameObject.SetActive(false);
        }
        #endregion

        #region UpdateShield - 방호막 지속이 끝나면 받는 피해 배율을 되돌리라고 알리고 방호막 모습을 끔
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateShield(float dt)
        {
            if (_shieldLeft <= 0f) return;
            _shieldLeft -= dt;
            if (_shieldLeft > 0f) return;
            ShieldChanged?.Invoke(1f);
            HideShield();
        }
        #endregion

        #region ShowShield - 방호막 모습을 켬: 효과 프리팹이 있으면 눈에 붙여 입히고, 없으면 임시 푸른 화면
        /// <param name="prefab">효과 프리팹 (없으면 null)</param>
        void ShowShield(GameObject prefab)
        {
            HideShield();
            if (prefab != null)
            {
                _shieldFx = Instantiate(prefab, _eye);
                _shieldFx.transform.localPosition = Vector3.zero;
                _shieldFx.transform.localRotation = Quaternion.identity;
                return;
            }
            if (_hud != null && _hud.Shield != null) _hud.Shield.SetActive(true);
        }
        #endregion

        #region HideShield - 방호막 모습을 끔 (입힌 효과는 지우고 임시 화면은 끔)
        void HideShield()
        {
            if (_shieldFx != null)
            {
                Destroy(_shieldFx);
                _shieldFx = null;
            }
            if (_hud != null && _hud.Shield != null) _hud.Shield.SetActive(false);
        }
        #endregion

        #region Note - 조준점 아래 알림 글을 잠깐 띄움 (숲 테이블)
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값</param>
        void Note(string key, params object[] args)
        {
            // 알림 글의 String Reference
            var text = _hud.NoteText.StringReference;
            text.SetReference(Table, key);
            text.Arguments = args;
            _hud.NoteText.gameObject.SetActive(true);
            _hud.NoteText.RefreshString();
            _noteLeft = NoteSeconds;
        }
        #endregion
    }
}
