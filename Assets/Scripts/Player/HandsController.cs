using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    /// <summary>1인칭 두 손 (Player 프리팹 Head/Hands): 왼손에 코덱스, 오른손에 지팡이. 코덱스 키(C)를 누르면 왼손이 올라오며 코덱스가 눈앞에 펼쳐짐 (화면을 다 가리지 않는 월드 물건, 시간은 계속 흐름). 다시 누르거나 Esc·닫기 버튼이면 덮고 내림. 펼친 동안 시점·상호작용을 막고 걷기는 됨 (그리는 중엔 걷기도 막음). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함. 여관 방에서 손을 비우는 것, 새 시전 막기·화면 글자는 상태가 함</summary>
    public sealed class HandsController : MonoBehaviour
    {
        /// <summary>코덱스 입력 액션 경로 (전역 액션, C)</summary>
        const string CodexActionPath = "Player/Codex";

        /// <summary>1인칭 조작 (같은 프리팹. 인스펙터에서만 연결)</summary>
        [SerializeField] PlayerController _player;

        /// <summary>바라본 지점 찾기 (같은 프리팹. 인스펙터에서만 연결)</summary>
        [SerializeField] InteractDetector _detector;

        /// <summary>두 손과 든 물건 (여관 방에선 끔. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _held;

        /// <summary>코덱스를 든 왼손 (프리팹 자리 = 들고 걷는 자리. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _left;

        /// <summary>펼쳐 볼 때 왼손 자리 (왼손과 같은 부모. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _readPoint;

        /// <summary>왼손의 코덱스 (인스펙터에서만 연결)</summary>
        [SerializeField] CodexController _book;

        /// <summary>왼손을 올리거나 내리는 시간 (초, 임시)</summary>
        [SerializeField, Min(0.01f)] float _raiseSeconds = 0.4f;

        /// <summary>코덱스 입력. 없으면 null (Awake에서 에러 로그)</summary>
        InputAction _action;

        /// <summary>판정·이름·등록을 맡는 코덱스 캡슐</summary>
        CodexService _codex;

        /// <summary>가진 연구·공부를 맡는 연구 캡슐</summary>
        ResearchService _research;

        /// <summary>들고 걷는 자리 (왼손 처음 로컬 자리)</summary>
        Pose _home;

        /// <summary>왼손을 올린 정도 (0 들고 걷는 자리 ~ 1 펼쳐 보는 자리)</summary>
        float _raise;

        /// <summary>코덱스를 펼쳐 보는 중인지</summary>
        public bool IsReading { get; private set; }

        /// <summary>코덱스를 펼치거나 덮음 (펼쳤는지). 상태가 새 시전·화면 글자를 맞춤</summary>
        public event Action<bool> ReadingChanged;

        /// <summary>손에 든 코덱스의 연습·따라 그리기 판정이 끝남 (상태가 소리·튜토리얼을 맡음)</summary>
        public event Action<SpellJudgeSpec> PracticeJudged
        {
            add => _book.PracticeJudged += value;
            remove => _book.PracticeJudged -= value;
        }

        #region Awake - 연결 확인, 코덱스 액션 찾기, 들고 걷는 자리 적기, 처음엔 꺼 둠 (Reveal에서 상태가 켬)
        void Awake()
        {
            if (_player == null || _detector == null || _held == null || _left == null || _readPoint == null || _book == null)
                Debug.LogError("[Hands] 조작·지점 찾기·두 손·왼손·펼친 자리·코덱스 연결 안 됨", this);
            _action = InputSystem.actions.FindAction(CodexActionPath);
            if (_action == null) Debug.LogError($"[Hands] {CodexActionPath} 액션 없음");
            if (_left != null) _home = new Pose(_left.localPosition, _left.localRotation);
            enabled = false;
        }
        #endregion

        #region Init - 코덱스·연구 캡슐을 받고 손에 든 코덱스 표지를 채움
        /// <param name="codex">판정·이름·등록을 맡는 코덱스 캡슐</param>
        /// <param name="research">가진 연구·공부를 맡는 연구 캡슐</param>
        /// <param name="playerName">표지에 쓸 플레이어 이름</param>
        /// <param name="runes">룬 전부 (표지 마법진 둘레 그림)</param>
        public void Init(CodexService codex, ResearchService research, string playerName, IReadOnlyList<RuneSO> runes)
        {
            _codex = codex ?? throw new ArgumentNullException(nameof(codex));
            _research = research ?? throw new ArgumentNullException(nameof(research));
            _book.ShowCover(playerName, runes);
        }
        #endregion

        #region SetHeld - 코덱스·지팡이를 들거나 손을 비움 (여관 방)
        /// <param name="on">들지</param>
        public void SetHeld(bool on) => _held.SetActive(on);
        #endregion

        #region OnEnable - 코덱스 키 구독
        void OnEnable()
        {
            if (_action != null) _action.performed += OnCodexPressed;
        }
        #endregion

        #region OnDisable - 구독 해제, 펼친(덮는 중인) 코덱스를 바로 덮고 왼손을 들고 걷는 자리로
        void OnDisable()
        {
            if (_action != null) _action.performed -= OnCodexPressed;
            if (_book != null && _book.IsOpen) _book.ForceClose();
            if (IsReading) SetReading(false);
            _raise = 0f;
            PlaceLeft();
        }
        #endregion

        #region Update - 왼손을 펼쳐 보는 자리나 들고 걷는 자리로 옮김 (게임 시간, 일시정지 중엔 멈춤). 펼쳐 보며 그리는 중엔 걷기도 막음 (실전 시전과 같게)
        void Update()
        {
            if (IsReading) _player.MoveLocked = _book.IsCasting;
            // 왼손이 가야 할 정도
            float target = IsReading ? 1f : 0f;
            if (Mathf.Approximately(_raise, target)) return;
            _raise = Mathf.MoveTowards(_raise, target, Time.deltaTime / _raiseSeconds);
            PlaceLeft();
        }
        #endregion

        #region PlaceLeft - 왼손을 올린 정도에 맞는 자리로 (처음·끝 느리게)
        void PlaceLeft()
        {
            if (_left == null || _readPoint == null) return;
            // 부드러운 정도
            float k = Mathf.SmoothStep(0f, 1f, _raise);
            _left.SetLocalPositionAndRotation(
                Vector3.Lerp(_home.position, _readPoint.localPosition, k),
                Quaternion.Slerp(_home.rotation, _readPoint.localRotation, k));
        }
        #endregion

        #region OnCodexPressed - 코덱스 키: 펼쳐 보는 중이면 Esc와 같고 (그리는 중엔 그리기 취소, 아니면 덮음), 아니면 펼침
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnCodexPressed(InputAction.CallbackContext context)
        {
            if (!HandleCancel()) Read();
        }
        #endregion

        #region HandleCancel - Esc: 펼쳐 보는 중이면 그리던 것을 취소하거나 코덱스를 덮음. 펼쳐 보는 중이면 true (상태가 일시정지 메뉴를 안 엶)
        public bool HandleCancel()
        {
            if (!IsReading) return false;
            if (_book.IsCasting) _book.CancelCast();
            else Close();
            return true;
        }
        #endregion

        #region Read - 코덱스를 펼침: 커서를 풀고 바로 펼친 책으로. 손이 비었거나 덮는 중이거나 시전 중(걷기가 잠김)이면 무시
        void Read()
        {
            if (_codex == null || !_held.activeSelf || _book.IsOpen || _player.MoveLocked) return;
            SetReading(true);
            _book.Open(_codex, _research, Close);
            _book.Unfold();
        }
        #endregion

        #region Close - 코덱스를 덮고 조작을 바로 돌려줌 (책은 덮이면서 내려감. 장을 넘기는 중이면 무시)
        void Close()
        {
            if (!IsReading || _book.IsBusy) return;
            _book.Close(null);
            SetReading(false);
        }
        #endregion

        #region SetReading - 펼쳐 보는 중인지 바꿈: 펼치면 커서를 풀고 시점·상호작용을 막고, 덮으면 되돌림. 상태에 알림
        /// <param name="on">펼쳤는지</param>
        void SetReading(bool on)
        {
            IsReading = on;
            Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
            _player.LookLocked = on;
            _player.MoveLocked = false;
            _detector.enabled = !on;
            ReadingChanged?.Invoke(on);
        }
        #endregion
    }
}
