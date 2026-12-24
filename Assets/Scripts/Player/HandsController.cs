using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    /// <summary>1인칭 두 손 (Player 프리팹 Head/Hands): 왼손에 코덱스, 오른손에 지팡이. 코덱스 키(C)를 누르면 왼손이 올라오며 코덱스가 눈앞에 펼쳐짐 (화면을 다 가리지 않는 월드 물건, 시간은 계속 흐름). 메모라이즈(N)는 상태가 StartMemorize로 (펼치며 주문 연습 탭·메모라이즈를 켬). 다시 누르거나 Esc·닫기 버튼이면 덮고 내림 (연습·따라 그리기로 화면 양피지에 그리는 중엔 그리기 취소). 단축키·코덱스 시전 전엔 상태가 TryClose·Close로 덮음. 펼친 동안 시점·상호작용을 막고 걷기는 됨 (그리는 중엔 걷기도 막음). 현장 시전 잠금(조준·갈무리)은 상태가 SetCastLock으로 넣고, 펼친 채 조준하면 커서를 잠그고 시점을 풂 (그동안 코덱스 입력은 막음). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함. 여관 방에서 손을 비우는 것, 화면 글자는 상태가 함</summary>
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

        /// <summary>화면 양피지 (펼친 코덱스의 연습·따라 그리기)</summary>
        SpellDrawController _pad;

        /// <summary>들고 걷는 자리 (왼손 처음 로컬 자리)</summary>
        Pose _home;

        /// <summary>왼손을 올린 정도 (0 들고 걷는 자리 ~ 1 펼쳐 보는 자리)</summary>
        float _raise;

        /// <summary>펼친 코덱스에서 주문을 누르면 마법 발동인지 (전초기지 밖만)</summary>
        bool _canCast;

        /// <summary>펼친 코덱스에서 메모라이즈를 켤 수 있는지 묻는 함수 (Init이 받음)</summary>
        Func<bool> _canMemorize;

        /// <summary>현장 시전 이동 잠금 (조준·갈무리)</summary>
        bool _castMove;

        /// <summary>현장 시전 시점 잠금 (갈무리)</summary>
        bool _castLook;

        /// <summary>코덱스를 펼쳐 보는 중인지</summary>
        public bool IsReading { get; private set; }

        /// <summary>펼친 코덱스에서 메모라이즈를 켰는지</summary>
        public bool IsMemorizing => IsReading && _book.IsMemorizing;

        /// <summary>코덱스를 펼치거나 덮음 (펼쳤는지). 상태가 새 시전·화면 글자를 맞춤</summary>
        public event Action<bool> ReadingChanged;

        /// <summary>손에 든 코덱스의 연습·따라 그리기 마법진 완성 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 소리·튜토리얼을 맡음</summary>
        public event Action<SpellSO, RuneSO> PracticeCompleted
        {
            add => _book.PracticeCompleted += value;
            remove => _book.PracticeCompleted -= value;
        }

        /// <summary>손에 든 코덱스에서 전초기지 밖 주문을 누름 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 덮고 현장 시전에 넘김</summary>
        public event Action<SpellSO, RuneSO> MagicCast
        {
            add => _book.MagicCast += value;
            remove => _book.MagicCast -= value;
        }

        /// <summary>손에 든 코덱스에서 메모라이즈를 켠 채 주문을 누름 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 메모라이즈 캡슐에 넣음</summary>
        public event Action<SpellSO, RuneSO> MemorizePicked
        {
            add => _book.MemorizePicked += value;
            remove => _book.MemorizePicked -= value;
        }

        /// <summary>손에 든 코덱스의 펼친 장을 볼 수 있는지가 바뀜 (덮거나 양피지를 띄우면 false). 상태가 메모라이즈 칸 줄에 넣음</summary>
        public event Action<bool> PagesOpenChanged
        {
            add => _book.PagesOpenChanged += value;
            remove => _book.PagesOpenChanged -= value;
        }

        /// <summary>손에 든 코덱스에서 오늘 기회가 없는데 메모라이즈 버튼을 누름. 상태가 토스트를 띄움</summary>
        public event Action MemorizeNoChance
        {
            add => _book.MemorizeNoChance += value;
            remove => _book.MemorizeNoChance -= value;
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

        #region Init - 코덱스·연구 캡슐과 화면 양피지, 주문을 누르면 마법 발동인지·메모라이즈를 켤 수 있는지 받고 손에 든 코덱스 표지를 채움
        /// <param name="codex">익힌 룬·등록한 마법을 맡는 코덱스 캡슐</param>
        /// <param name="research">가진 연구·공부를 맡는 연구 캡슐</param>
        /// <param name="pad">화면 양피지 (연습·따라 그리기)</param>
        /// <param name="playerName">표지에 쓸 플레이어 이름</param>
        /// <param name="runes">룬 전부 (표지·마법진 장식)</param>
        /// <param name="canCast">주문을 누르면 마법 발동인지 (전초기지 밖 true, 전초기지 false)</param>
        /// <param name="canMemorize">메모라이즈를 켤 수 있는지 묻는 함수 (오늘 기회가 있거나 바꾸는 중)</param>
        public void Init(CodexService codex, ResearchService research, SpellDrawController pad, string playerName, IReadOnlyList<RuneSO> runes, bool canCast, Func<bool> canMemorize)
        {
            _codex = codex ?? throw new ArgumentNullException(nameof(codex));
            _research = research ?? throw new ArgumentNullException(nameof(research));
            _pad = pad != null ? pad : throw new ArgumentNullException(nameof(pad));
            _canCast = canCast;
            _canMemorize = canMemorize ?? throw new ArgumentNullException(nameof(canMemorize));
            _book.ShowCover(playerName, runes);
        }
        #endregion

        #region SetHeld - 코덱스·지팡이를 들거나 손을 비움 (여관 방)
        /// <param name="on">들지</param>
        public void SetHeld(bool on) => _held.SetActive(on);
        #endregion

        #region SetCastLock - 현장 시전 잠금 (그리기: 이동·시점, 조준: 이동만, 갈무리: 이동·시점). 잠긴 동안 코덱스 입력을 막음. 덮었으면 그대로 플레이어에 넣고, 펼쳤으면 조준 중에만 커서를 잠그고 시점을 풂 (걷기는 코덱스 그리기까지 봄)
        /// <param name="move">이동 잠금</param>
        /// <param name="look">시점 잠금</param>
        public void SetCastLock(bool move, bool look)
        {
            _castMove = move;
            _castLook = look;
            _book.SetCastBlocked(move || look);
            if (!IsReading)
            {
                _player.MoveLocked = move;
                _player.LookLocked = look;
                return;
            }
            // 펼친 채 조준 중인지 (이동만 잠김)
            bool aiming = move && !look;
            Cursor.lockState = aiming ? CursorLockMode.Locked : CursorLockMode.None;
            _player.LookLocked = !aiming;
            _player.MoveLocked = move || _book.IsCasting;
        }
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

        #region Update - 왼손을 펼쳐 보는 자리나 들고 걷는 자리로 옮김 (게임 시간, 일시정지 중엔 멈춤). 펼쳐 보며 그리는 중·현장 시전 이동 잠금 중엔 걷기도 막음
        void Update()
        {
            if (IsReading) _player.MoveLocked = _book.IsCasting || _castMove;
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

        #region HandleCancel - Esc: 펼쳐 보는 중이면 화면 양피지에 그리던 것(연습·따라 그리기)을 갈무리 없이 취소하거나 코덱스를 덮음. 그랬으면 true (상태가 일시정지 메뉴를 안 엶)
        public bool HandleCancel()
        {
            if (!IsReading) return false;
            if (_book.IsCasting) _book.CancelCast();
            else Close();
            return true;
        }
        #endregion

        #region TryClose - 단축키 시전 전: 펼쳐 보는 중이면 덮음. 안 펼쳤거나 덮었으면 true, 그리는 중·장을 넘기는 중이라 못 덮으면 false
        public bool TryClose()
        {
            if (!IsReading) return true;
            if (_book.IsCasting) return false;
            Close();
            return !IsReading;
        }
        #endregion

        #region StartMemorize - 메모라이즈 (N, 오늘 기회가 있을 때 상태가 부름): 펼쳐 보는 중이면 그 코덱스에서 켜고 주문 연습 탭으로, 아니면 펼치며 켬
        public void StartMemorize()
        {
            if (IsReading) _book.StartMemorize();
            else Read(true);
        }
        #endregion

        #region StopMemorize - 메모라이즈를 끔 (N을 다시 누름)
        public void StopMemorize()
        {
            if (IsReading) _book.StopMemorize();
        }
        #endregion

        #region Read - 코덱스를 펼침: 커서를 풀고 바로 펼친 책으로 (메모라이즈면 켜고 주문 연습 탭). 손이 비었거나 덮는 중이거나 시전 중(걷기가 잠김)이면 무시
        /// <param name="memorize">메모라이즈를 켜고 펼칠지</param>
        void Read(bool memorize = false)
        {
            if (_codex == null || !_held.activeSelf || _book.IsOpen || _player.MoveLocked) return;
            SetReading(true);
            _book.Open(_codex, _research, _pad, Close, _canCast, _canMemorize);
            _book.Unfold(memorize);
        }
        #endregion

        #region Close - 코덱스를 덮고 조작을 바로 돌려줌 (책은 덮이면서 내려감. 펼쳐 보는 중이 아니거나 장을 넘기는 중·양피지를 닫기 전이면 무시). 코덱스 키·Esc·책의 일어나기, 현장 시전이 받아들여질 때 상태가 부름
        public void Close()
        {
            if (!IsReading || _book.IsBusy) return;
            _book.Close(null);
            SetReading(false);
        }
        #endregion

        #region SetReading - 펼쳐 보는 중인지 바꿈: 펼치면 커서를 풀고 시점·상호작용을 막고, 덮으면 되돌림 (현장 시전 잠금은 남김). 상태에 알림
        /// <param name="on">펼쳤는지</param>
        void SetReading(bool on)
        {
            IsReading = on;
            Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
            _player.LookLocked = on || _castLook;
            _player.MoveLocked = _castMove;
            _detector.enabled = !on && !_castLook;
            ReadingChanged?.Invoke(on);
        }
        #endregion
    }
}
