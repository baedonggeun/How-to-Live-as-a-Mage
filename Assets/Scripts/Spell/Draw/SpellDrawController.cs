using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace Mage
{
    /// <summary>주문 그리기 패드 (책상·손에 든 코덱스의 주문 연습·메모라이즈·마법 발동·연구 따라 그리기, 숲 HUD의 단축키 시전 양피지): 주문 룬을 받으면 마법진(장식·바탕)에 그 룬을 반투명 안내로 깔고, 마법진 안을 좌클릭하면 그리기 시작 (커서 잠금, 펜은 누른 자리에서 마우스 이동량으로 움직임, 양피지 안에서만). 좌클릭을 누른 동안 선을 긋고, 떼면 그 획에 가장 가까운 칸을 바로 판정 (SpellSlotJudgeCalculator): 켜지면 그 룬 그림이 진하게 남고, 틀(원)을 넘었거나 남는 선이 있으면 그 칸 선을 지움. 모든 칸이 켜지면 완성 (커서를 되돌리고 할 일). 우클릭은 취소: 선을 그었으면 룬 수 × 1초 갈무리 (아무것도 못 함), 아니면 그냥 취소 (둘 다 취소 알림). 코덱스 연습·메모라이즈의 Esc는 갈무리 없이 취소 (CancelCast). 숲 HUD는 단축키로 받자마자 그리기 시작 (BeginNow, 펜은 가운데). 일시정지 중엔 입력이 꺼져 그리던 그대로 멈춤. 결과 글·갈무리 시간은 게임 시간 (일시정지 중엔 멈춤)</summary>
    public sealed class SpellDrawController : MonoBehaviour
    {
        /// <summary>그리기 시작·선 긋기 입력 액션 경로 (전역 액션, 왼쪽 버튼)</summary>
        const string PenActionPath = "Player/Attack";

        /// <summary>취소 입력 액션 경로 (전역 액션, 오른쪽 버튼)</summary>
        const string CancelActionPath = "Player/CancelCast";

        /// <summary>펜을 움직일 입력 액션 경로 (전역 액션, 마우스 이동량)</summary>
        const string LookActionPath = "Player/Look";

        /// <summary>이보다 가까운 점은 안 넣음 (마법진 단위. 점 수를 줄이려고)</summary>
        const float MinPointGap = 1.5f;

        /// <summary>펜이 칸 가장자리에서 떨어져 있는 거리 (칸 단위)</summary>
        const float PenMargin = 8f;

        /// <summary>룬 하나당 갈무리 시간 (초). 룬 주문 1초, 2룬 마법 2초 …</summary>
        public const float RecoverSecondsPerRune = 1f;

        /// <summary>안내 글: 주문 선택 전</summary>
        const string SelectKey = "cast.select";

        /// <summary>안내 글: 주문을 고른 뒤 (그리기 시작·취소 방법)</summary>
        const string HintKey = "cast.hint";

        /// <summary>룬이 켜짐 ({0} 룬 이름, {1} 켜진 칸 수, {2} 칸 수)</summary>
        const string LitKey = "cast.slot.lit";

        /// <summary>틀을 넘어 그 칸 선을 지움 ({0} 룬 이름)</summary>
        const string CrossKey = "cast.slot.cross";

        /// <summary>남는 선이 있어 그 칸 선을 지움 ({0} 룬 이름)</summary>
        const string ExtraKey = "cast.slot.extra";

        /// <summary>완성 ({0} 주문 이름)</summary>
        const string CompleteKey = "cast.result.complete";

        /// <summary>취소 (갈무리 없음)</summary>
        const string CanceledKey = "cast.result.canceled";

        /// <summary>갈무리 중 글 키 ({0} 남은 초)</summary>
        const string RecoverKey = "cast.recover";

        /// <summary>주문 그리기 문구 테이블</summary>
        static readonly TableReference Table = "Cast";

        /// <summary>같은 칸의 참조 (인스펙터에서만 연결)</summary>
        [SerializeField] SpellDrawView _view;

        /// <summary>펜 속도 (마우스 화면 픽셀 1당 펜 화면 픽셀)</summary>
        [SerializeField, Min(0.1f)] float _penSpeed = 1f;

        /// <summary>안내 글을 보일지 (책상·손 코덱스는 켬, 숲 HUD는 끔)</summary>
        [SerializeField] bool _showHint = true;

        /// <summary>결과 글을 보이는 시간 (초, 게임 시간). 0이면 다음 글까지 남김 (코덱스). 숲은 1.4</summary>
        [SerializeField, Min(0f)] float _resultSeconds;

        /// <summary>칸마다 쌓인 선 (마법진 단위, 켜진 칸은 비움)</summary>
        readonly List<List<Vector2[]>> _slotStrokes = new();

        /// <summary>칸 모서리 월드 좌표 (펜 속도 계산에 다시 씀)</summary>
        readonly Vector3[] _corners = new Vector3[4];

        /// <summary>마법진 장식 획 (코덱스가 넘김. 없으면 빔)</summary>
        IReadOnlyList<Vector2[]> _decoration = Array.Empty<Vector2[]>();

        /// <summary>받은 주문 룬 (Begin ~ ShowEmpty·End. 없으면 null)</summary>
        IReadOnlyList<RuneSO> _runes;

        /// <summary>받은 주문 배치</summary>
        MagicCircleSpec _spec;

        /// <summary>칸마다 켜졌는지</summary>
        bool[] _lit = Array.Empty<bool>();

        /// <summary>켜진 칸 수</summary>
        int _litCount;

        /// <summary>받은 주문 이름 (완성 글)</summary>
        string _name = string.Empty;

        /// <summary>완성 뒤 할 일</summary>
        Action _onCompleted;

        /// <summary>그리기를 시작해도 되는지 묻는 함수 (넘기는 중·조준 중 같은 때 막음). 없으면 null (늘 됨)</summary>
        Func<bool> _canStart;

        /// <summary>그리는 중인 획 (마법진 단위). 없으면 null</summary>
        List<Vector2> _stroke;

        /// <summary>이번 그리기에서 선을 그었는지 (우클릭 취소 갈무리)</summary>
        bool _drew;

        /// <summary>그리는 중인지 (좌클릭으로 시작한 때부터 완성·취소까지)</summary>
        bool _casting;

        /// <summary>좌클릭을 누르고 있는지 (선을 긋는 중)</summary>
        bool _penDown;

        /// <summary>펜 자리 (칸 가운데 기준, 칸 단위)</summary>
        Vector2 _pen;

        /// <summary>칸 단위 1당 화면 픽셀 (그리기를 시작할 때 잼. 월드 캔버스도 마우스 1픽셀 = 펜 1픽셀이 되게)</summary>
        float _pixelsPerUnit = 1f;

        /// <summary>갈무리 남은 시간 (초, 게임 시간). 0이면 갈무리 아님</summary>
        float _lockLeft;

        /// <summary>갈무리 글에 마지막으로 넣은 남은 시간 (0.1초 단위, 바뀔 때만 글을 다시 씀)</summary>
        int _lockShown = -1;

        /// <summary>결과 글을 지울 때까지 (초, 게임 시간. 0이면 안 지움)</summary>
        float _resultLeft;

        /// <summary>그리기를 시작하기 전 커서 잠금 상태</summary>
        CursorLockMode _prevCursor;

        /// <summary>그리기를 시작한 포인터의 화면 위치 (끝나면 되돌림)</summary>
        Vector2? _pointerBefore;

        /// <summary>커서를 푼 뒤 포인터를 되돌릴 차례인지 (푼 프레임엔 유니티가 포인터를 가운데에 두어서 다음 프레임에 되돌림)</summary>
        bool _restorePending;

        /// <summary>그리는 동안 이 캔버스 포인터 입력(UI 클릭)을 꺼 뒀는지</summary>
        bool _raycasterOff;

        /// <summary>입력을 구독했는지</summary>
        bool _subscribed;

        /// <summary>이 칸이 든 맨 위 캔버스 (펜 속도·포인터 자리 계산)</summary>
        Canvas _canvas;

        /// <summary>이 칸이 든 캔버스의 UI 클릭 검출 (그리는 동안엔 꺼서 커서 자리의 버튼이 눌리지 않게)</summary>
        GraphicRaycaster _raycaster;

        /// <summary>그리기 시작·선 긋기 입력. 없으면 null (Awake에서 에러 로그)</summary>
        InputAction _penAction;

        /// <summary>취소 입력</summary>
        InputAction _cancelAction;

        /// <summary>펜 이동 입력 (마우스 이동량)</summary>
        InputAction _lookAction;

        /// <summary>갈무리가 시작됨 (갈무리 초)</summary>
        public event Action<float> Locked;

        /// <summary>갈무리가 끝남</summary>
        public event Action Unlocked;

        /// <summary>그리기를 취소함 (우클릭·직접 취소. 선을 그은 우클릭이면 갈무리가 먼저 시작됨)</summary>
        public event Action Canceled;

        /// <summary>주문을 받은 중인지 (Begin ~ ShowEmpty·End)</summary>
        public bool IsActive => _runes != null;

        /// <summary>그리는 중인지</summary>
        public bool IsCasting => _casting;

        /// <summary>갈무리 중인지 (아무것도 못 함)</summary>
        public bool IsLocked => _lockLeft > 0f;

        #region Awake - 연결 확인, 입력 액션·캔버스 찾기, 빈 칸으로
        void Awake()
        {
            if (_view == null || _view.Frame == null || _view.Guide == null || _view.Glyphs == null || _view.Ink == null || _view.Result == null || _view.Hint == null)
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

        #region SetDecoration - 마법진 장식 획을 정함 (코덱스 표지를 채울 때. 주문이 없으면 장식만 보임)
        /// <param name="decoration">장식 획 (마법진 단위, 없으면 null)</param>
        public void SetDecoration(IReadOnlyList<Vector2[]> decoration)
        {
            _decoration = decoration ?? Array.Empty<Vector2[]>();
            RefreshFrame();
        }
        #endregion

        #region Begin - 주문 받기: 마법진 장식·바탕에 그 룬을 반투명 안내로 깔고 입력을 구독, 선·켜진 룬·결과 글을 비움 (다시 부르면 처음부터. 갈무리는 그대로 이어짐)
        /// <param name="runes">주문 룬 (룬 주문이면 하나)</param>
        /// <param name="name">주문 이름 (지금 언어, 완성 글)</param>
        /// <param name="onCompleted">완성 뒤 할 일 (없으면 null)</param>
        /// <param name="canStart">그리기를 시작해도 되는지 묻는 함수 (없으면 null: 늘 됨)</param>
        public void Begin(IReadOnlyList<RuneSO> runes, string name, Action onCompleted, Func<bool> canStart = null)
        {
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            if (_casting) EndCasting();
            _runes = runes;
            _name = name ?? string.Empty;
            _onCompleted = onCompleted;
            _canStart = canStart;
            _spec = MagicCircleLayoutCalculator.Build(runes);
            ResetSlots();
            Subscribe(true);
            RefreshFrame();
            if (_view == null) return;
            _view.Guide.SetCircleStrokes(Templates(false), MagicCircleLayoutCalculator.Radius);
            if (IsLocked) return;
            _resultLeft = 0f;
            _view.Result.gameObject.SetActive(false);
            ShowHint(HintKey);
        }
        #endregion

        #region BeginNow - 주문을 받고 바로 그리기 시작 (숲 HUD 단축키 시전): 펜은 양피지 가운데, 커서는 이미 잠겨 있어 되돌릴 포인터 자리 없음. 갈무리 중이면 받기만 함
        /// <param name="runes">주문 룬 (룬 주문이면 하나)</param>
        /// <param name="name">주문 이름 (지금 언어, 완성 글)</param>
        /// <param name="onCompleted">완성 뒤 할 일 (없으면 null)</param>
        public void BeginNow(IReadOnlyList<RuneSO> runes, string name, Action onCompleted)
        {
            Begin(runes, name, onCompleted);
            if (IsLocked) return;
            StartCast(null, ((RectTransform)transform).rect.center);
        }
        #endregion

        #region ShowEmpty - 주문 선택 전 화면: 주문을 놓고 장식만 보임, "주문을 선택하세요" 안내 (갈무리·남는 결과 글은 그대로 이어짐)
        public void ShowEmpty()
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

        #region CancelCast - 직접 취소 (코덱스 연습·메모라이즈의 Esc): 갈무리 없이 그리기를 끝내고 선·켜진 룬을 비움, 취소 알림
        public void CancelCast()
        {
            if (!_casting) return;
            EndCasting();
            ResetSlots();
            ShowResult(CanceledKey);
            Canceled?.Invoke();
        }
        #endregion

        #region Recover - 갈무리: 룬 수 × 1초 동안 아무것도 못 함 (0 이하면 무시)
        /// <param name="runeCount">취소한 마법의 룬 수</param>
        public void Recover(int runeCount) => Lock(runeCount * RecoverSecondsPerRune);
        #endregion

        #region Lock - 갈무리 시작: 새 그리기를 막고 "갈무리 중 · N초"를 보임, 끝날 때까지 시작·끝을 알림
        /// <param name="seconds">갈무리 초 (0 이하면 무시)</param>
        public void Lock(float seconds)
        {
            if (seconds <= 0f) return;
            _lockLeft = seconds;
            _lockShown = -1;
            _resultLeft = 0f;
            ShowLockText();
            Locked?.Invoke(seconds);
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

        #region UpdateRestore - 커서를 푼 다음 프레임에 포인터를 그리기 시작한 자리로 되돌림 (그 사이 다시 잠겼으면 안 함)
        void UpdateRestore()
        {
            if (!_restorePending) return;
            _restorePending = false;
            if (_pointerBefore.HasValue && Mouse.current != null && Cursor.lockState != CursorLockMode.Locked)
                Mouse.current.WarpCursorPosition(_pointerBefore.Value);
        }
        #endregion

        #region UpdatePen - 마우스 이동량으로 펜을 옮기고 칸(양피지) 안으로 자름. 선을 긋는 중이면 점을 더함
        void UpdatePen()
        {
            if (_lookAction == null) return;
            // 이번 프레임 펜 이동 (칸 단위)
            Vector2 delta = _lookAction.ReadValue<Vector2>() * (_penSpeed / _pixelsPerUnit);
            if (delta == Vector2.zero) return;
            _pen = ClampPen(_pen + delta);
            if (_view != null && _view.Pen != null) _view.Pen.anchoredPosition = _pen;
            if (_penDown) PenMove(ToCircle(_pen));
        }
        #endregion

        #region UpdateLock - 갈무리 시간을 줄이고 글을 갱신. 끝나면 글을 지우고 알림
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateLock(float dt)
        {
            if (_lockLeft <= 0f) return;
            _lockLeft -= dt;
            if (_lockLeft <= 0f)
            {
                _lockLeft = 0f;
                HideResult();
                Unlocked?.Invoke();
                return;
            }
            ShowLockText();
        }
        #endregion

        #region UpdateResult - 결과 글을 보인 지 정한 시간이 지났으면 지움 (정한 시간이 0이면 안 지움)
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateResult(float dt)
        {
            if (_resultLeft <= 0f) return;
            _resultLeft -= dt;
            if (_resultLeft > 0f) return;
            _resultLeft = 0f;
            HideResult();
        }
        #endregion

        #region Subscribe - 입력 구독·해제 (그리기 시작·선 긋기, 취소). 이미 그 상태면 그대로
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

        #region OnPenPressed - 좌클릭: 그리는 중이면 펜 자리에서 새 획. 아니면 주문을 받았고 갈무리 중이 아니고 시작을 막지 않았을 때, 포인터가 마법진 안이면 그 자리에서 그리기 시작 + 새 획
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnPenPressed(InputAction.CallbackContext context)
        {
            if (!_casting)
            {
                if (!IsActive || IsLocked || (_canStart != null && !_canStart())) return;
                if (!TryPointer(out Vector2 screen, out Vector2 local)) return;
                StartCast(screen, local);
            }
            _penDown = true;
            BeginStroke(ToCircle(_pen));
        }
        #endregion

        #region OnPenReleased - 좌클릭을 뗌: 그리던 획을 끝내고 그 칸을 판정
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnPenReleased(InputAction.CallbackContext context)
        {
            if (!_casting || !_penDown) return;
            _penDown = false;
            EndStroke();
        }
        #endregion

        #region OnCancelPressed - 우클릭: 그리는 중이면 취소 (선을 그었으면 갈무리)
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnCancelPressed(InputAction.CallbackContext context)
        {
            if (_casting) CancelRecover();
        }
        #endregion

        #region TryPointer - 보이는 포인터가 마법진 안이면 그 화면 위치·칸 좌표 (커서가 잠겼거나 마우스가 없거나 마법진 밖이면 false)
        /// <param name="screen">포인터 화면 위치</param>
        /// <param name="local">칸 좌표</param>
        bool TryPointer(out Vector2 screen, out Vector2 local)
        {
            screen = default;
            local = default;
            if (Cursor.lockState == CursorLockMode.Locked || Mouse.current == null) return false;
            screen = Mouse.current.position.ReadValue();
            // 월드 캔버스면 그 카메라 (오버레이면 없음)
            Camera cam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, cam, out local)) return false;
            return ToCircle(local).magnitude <= MagicCircleLayoutCalculator.Radius;
        }
        #endregion

        #region StartCast - 그리기 시작: 앞 결과·선·켜진 룬을 지우고 양피지·펜 점을 켬(펜은 누른 자리), 커서를 잠금
        /// <param name="screen">누른 포인터 화면 위치 (끝나면 되돌림. 커서가 이미 잠겨 있었으면 null)</param>
        /// <param name="local">누른 자리 (칸 좌표)</param>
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
                _view.Hint.gameObject.SetActive(false);
                if (_view.Board != null) _view.Board.SetActive(true);
                if (_view.Pen != null)
                {
                    _view.Pen.anchoredPosition = _pen;
                    _view.Pen.gameObject.SetActive(true);
                }
            }
            LockCursor();
        }
        #endregion

        #region EndCasting - 그리기 끝: 그리던 획·양피지·펜 점을 끄고 커서·UI 클릭을 되돌림 (선·켜진 룬·결과 글은 부른 쪽이 정함)
        void EndCasting()
        {
            _casting = false;
            _penDown = false;
            _stroke = null;
            if (_view != null)
            {
                if (_view.Board != null) _view.Board.SetActive(false);
                if (_view.Pen != null) _view.Pen.gameObject.SetActive(false);
            }
            RefreshInk();
            UnlockCursor();
        }
        #endregion

        #region CancelRecover - 우클릭 취소: 그리기를 끝내고 선·켜진 룬을 비움. 선을 그었으면 주문 룬 수 × 1초 갈무리, 아니면 "취소". 취소 알림
        void CancelRecover()
        {
            // 선을 그었는지 (끝난 획 또는 그리는 중인 획)
            bool drew = _drew || (_stroke != null && _stroke.Count >= 2);
            // 주문 룬 수
            int runes = _runes != null ? _runes.Count : 0;
            EndCasting();
            ResetSlots();
            if (drew) Recover(runes);
            else ShowResult(CanceledKey);
            Canceled?.Invoke();
        }
        #endregion

        #region Complete - 모든 칸이 켜짐: 그리기를 끝내고(켜진 룬은 다음 그리기까지 남김) "{이름} 완성"을 보인 뒤 할 일
        void Complete()
        {
            // 완성 뒤 할 일 (그 안에서 다시 Begin해도 되게 먼저 꺼냄)
            Action done = _onCompleted;
            EndCasting();
            ShowResult(CompleteKey, _name);
            done?.Invoke();
        }
        #endregion

        #region ClampPen - 펜 자리를 칸 안으로 자름 (가장자리 여백)
        /// <param name="pen">펜 자리 (칸 좌표)</param>
        Vector2 ClampPen(Vector2 pen)
        {
            // 칸 크기
            Rect area = ((RectTransform)transform).rect;
            return new Vector2(
                Mathf.Clamp(pen.x, area.xMin + PenMargin, area.xMax - PenMargin),
                Mathf.Clamp(pen.y, area.yMin + PenMargin, area.yMax - PenMargin));
        }
        #endregion

        #region ToCircle - 칸 좌표를 마법진 단위로 (칸 가운데 0,0, 짧은 변의 반 = 반지름 198)
        /// <param name="local">칸 좌표</param>
        Vector2 ToCircle(Vector2 local)
        {
            // 칸 크기
            Rect area = ((RectTransform)transform).rect;
            // 칸 짧은 변의 반
            float half = Mathf.Min(area.width, area.height) * 0.5f;
            return half > 0f ? (local - area.center) * (MagicCircleLayoutCalculator.Radius / half) : Vector2.zero;
        }
        #endregion

        #region LockCursor - 커서를 잠그고(펜은 마우스 이동량으로 움직임) 이 캔버스의 UI 클릭을 꺼 둠 (커서 자리의 버튼이 눌리지 않게). 되돌리기 대기 중이었으면 취소
        void LockCursor()
        {
            _restorePending = false;
            _prevCursor = Cursor.lockState;
            Cursor.lockState = CursorLockMode.Locked;
            if (_raycaster != null && _raycaster.enabled)
            {
                _raycaster.enabled = false;
                _raycasterOff = true;
            }
        }
        #endregion

        #region UnlockCursor - 커서·UI 클릭을 되돌림. 커서는 우리가 잠근 그대로일 때만 (그 사이 일시정지가 풀었으면 건드리지 않음). 그리기 시작한 포인터 자리로 되돌릴 차례를 받음
        void UnlockCursor()
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = _prevCursor;
                _restorePending = _pointerBefore.HasValue;
            }
            if (_raycasterOff && _raycaster != null) _raycaster.enabled = true;
            _raycasterOff = false;
        }
        #endregion

        #region PixelsPerUnit - 이 칸의 화면 픽셀 폭 / 칸 단위 폭 (오버레이 캔버스면 배율, 월드 캔버스면 카메라에 비친 크기)
        float PixelsPerUnit()
        {
            // 이 칸
            var rect = (RectTransform)transform;
            if (_canvas == null || rect.rect.width <= 0f) return 1f;
            // 월드 좌표를 화면에 옮길 카메라 (오버레이면 없음)
            Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            rect.GetWorldCorners(_corners);
            // 왼쪽 아래~오른쪽 아래 화면 픽셀 거리
            float pixels = Vector2.Distance(RectTransformUtility.WorldToScreenPoint(cam, _corners[0]), RectTransformUtility.WorldToScreenPoint(cam, _corners[3]));
            return pixels > 0.01f ? pixels / rect.rect.width : 1f;
        }
        #endregion

        #region BeginStroke - 새 획 시작 (앞 획은 끝냄)
        /// <param name="point">마법진 단위 점</param>
        void BeginStroke(Vector2 point)
        {
            EndStroke();
            _stroke = new List<Vector2> { point };
            RefreshInk();
        }
        #endregion

        #region PenMove - 그리는 중이면 점을 더함 (앞 점과 너무 가까우면 뺌)
        /// <param name="point">마법진 단위 점</param>
        void PenMove(Vector2 point)
        {
            if (_stroke == null) return;
            if ((point - _stroke[_stroke.Count - 1]).sqrMagnitude < MinPointGap * MinPointGap) return;
            _stroke.Add(point);
            RefreshInk();
        }
        #endregion

        #region EndStroke - 그리던 획을 끝냄: 점 2개 이상이면 그 획에 가장 가까운 칸에 넣고 판정
        void EndStroke()
        {
            if (_stroke == null) return;
            // 끝난 획 (점 2개 미만이면 버림)
            Vector2[] stroke = _stroke.Count >= 2 ? _stroke.ToArray() : null;
            _stroke = null;
            if (stroke != null)
            {
                _drew = true;
                JudgeStroke(stroke);
            }
            RefreshInk();
        }
        #endregion

        #region JudgeStroke - 획을 가장 가까운 칸에 넣고 그 칸을 판정 (켜진 칸이면 버림): 켜지면 룬 그림을 남기고 다 켜졌으면 완성, 틀을 넘었거나 남는 선이 있으면 그 칸 선을 지움
        /// <param name="stroke">끝난 획 (마법진 단위)</param>
        void JudgeStroke(Vector2[] stroke)
        {
            // 넣을 칸
            int index = SpellSlotJudgeCalculator.Nearest(_spec, stroke);
            if (index < 0 || _lit[index]) return;
            _slotStrokes[index].Add(stroke);
            // 그 칸
            MagicCircleSlotSpec slot = _spec.Slots[index];
            // 판정
            SpellSlotJudge judge = SpellSlotJudgeCalculator.Judge(slot, _slotStrokes[index]);
            if (judge == SpellSlotJudge.Pending) return;
            _slotStrokes[index].Clear();
            // 룬 이름 (지금 언어)
            string rune = slot.Rune.Name.GetLocalizedString();
            if (judge != SpellSlotJudge.Lit)
            {
                ShowResult(judge == SpellSlotJudge.Crossed ? CrossKey : ExtraKey, rune);
                return;
            }
            _lit[index] = true;
            _litCount++;
            RefreshGlyphs();
            if (_litCount == _lit.Length) Complete();
            else ShowResult(LitKey, rune, _litCount, _lit.Length);
        }
        #endregion

        #region ClearRunes - 주문을 놓음: 입력 구독 해제, 배치·선·켜진 룬을 비우고 장식만 보임, "주문을 선택하세요" 안내 (갈무리 중이면 갈무리 글, 시간이 남은 결과 글이면 결과 글은 그대로)
        void ClearRunes()
        {
            Subscribe(false);
            _runes = null;
            _name = string.Empty;
            _onCompleted = null;
            _canStart = null;
            _spec = default;
            ResetSlots();
            RefreshFrame();
            if (_view == null) return;
            if (_view.Guide != null) _view.Guide.Clear();
            if (_view.Board != null) _view.Board.SetActive(false);
            if (_view.Pen != null) _view.Pen.gameObject.SetActive(false);
            if (IsLocked || _resultLeft > 0f) return;
            if (_view.Result != null) _view.Result.gameObject.SetActive(false);
            ShowHint(SelectKey);
        }
        #endregion

        #region ResetSlots - 칸마다 선·켜짐을 지금 배치에 맞춰 비우고 선·켜진 룬 그림을 지움
        void ResetSlots()
        {
            // 칸 수
            int count = _spec.Slots.Count;
            _slotStrokes.Clear();
            for (int i = 0; i < count; i++) _slotStrokes.Add(new List<Vector2[]>());
            _lit = new bool[count];
            _litCount = 0;
            _stroke = null;
            RefreshGlyphs();
            RefreshInk();
        }
        #endregion

        #region Templates - 칸 룬 그림 획을 모음 (켜진 칸만 또는 전부)
        /// <param name="litOnly">켜진 칸만 모을지</param>
        List<Vector2[]> Templates(bool litOnly)
        {
            // 모은 획
            var strokes = new List<Vector2[]>();
            for (int i = 0; i < _spec.Slots.Count; i++)
                if (!litOnly || (i < _lit.Length && _lit[i])) strokes.AddRange(_spec.Slots[i].Template);
            return strokes;
        }
        #endregion

        #region RefreshFrame - 장식 + 받은 주문 바탕을 그림
        void RefreshFrame()
        {
            if (_view == null || _view.Frame == null) return;
            // 그릴 획 (장식 + 바탕)
            var strokes = new List<Vector2[]>(_decoration);
            strokes.AddRange(_spec.Frame);
            _view.Frame.SetCircleStrokes(strokes, MagicCircleLayoutCalculator.Radius);
        }
        #endregion

        #region RefreshGlyphs - 켜진 칸의 룬 그림을 진하게 그림
        void RefreshGlyphs()
        {
            if (_view == null || _view.Glyphs == null) return;
            _view.Glyphs.SetCircleStrokes(Templates(true), MagicCircleLayoutCalculator.Radius);
        }
        #endregion

        #region RefreshInk - 칸마다 쌓인 선과 그리는 중인 획을 다시 그림
        void RefreshInk()
        {
            if (_view == null || _view.Ink == null) return;
            // 그릴 획 전부
            var all = new List<IReadOnlyList<Vector2>>();
            foreach (List<Vector2[]> strokes in _slotStrokes) all.AddRange(strokes);
            if (_stroke != null) all.Add(_stroke);
            _view.Ink.SetCircleStrokes(all, MagicCircleLayoutCalculator.Radius);
        }
        #endregion

        #region ShowHint - 안내 글 키를 넣고 보임 (안내 글을 안 보이는 칸이면 끔)
        /// <param name="key">문구 키</param>
        void ShowHint(string key)
        {
            if (_view == null || _view.Hint == null) return;
            if (!_showHint)
            {
                _view.Hint.gameObject.SetActive(false);
                return;
            }
            SetText(_view.Hint, key);
        }
        #endregion

        #region HideResult - 결과 글을 지우고, 그리는 중이 아니면 안내 글을 다시 보임 (주문을 받았으면 그리기 안내, 아니면 주문 선택 안내)
        void HideResult()
        {
            if (_view == null) return;
            _view.Result.gameObject.SetActive(false);
            if (!_casting) ShowHint(IsActive ? HintKey : SelectKey);
        }
        #endregion

        #region ShowLockText - "갈무리 중 · N초" (0.1초가 바뀔 때만 다시 씀)
        void ShowLockText()
        {
            if (_view == null) return;
            // 보일 남은 시간 (0.1초 단위)
            int tenths = Mathf.CeilToInt(_lockLeft * 10f);
            if (tenths == _lockShown) return;
            _lockShown = tenths;
            _view.Hint.gameObject.SetActive(false);
            SetText(_view.Result, RecoverKey, (tenths / 10f).ToString("F1", CultureInfo.InvariantCulture));
        }
        #endregion

        #region ShowResult - 결과 글을 보임 (안내 글은 숨김, 정한 시간 뒤 지움)
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값</param>
        void ShowResult(string key, params object[] args)
        {
            if (_view == null) return;
            _view.Hint.gameObject.SetActive(false);
            SetText(_view.Result, key, args);
            _resultLeft = _resultSeconds;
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