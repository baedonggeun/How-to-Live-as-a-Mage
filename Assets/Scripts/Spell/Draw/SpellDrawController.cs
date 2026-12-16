using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace Mage
{
    /// <summary>화면 양피지 (전초기지·숲 HUD 하나. 단축키 시전·코덱스 마법 발동은 현장 시전이, 코덱스 주문 연습·연구 따라 그리기는 코덱스가 씀): 주문 룬을 받으면 양피지를 띄우고 마법진(장식·바탕)에 그 룬을 반투명 안내로 깔고 바로 그리기 시작 (커서 잠금, 펜은 양피지 가운데에서 마우스 이동량으로 움직임, 양피지 안에서만. 커서가 보이던 때면 끝난 뒤 포인터를 그 자리로 되돌림). 좌클릭을 누른 동안 선을 긋고, 떼면 그 획에 가장 가까운 칸을 바로 판정 (SpellSlotJudgeCalculator): 켜지면 그 룬 그림이 진하게 남고, 틀(원)을 넘었거나 남는 선이 있으면 그 칸 선을 지움. 모든 칸이 켜지면 완성 (커서를 되돌리고 할 일, 양피지는 닫을 때까지 완성 그림을 보임). 우클릭은 취소: 시전이면 선을 그었을 때 룬 수 × 1초 갈무리 (아무것도 못 함), 연습이거나 선을 안 그었으면 그냥 취소 (둘 다 취소 알림). 연습의 Esc는 갈무리 없이 취소 (CancelCast). 일시정지 중엔 입력이 꺼져 그리던 그대로 멈춤. 결과 글·갈무리 시간은 게임 시간 (일시정지 중엔 멈춤)</summary>
    public sealed partial class SpellDrawController : MonoBehaviour
    {
        /// <summary>선 긋기 입력 액션 경로 (전역 액션, 왼쪽 버튼)</summary>
        const string PenActionPath = "Player/Attack";

        /// <summary>취소 입력 액션 경로 (전역 액션, 오른쪽 버튼)</summary>
        const string CancelActionPath = "Player/CancelCast";

        /// <summary>펜을 움직일 입력 액션 경로 (전역 액션, 마우스 이동량)</summary>
        const string LookActionPath = "Player/Look";

        /// <summary>룬 하나당 갈무리 시간 (초). 룬 주문 1초, 2룬 마법 2초 …</summary>
        public const float RecoverSecondsPerRune = 1f;

        /// <summary>취소 (갈무리 없음)</summary>
        const string CanceledKey = "cast.result.canceled";

        /// <summary>주문 그리기 문구 테이블</summary>
        static readonly TableReference Table = "Cast";

        /// <summary>같은 칸의 참조 (인스펙터에서만 연결)</summary>
        [SerializeField] SpellDrawView _view;

        /// <summary>펜 속도 (마우스 화면 픽셀 1당 펜 화면 픽셀)</summary>
        [SerializeField, Min(0.1f)] float _penSpeed = 1f;

        /// <summary>결과 글을 보이는 시간 (초, 게임 시간). 0이면 다음 글까지 남김</summary>
        [SerializeField, Min(0f)] float _resultSeconds = 1.4f;

        /// <summary>마법진 장식 획 (상태가 넘김. 없으면 빔. 주문을 받은 동안만 보임)</summary>
        IReadOnlyList<Vector2[]> _decoration = Array.Empty<Vector2[]>();

        /// <summary>받은 주문 룬 (BeginNow ~ Close·End. 없으면 null)</summary>
        IReadOnlyList<RuneSO> _runes;

        /// <summary>받은 주문 배치</summary>
        MagicCircleSpec _spec;

        /// <summary>받은 주문 이름 (완성 글)</summary>
        string _name = string.Empty;

        /// <summary>완성 뒤 할 일</summary>
        Action _onCompleted;

        /// <summary>연습인지 (우클릭 취소에 갈무리 없음)</summary>
        bool _practice;

        /// <summary>그리는 중인 획 (마법진 단위). 없으면 null</summary>
        List<Vector2> _stroke;

        /// <summary>이번 그리기에서 선을 그었는지 (우클릭 취소 갈무리)</summary>
        bool _drew;

        /// <summary>그리는 중인지 (받은 때부터 완성·취소까지)</summary>
        bool _casting;

        /// <summary>좌클릭을 누르고 있는지 (선을 긋는 중)</summary>
        bool _penDown;

        /// <summary>펜 자리 (칸 가운데 기준, 칸 단위)</summary>
        Vector2 _pen;

        /// <summary>칸 단위 1당 화면 픽셀 (그리기를 시작할 때 잼. 마우스 1픽셀 = 펜 1픽셀이 되게)</summary>
        float _pixelsPerUnit = 1f;

        /// <summary>갈무리 남은 시간 (초, 게임 시간). 0이면 갈무리 아님</summary>
        float _lockLeft;

        /// <summary>결과 글을 지울 때까지 (초, 게임 시간. 0이면 안 지움)</summary>
        float _resultLeft;

        /// <summary>그리기를 시작할 때 보이던 포인터의 화면 위치 (끝나면 되돌림. 커서가 이미 잠겨 있었으면 null)</summary>
        Vector2? _pointerBefore;

        /// <summary>커서를 푼 뒤 포인터를 되돌릴 차례인지 (푼 프레임엔 유니티가 포인터를 가운데에 두어서 다음 프레임에 되돌림)</summary>
        bool _restorePending;

        /// <summary>입력을 구독했는지</summary>
        bool _subscribed;

        /// <summary>이 칸이 든 맨 위 캔버스 (펜 속도 계산)</summary>
        Canvas _canvas;

        /// <summary>이 칸이 든 캔버스의 UI 클릭 검출 (그리는 동안엔 꺼서 커서 자리의 버튼이 눌리지 않게)</summary>
        GraphicRaycaster _raycaster;

        /// <summary>선 긋기 입력. 없으면 null (Awake에서 에러 로그)</summary>
        InputAction _penAction;

        /// <summary>취소 입력</summary>
        InputAction _cancelAction;

        /// <summary>펜 이동 입력 (마우스 이동량)</summary>
        InputAction _lookAction;

        /// <summary>갈무리가 시작됨 (갈무리 초)</summary>
        public event Action<float> Locked;

        /// <summary>갈무리가 끝남</summary>
        public event Action Unlocked;

        /// <summary>그리기를 취소함 (우클릭·직접 취소. 시전에서 선을 그은 우클릭이면 갈무리가 먼저 시작됨)</summary>
        public event Action Canceled;

        /// <summary>주문을 받아 양피지가 떠 있는지 (BeginNow ~ Close·End)</summary>
        public bool IsActive => _runes != null;

        /// <summary>그리는 중인지</summary>
        public bool IsCasting => _casting;

        /// <summary>갈무리 중인지 (아무것도 못 함)</summary>
        public bool IsLocked => _lockLeft > 0f;

        #region Awake - 연결 확인, 입력 액션·캔버스 찾기, 닫은 양피지로
        void Awake()
        {
            if (_view == null || _view.Frame == null || _view.Guide == null || _view.Glyphs == null || _view.Ink == null || _view.Result == null)
                Debug.LogError("[Draw] SpellDrawView·그림 칸·글자 연결 안 됨", this);
            _penAction = FindAction(PenActionPath);
            _cancelAction = FindAction(CancelActionPath);
            _lookAction = FindAction(LookActionPath);
            Canvas canvas = GetComponentInParent<Canvas>();
            _canvas = canvas != null ? canvas.rootCanvas : null;
            _raycaster = GetComponentInParent<GraphicRaycaster>();
            ClearRunes();
        }
        #endregion

        #region FindAction - 전역 입력 액션 찾기. 없으면 에러 로그 후 null
        /// <param name="path">액션 경로 (묶음/이름)</param>
        static InputAction FindAction(string path)
        {
            // 찾은 액션 (없으면 null)
            var action = InputSystem.actions.FindAction(path);
            if (action == null) Debug.LogError($"[Draw] {path} 액션 없음");
            return action;
        }
        #endregion

        #region OnDisable - 꺼지면 그리기를 끝냄 (입력 구독 해제)
        void OnDisable() => End();
        #endregion

        #region SetDecoration - 마법진 장식 획을 정함 (씬이 준비될 때 상태가 룬 전부로 만들어 넘김. 주문을 받은 동안만 보임)
        /// <param name="decoration">장식 획 (마법진 단위, 없으면 null)</param>
        public void SetDecoration(IReadOnlyList<Vector2[]> decoration)
        {
            _decoration = decoration ?? Array.Empty<Vector2[]>();
            RefreshFrame();
        }
        #endregion

        #region BeginNow - 주문을 받아 양피지를 띄우고 바로 그리기 시작: 마법진 장식·바탕에 그 룬을 반투명 안내로 깔고 입력을 구독, 선·켜진 룬·결과 글을 비움, 펜은 양피지 가운데 (커서가 보이던 때면 끝난 뒤 포인터를 되돌림). 갈무리 중이면 받기만 함
        /// <param name="runes">주문 룬 (룬 주문이면 하나)</param>
        /// <param name="name">주문 이름 (지금 언어, 완성 글)</param>
        /// <param name="onCompleted">완성 뒤 할 일 (없으면 null)</param>
        /// <param name="practice">연습인지 (우클릭 취소에 갈무리 없음. 코덱스 주문 연습·연구 따라 그리기)</param>
        public void BeginNow(IReadOnlyList<RuneSO> runes, string name, Action onCompleted, bool practice = false)
        {
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            if (_casting) EndCasting();
            _runes = runes;
            _name = name ?? string.Empty;
            _onCompleted = onCompleted;
            _practice = practice;
            _spec = MagicCircleLayoutCalculator.Build(runes);
            ResetSlots();
            Subscribe(true);
            RefreshFrame();
            if (_view == null) return;
            _view.Guide.SetCircleStrokes(Templates(false), MagicCircleLayoutCalculator.Radius);
            if (_view.Board != null) _view.Board.SetActive(true);
            if (IsLocked) return;
            // 커서가 보이던 때의 포인터 자리 (잠겨 있었으면 없음)
            Vector2? pointer = Cursor.lockState != CursorLockMode.Locked && Mouse.current != null ? Mouse.current.position.ReadValue() : null;
            StartCast(pointer, ((RectTransform)transform).rect.center);
        }
        #endregion

        #region Close - 양피지를 닫음: 그리던 것을 끝내고 주문을 놓아 안 보임 (갈무리·남은 결과 글·포인터 되돌리기는 그대로 이어짐)
        public void Close()
        {
            if (_casting) EndCasting();
            ClearRunes();
        }
        #endregion

        #region End - 그리기 끝: 입력 구독 해제, 그리기·갈무리를 조용히 끝내고 포인터 되돌리기 대기·주문·선을 비움 (여러 번 불려도 됨, Awake 전에도 됨)
        public void End()
        {
            if (_casting) EndCasting();
            _restorePending = false;
            _lockLeft = 0f;
            ClearRunes();
        }
        #endregion

        #region CancelCast - 직접 취소 (연습의 Esc): 갈무리 없이 그리기를 끝내고 선·켜진 룬을 비움, 취소 알림
        public void CancelCast()
        {
            if (!_casting) return;
            EndCasting();
            ResetSlots();
            ShowResult(CanceledKey);
            Canceled?.Invoke();
        }
        #endregion

        #region Update - 포인터 되돌리기 확인. 그리는 중이면 펜 이동. 갈무리·결과 글 시간 (게임 시간)
        void Update()
        {
            UpdateRestore();
            if (_casting) UpdatePen();
            // 이번 프레임 게임 시간 (초). 일시정지 중엔 0
            float dt = Time.deltaTime;
            UpdateLock(dt);
            UpdateResult(dt);
        }
        #endregion

        #region Subscribe - 입력 구독·해제 (선 긋기, 취소). 이미 그 상태면 그대로
        /// <param name="on">구독할지 (false면 해제)</param>
        void Subscribe(bool on)
        {
            if (_subscribed == on) return;
            _subscribed = on;
            if (_penAction != null)
            {
                if (on)
                {
                    _penAction.performed += OnPenPressed;
                    _penAction.canceled += OnPenReleased;
                }
                else
                {
                    _penAction.performed -= OnPenPressed;
                    _penAction.canceled -= OnPenReleased;
                }
            }
            if (_cancelAction != null)
            {
                if (on) _cancelAction.performed += OnCancelPressed;
                else _cancelAction.performed -= OnCancelPressed;
            }
        }
        #endregion

        #region OnCancelPressed - 우클릭: 그리는 중이면 취소 (시전에서 선을 그었으면 갈무리)
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnCancelPressed(InputAction.CallbackContext context)
        {
            if (_casting) CancelRecover();
        }
        #endregion

        #region StartCast - 그리기 시작: 앞 결과·선·켜진 룬을 지우고 펜 점을 켬(펜은 받은 자리), 커서를 잠금
        /// <param name="screen">그리기 전 보이던 포인터 화면 위치 (끝나면 되돌림. 커서가 이미 잠겨 있었으면 null)</param>
        /// <param name="local">펜 자리 (칸 좌표)</param>
        void StartCast(Vector2? screen, Vector2 local)
        {
            _casting = true;
            _penDown = false;
            _drew = false;
            ResetSlots();
            _resultLeft = 0f;
            _pixelsPerUnit = PixelsPerUnit();
            _pointerBefore = screen;
            _pen = ClampPen(local);
            if (_view != null)
            {
                _view.Result.gameObject.SetActive(false);
                if (_view.Pen != null)
                {
                    _view.Pen.anchoredPosition = _pen;
                    _view.Pen.gameObject.SetActive(true);
                }
            }
            LockCursor();
        }
        #endregion

        #region EndCasting - 그리기 끝: 그리던 획·펜 점을 끄고 커서·UI 클릭을 되돌림 (양피지·선·켜진 룬·결과 글은 부른 쪽이 정함)
        void EndCasting()
        {
            _casting = false;
            _penDown = false;
            _stroke = null;
            if (_view != null && _view.Pen != null) _view.Pen.gameObject.SetActive(false);
            RefreshInk();
            UnlockCursor();
        }
        #endregion

        #region CancelRecover - 우클릭 취소: 그리기를 끝내고 선·켜진 룬을 비움. 시전에서 선을 그었으면 주문 룬 수 × 1초 갈무리, 아니면 "취소". 취소 알림
        void CancelRecover()
        {
            // 선을 그었는지 (끝난 획 또는 그리는 중인 획)
            bool drew = _drew || (_stroke != null && _stroke.Count >= 2);
            // 주문 룬 수
            int runes = _runes != null ? _runes.Count : 0;
            EndCasting();
            ResetSlots();
            if (drew && !_practice) Recover(runes);
            else ShowResult(CanceledKey);
            Canceled?.Invoke();
        }
        #endregion

        #region ClearRunes - 주문을 놓음: 입력 구독 해제, 배치·선·켜진 룬·장식을 비우고 양피지·펜 점을 끔 (갈무리 중이면 갈무리 글, 시간이 남은 결과 글이면 결과 글은 그대로)
        void ClearRunes()
        {
            Subscribe(false);
            _runes = null;
            _name = string.Empty;
            _onCompleted = null;
            _practice = false;
            _spec = default;
            ResetSlots();
            RefreshFrame();
            if (_view == null) return;
            if (_view.Guide != null) _view.Guide.Clear();
            if (_view.Board != null) _view.Board.SetActive(false);
            if (_view.Pen != null) _view.Pen.gameObject.SetActive(false);
            if (IsLocked || _resultLeft > 0f) return;
            if (_view.Result != null) _view.Result.gameObject.SetActive(false);
        }
        #endregion

        #region SetText - 글자에 이 테이블 키·자리 값을 넣고 켬 (자리 값 먼저: 키를 바꾸는 순간 바로 다시 쓰므로, 앞 글의 자리 값이 남아 있으면 자리 수가 모자라 에러)
        /// <param name="text">넣을 글자</param>
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값</param>
        static void SetText(LocalizeStringEvent text, string key, params object[] args)
        {
            // 글자의 String Reference
            var reference = text.StringReference;
            reference.Arguments = args != null && args.Length > 0 ? args : null;
            reference.SetReference(Table, key);
            text.gameObject.SetActive(true);
            text.RefreshString();
        }
        #endregion
    }
}
