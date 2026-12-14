using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>현장 시전 (숲): 완성한 마법을 받아(손에 든 코덱스 '마법 발동' → 상태가 Accept로 넘김) 처리함. 두루마리·효과 없는 주문·혼자 효과 없는 룬·마나 모자람은 알림만, 아니면 성공 사운드 → 방호막은 바로, 나머지는 3초 조준(시점만, 좌클릭이나 3초 끝 발사, 우클릭은 취소·룬 수 × 1초 갈무리) → 효과(투사체·불벽·방호막, 효과 프리팹이 있으면 입힘). 마나(초당 9 회복), 만드는 룬 혼자 던지기. 조준 중 이동, 갈무리 중 이동·시점·상호작용을 막음 (갈무리 시간·글은 HUD 그리기 패드). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함. 탄·벽은 SpellEffectService가 하고, 받아들임은 CastAccepted로 알림 (소리는 상태가 함). 조작 잠금·상호작용 잠금·방호막 배율도 알림만 내고, 플레이어·몸·감지기는 상태가 바꿈. 코덱스를 펼친 동안엔 조준점을 숨김</summary>
    public sealed class FieldCastController : MonoBehaviour
    {
        /// <summary>발사 입력 액션 경로 (전역 액션, 왼쪽 버튼. 조준 중에만)</summary>
        const string FireActionPath = "Player/Attack";

        /// <summary>조준 취소 입력 액션 경로 (전역 액션, 오른쪽 버튼. 조준 중에만)</summary>
        const string CancelActionPath = "Player/CancelCast";

        /// <summary>완성 뒤 조준 시간 (초, v1)</summary>
        const float AimSeconds = 3f;

        /// <summary>최대 마나 (v1: 100 + 마나 × 8, 마나 0. 임시)</summary>
        const float ManaMaxValue = 100f;

        /// <summary>초당 마나 회복 (v1)</summary>
        const float ManaRegen = 9f;

        /// <summary>알림 글이 남는 시간 (초)</summary>
        const float NoteSeconds = 1.6f;

        /// <summary>조준 글 키 ({0} 이름, {1} 남은 초)</summary>
        const string AimKey = "field.aim";

        /// <summary>알림: 마나 모자람</summary>
        const string NoManaKey = "field.note.no_mana";

        /// <summary>알림: 두루마리는 현장에서 안 만듦</summary>
        const string ScrollKey = "field.note.scroll";

        /// <summary>알림: 혼자서는 효과 없는 룬 ({0} 룬 주문 이름)</summary>
        const string RuneAloneKey = "field.note.rune_alone";

        /// <summary>알림: 현장 효과가 아직 없는 주문 ({0} 주문 이름)</summary>
        const string NoEffectKey = "field.note.no_effect";

        /// <summary>숲 문구 테이블</summary>
        static readonly TableReference Table = "Field";

        /// <summary>시전 상태</summary>
        enum CastState
        {
            /// <summary>Init 전</summary>
            Off,

            /// <summary>겨누지 않음</summary>
            Idle,

            /// <summary>완성 뒤 3초 조준</summary>
            Aiming,
        }

        /// <summary>HUD 그리기 패드 (갈무리 시간·글. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellDrawController _draw;

        /// <summary>숲 HUD (조준점·조준 원·조준 글·알림 글·방호막 화면. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldHudView _hud;

        /// <summary>겨누는 눈 (플레이어 Head. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _eye;

        /// <summary>주문 탄 프리팹 (SpellProjectile.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellProjectileController _projectilePrefab;

        /// <summary>화염 벽 프리팹 (FlameWall.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] FlameWallController _wallPrefab;

        /// <summary>탄·벽 효과</summary>
        SpellEffectService _effects;

        /// <summary>발사 입력</summary>
        InputAction _fireAction;

        /// <summary>조준 취소 입력</summary>
        InputAction _cancelAction;

        /// <summary>지금 시전 상태</summary>
        CastState _state;

        /// <summary>조준 중인 주문</summary>
        FieldCastSpec _aim;

        /// <summary>조준 남은 시간 (초)</summary>
        float _aimLeft;

        /// <summary>조준 글에 마지막으로 넣은 남은 시간 (0.1초 단위, 바뀔 때만 글을 다시 씀)</summary>
        int _aimShown = -1;

        /// <summary>알림 글을 숨길 때까지 (초)</summary>
        float _noteLeft;

        /// <summary>방호막 남은 시간 (초)</summary>
        float _shieldLeft;

        /// <summary>방호막에 입힌 효과 프리팹 (없으면 null)</summary>
        GameObject _shieldFx;

        /// <summary>손에 든 코덱스를 펼친 중인지 (조준점을 숨김)</summary>
        bool _reading;

        /// <summary>지금 마나</summary>
        public float Mana { get; private set; }

        /// <summary>최대 마나</summary>
        public float ManaMax => ManaMaxValue;

        /// <summary>완성한 주문을 받아들임 (조준·방호막 전. 상태가 성공 사운드를 내고 손에 든 코덱스를 덮음)</summary>
        public event Action<FieldCastSpec> CastAccepted;

        /// <summary>조작 잠금이 바뀜 (이동 잠금, 시점 잠금). 상태가 손에 넣음</summary>
        public event Action<bool, bool> ControlLockChanged;

        /// <summary>상호작용 잠금이 바뀜 (갈무리 동안 잠금). 상태가 상호작용 감지기를 끄고 켬</summary>
        public event Action<bool> InteractLockChanged;

        /// <summary>방호막이 켜지거나 끝남 (마법사 몸이 받는 피해 배율, 끝나면 1). 상태가 몸에 넣음</summary>
        public event Action<float> ShieldChanged;

        #region Awake - 연결 확인, 입력 액션 찾기, 처음엔 꺼 둠 (Reveal에서 상태가 켬)
        void Awake()
        {
            if (_draw == null || _hud == null || _eye == null || _projectilePrefab == null || _wallPrefab == null)
                Debug.LogError("[Cast] 그리기 패드·HUD·눈·탄·벽 연결 안 됨", this);
            _fireAction = FindAction(FireActionPath);
            _cancelAction = FindAction(CancelActionPath);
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

        #region Init - 현장 규칙·마법사 몸(탄·벽의 피해 출처)을 받아 탄·벽 효과를 만들고 마나를 채움, HUD 조준·방호막 표시를 끔
        /// <param name="service">현장 규칙 (탄·벽이 씀)</param>
        /// <param name="unit">마법사 몸 (탄·벽의 피해 출처·벽 높이)</param>
        public void Init(FieldService service, FieldUnitController unit)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            _effects = new SpellEffectService(_projectilePrefab, _wallPrefab, _eye, unit, service);
            Mana = ManaMax;
            _state = CastState.Idle;
            if (_hud == null) return;
            _hud.AimRing.SetActive(false);
            _hud.AimText.gameObject.SetActive(false);
            _hud.NoteText.gameObject.SetActive(false);
            if (_hud.Shield != null) _hud.Shield.SetActive(false);
            RefreshCrosshair();
        }
        #endregion

        #region OnEnable - 발사·취소 입력 구독, 패드 갈무리 알림 구독
        void OnEnable()
        {
            if (_state == CastState.Off || _draw == null) return;
            if (_fireAction != null) _fireAction.performed += OnFirePressed;
            if (_cancelAction != null) _cancelAction.performed += OnCancelPressed;
            _draw.Locked += OnLocked;
            _draw.Unlocked += OnUnlocked;
        }
        #endregion

        #region OnDisable - 구독 해제, 패드를 끝내고 (겨누던 것·갈무리도 그만둠) 조작 잠금을 풂 (상태가 끄거나 마법사가 죽을 때)
        void OnDisable()
        {
            if (_fireAction != null) _fireAction.performed -= OnFirePressed;
            if (_cancelAction != null) _cancelAction.performed -= OnCancelPressed;
            if (_draw != null)
            {
                _draw.Locked -= OnLocked;
                _draw.Unlocked -= OnUnlocked;
                _draw.End();
            }
            if (_state == CastState.Aiming) HideAim();
            if (_state != CastState.Off) UnlockPlayer();
            HideShield();
        }
        #endregion

        #region Update - 멈췄으면 안 함. 마나 회복, 방호막, 알림 글 지우기, 조준 중엔 남은 시간
        void Update()
        {
            if (_state == CastState.Off) return;
            // 이번 프레임 시간 (초)
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Mana = Mathf.Min(ManaMax, Mana + ManaRegen * dt);
            UpdateShield(dt);
            if (_noteLeft > 0f)
            {
                _noteLeft -= dt;
                if (_noteLeft <= 0f) _hud.NoteText.gameObject.SetActive(false);
            }
            if (_state == CastState.Aiming) UpdateAim(dt);
        }
        #endregion

        #region Accept - 완성한 마법을 받음 (다중 룬 마법이나 룬 주문 중 하나): 켜져 있고 겨누지 않을 때만. 현장 값을 만들어 막을 이유가 없으면 성공 사운드 → 방호막은 바로, 나머지는 3초 조준
        /// <param name="spell">완성한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">완성한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public void Accept(SpellSO spell, RuneSO rune)
        {
            if (!isActiveAndEnabled || _state != CastState.Idle) return;
            if (!TryMakeCast(spell, rune, out FieldCastSpec cast) || !CanCast(cast)) return;
            PlaySuccess(cast);
            if (cast.Effect == SpellFieldEffect.Shield)
            {
                Cast(cast);
                return;
            }
            StartAim(cast);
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

        #region RefreshCrosshair - 조준점은 코덱스를 안 펼쳤고 겨누지 않을 때만
        void RefreshCrosshair()
        {
            if (_hud == null) return;
            _hud.Crosshair.SetActive(!_reading && _state != CastState.Aiming);
        }
        #endregion

        #region OnLocked - 갈무리 시작: 이동·시점 잠금과 상호작용 잠금 알림 (상태가 손·감지기에 넣음)
        /// <param name="seconds">갈무리 초 (안 씀)</param>
        void OnLocked(float seconds)
        {
            ControlLockChanged?.Invoke(true, true);
            InteractLockChanged?.Invoke(true);
        }
        #endregion

        #region OnUnlocked - 갈무리 끝: 이동·시점·상호작용 잠금을 푸는 알림
        void OnUnlocked()
        {
            UnlockPlayer();
            InteractLockChanged?.Invoke(false);
        }
        #endregion

        #region UnlockPlayer - 이동·시점 잠금을 푸는 알림
        void UnlockPlayer() => ControlLockChanged?.Invoke(false, false);
        #endregion

        #region OnFirePressed - 좌클릭: 조준 중이면 발사
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnFirePressed(InputAction.CallbackContext context)
        {
            if (_state == CastState.Aiming) Fire();
        }
        #endregion

        #region OnCancelPressed - 우클릭: 조준 중이면 조준을 취소하고 그 마법의 룬 수 × 1초 갈무리
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnCancelPressed(InputAction.CallbackContext context)
        {
            if (_state != CastState.Aiming) return;
            // 취소한 마법의 룬 수
            int runes = _aim.Tier;
            HideAim();
            _draw.Recover(runes);
        }
        #endregion

        #region PlaySuccess - 받아들인 주문을 알림 (상태가 성공 사운드를 2D로 내고 손에 든 코덱스를 덮음. 소리를 안 넣었으면 조용히 넘어감)
        /// <param name="cast">받아들여진 주문</param>
        void PlaySuccess(FieldCastSpec cast) => CastAccepted?.Invoke(cast);
        #endregion

        #region TryMakeCast - 완성한 마법으로 현장 값을 만듦. 두루마리·현장 효과 없는 주문·혼자 효과 없는 룬이면 알림 후 false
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

        #region CanCast - 마나가 모자라면 알림 후 false
        /// <param name="cast">쓸 주문</param>
        bool CanCast(FieldCastSpec cast)
        {
            if (Mana >= cast.ManaCost) return true;
            Note(NoManaKey);
            return false;
        }
        #endregion

        #region StartAim - 3초 조준 시작: 이동만 잠그고 시점은 푸는 알림, 조준 원·글을 켬
        /// <param name="cast">조준할 주문</param>
        void StartAim(FieldCastSpec cast)
        {
            _aim = cast;
            _aimLeft = AimSeconds;
            _aimShown = -1;
            _state = CastState.Aiming;
            ControlLockChanged?.Invoke(true, false);
            RefreshCrosshair();
            _hud.AimRing.SetActive(true);
            RefreshAimText();
        }
        #endregion

        #region UpdateAim - 조준 남은 시간을 셈. 다 되면 발사, 아니면 조준 글 갱신
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateAim(float dt)
        {
            _aimLeft -= dt;
            if (_aimLeft <= 0f)
            {
                Fire();
                return;
            }
            RefreshAimText();
        }
        #endregion

        #region RefreshAimText - 조준 글 "이름 · 남은 초 · 좌클릭 시전 · 우클릭 취소" (0.1초가 바뀔 때만 다시 씀)
        void RefreshAimText()
        {
            // 보일 남은 시간 (0.1초 단위)
            int tenths = Mathf.CeilToInt(Mathf.Max(0f, _aimLeft) * 10f);
            if (tenths == _aimShown) return;
            _aimShown = tenths;
            // 조준 글의 String Reference
            var text = _hud.AimText.StringReference;
            text.SetReference(Table, AimKey);
            text.Arguments = new object[] { _aim.Name, (tenths / 10f).ToString("F1", CultureInfo.InvariantCulture) };
            _hud.AimText.gameObject.SetActive(true);
            _hud.AimText.RefreshString();
        }
        #endregion

        #region Fire - 조준을 끝내고, 마나를 다시 보고 되면 시전
        void Fire()
        {
            if (_state != CastState.Aiming) return;
            // 쏠 주문 (HideAim이 상태를 바꾸기 전에 꺼냄)
            FieldCastSpec cast = _aim;
            HideAim();
            if (CanCast(cast)) Cast(cast);
        }
        #endregion

        #region HideAim - 조준을 끝냄: 이동·시점 잠금을 풀고 조준 원·글을 끄고 조준점을 맞춤
        void HideAim()
        {
            if (_state == CastState.Aiming) _state = CastState.Idle;
            UnlockPlayer();
            if (_hud == null) return;
            _hud.AimRing.SetActive(false);
            _hud.AimText.gameObject.SetActive(false);
            RefreshCrosshair();
        }
        #endregion

        #region Cast - 마나를 쓰고 효과를 냄: 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽은 효과 서비스가, 방호막은 여기서. 효과 프리팹이 있으면 입힘
        /// <param name="cast">쓸 주문</param>
        void Cast(FieldCastSpec cast)
        {
            Mana -= cast.ManaCost;
            if (cast.Effect != SpellFieldEffect.Shield)
            {
                _effects.Apply(cast, cast.Power);
                return;
            }
            _shieldLeft = cast.Duration;
            ShieldChanged?.Invoke(cast.Power);
            ShowShield(cast.EffectPrefab);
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