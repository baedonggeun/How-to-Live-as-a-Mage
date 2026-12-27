using System;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>침대·잠 하위 상태 (MonoBehaviour·FSM 노드 아님. HubState가 캡슐을 다 만든 뒤 만들고 이음): 전초기지 화면 참조(잠 연출·잠 깬 글)와 여관·시계·마나·남은 체력·메모라이즈·영입 캡슐, 주가 바뀌었으면 새 후보·게시판을 받는 함수를 받아 침대 대화(잘지 묻기, 거미굴에 묶인 용병이 있으면 못 버틴다는 줄, 방값 기간이 끝났으면 못 잔다는 줄)와 잠(덮이면 다음 날 아침·체력과 마나 가득·그날 메모라이즈 기회·잠 깬 글·묶인 용병을 잃음)을 맡음. 다른 곳에 영향 가는 결과(잠들기 시작함, 다음 날 아침이 됨, 다 걷힘)만 이벤트로 알림. 조작·화면 글자·설 자리·날짜 표시·목표는 HubState가 맞춤</summary>
    public sealed class SleepSubState
    {
        /// <summary>침대 이름 키 (지점 이름·말한 사람)</summary>
        const string BedKey = "hub.bed";

        /// <summary>침대: 잘지 묻는 줄 키 ({0} 방값 남은 날)</summary>
        const string BedLineKey = "hub.bed.line";

        /// <summary>침대: 거미굴에 묶인 용병이 있을 때 잘지 묻는 줄 키 ({0} 이름, {1} 방값 남은 날)</summary>
        const string BedLineTiedKey = "hub.bed.line_tied";

        /// <summary>용병을 잃었을 때 토스트 키 (FieldState와 같은 값. {0} 이름)</summary>
        const string MemberLostKey = "field.mercenary_lost";

        /// <summary>침대: 방값 기간이 끝나 못 잘 때 줄 키</summary>
        const string BedLockedKey = "hub.bed.locked";

        /// <summary>선택지: 자기 키</summary>
        const string ChoiceSleepKey = "hub.choice.sleep";

        /// <summary>선택지: 알았어 키 (HubState와 같은 값)</summary>
        const string ChoiceOkKey = "hub.choice.ok";

        /// <summary>선택지: 그만 (대화 끝) 키 (HubState와 같은 값)</summary>
        const string ChoiceByeKey = "hub.choice.bye";

        /// <summary>전초기지 문구 테이블 (HubState와 같은 값)</summary>
        static readonly TableReference Table = "Hub";

        /// <summary>숲 문구 테이블 (용병을 잃은 토스트)</summary>
        static readonly TableReference FieldTable = "Field";

        /// <summary>전초기지 화면 참조 (잠 연출·잠 깬 글. 씬이 내려가면 지워짐)</summary>
        readonly HubView _view;

        /// <summary>여관 캡슐 (방값 기간)</summary>
        readonly InnService _inn;

        /// <summary>판 시계 캡슐 (기지 쪽. 자면 다음 날 아침)</summary>
        readonly ClockService _clock;

        /// <summary>마나 캡슐</summary>
        readonly ManaService _mana;

        /// <summary>남은 체력 캡슐 (마법사·모험가)</summary>
        readonly HealthService _health;

        /// <summary>메모라이즈 캡슐</summary>
        readonly MemorizeService _memorize;

        /// <summary>용병 파티 캡슐 (거미굴에 묶인 용병)</summary>
        readonly RecruitService _recruit;

        /// <summary>주가 바뀌었으면 새 후보·게시판을 받는 함수 (받았으면 true)</summary>
        readonly Func<bool> _refreshWeek;

        /// <summary>자는 사이 잃은 용병 (다 걷힌 뒤 토스트)</summary>
        MercenaryEntry[] _lost = { };

        /// <summary>잠들기 시작함 (화면을 덮는 중). 전초기지 상태가 조작·화면 글자·메모라이즈 칸 줄을 끔</summary>
        public event Action Started;

        /// <summary>덮인 사이 다음 날 아침이 됨. 전초기지 상태가 침대 옆에 세우고 날짜 표시·목표를 맞춤</summary>
        public event Action Slept;

        /// <summary>잠 연출이 다 걷힘. 전초기지 상태가 조작·화면 글자·메모라이즈 칸 줄을 켬</summary>
        public event Action Woke;

        #region SleepSubState - 전초기지 화면 참조와 여관·시계·마나·남은 체력·메모라이즈·영입 캡슐, 새 후보·게시판을 받는 함수를 받음
        /// <param name="view">전초기지 화면 참조</param>
        /// <param name="inn">여관 캡슐</param>
        /// <param name="clock">판 시계 캡슐 (기지 쪽)</param>
        /// <param name="mana">마나 캡슐</param>
        /// <param name="health">남은 체력 캡슐</param>
        /// <param name="memorize">메모라이즈 캡슐</param>
        /// <param name="recruit">용병 파티 캡슐</param>
        /// <param name="refreshWeek">주가 바뀌었으면 새 후보·게시판을 받는 함수 (받았으면 true)</param>
        public SleepSubState(HubView view, InnService inn, ClockService clock, ManaService mana, HealthService health, MemorizeService memorize, RecruitService recruit, Func<bool> refreshWeek)
        {
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
            _inn = inn ?? throw new ArgumentNullException(nameof(inn));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _mana = mana ?? throw new ArgumentNullException(nameof(mana));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _memorize = memorize ?? throw new ArgumentNullException(nameof(memorize));
            _recruit = recruit ?? throw new ArgumentNullException(nameof(recruit));
            _refreshWeek = refreshWeek ?? throw new ArgumentNullException(nameof(refreshWeek));
        }
        #endregion

        #region Talk - F로 침대를 씀: 오늘 방값 기간이면 잘지 묻고 (방값 남은 날. 거미굴에 묶인 용병이 있으면 못 버틴다는 것도), 끝났으면 못 잔다는 줄
        public void Talk()
        {
            // 오늘 날짜
            int day = _clock.Day;
            if (!_inn.HasRoom(day))
            {
                UIManager.Instance.ShowDialogue(Table, BedKey, BedLockedKey, new[] { new DialogueChoiceEntry(Table, ChoiceOkKey, UIManager.Instance.HideDialogue) });
                return;
            }
            // 잘지 고르는 선택지
            var choices = new[]
            {
                new DialogueChoiceEntry(Table, ChoiceSleepKey, Sleep),
                new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue),
            };
            // 거미굴에 묶인 용병
            MercenaryEntry[] tied = _recruit.Tied;
            if (tied.Length == 0) UIManager.Instance.ShowDialogue(Table, BedKey, BedLineKey, choices, _inn.DaysLeft(day));
            else UIManager.Instance.ShowDialogue(Table, BedKey, BedLineTiedKey, choices, RecruitService.NamesOf(tied), _inn.DaysLeft(day));
        }
        #endregion

        #region Sleep - 자기: 대화를 닫고 잠 연출을 틀고 (덮이면 날짜를 넘김) 잠들기 시작했다고 알림. 이미 도는 중이면 무시
        public void Sleep()
        {
            UIManager.Instance.HideDialogue();
            if (_view.Sleep.Play(OnBlack, OnDone)) Started?.Invoke();
        }
        #endregion

        #region OnBlack - 잠 연출이 다 덮음: 시계 캡슐로 다음 날 아침, 체력(모험가도)과 마나 가득·그날 메모라이즈 기회, 거미굴에 묶인 용병을 잃음, 주가 바뀌었으면 새 후보·게시판, 잠 깬 글(날짜·주·새 주·그날로 방값이 끝났는지)을 맞추고 알림
        void OnBlack()
        {
            if (_view == null) return;
            // 자기 전에 방값 기간이었는지 (디버그로 침대 없이 자면 아닐 수 있음)
            bool hadRoom = _inn.HasRoom(_clock.Day);
            // 새 날짜
            int day = _clock.Sleep();
            _mana.Refill();
            _health.Refill();
            _memorize.GrantChance(day);
            _lost = _recruit.LoseTied();
            // 새 주가 와서 후보·게시판을 받았는지
            bool newWeek = _refreshWeek();
            SetArg(_view.SleepDay, day);
            SetArg(_view.SleepWeek, _clock.Week);
            _view.SleepNewWeek.SetActive(newWeek);
            _view.SleepRentEnded.SetActive(hadRoom && !_inn.HasRoom(day));
            Slept?.Invoke();
        }
        #endregion

        #region OnDone - 잠 연출이 다 걷힘: 알리고, 자는 사이 용병을 잃었으면 토스트 (씬이 내려갔으면 무시)
        void OnDone()
        {
            if (_view == null) return;
            Woke?.Invoke();
            if (_lost.Length > 0) UIManager.Instance.ShowToast(FieldTable, MemberLostKey, RecruitService.NamesOf(_lost));
        }
        #endregion

        #region SetArg - 잠 깬 글에 자리 값을 넣고 다시 읽음 (키는 씬에 넣어 둔 것)
        /// <param name="text">넣을 글자</param>
        /// <param name="arg">자리 값</param>
        static void SetArg(LocalizeStringEvent text, object arg)
        {
            text.StringReference.Arguments = new[] { arg };
            text.RefreshString();
        }
        #endregion
    }
}
