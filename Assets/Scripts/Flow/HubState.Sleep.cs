namespace Mage
{
    // 침대·잠: 잘지 묻기, 잠 연출 (덮이면 다음 날 아침·마나·메모라이즈 기회, 걷히면 조작)
    public sealed partial class HubState
    {
        /// <summary>침대 이름 키 (지점 이름·말한 사람)</summary>
        const string BedKey = "hub.bed";

        /// <summary>침대: 잘지 묻는 줄 키 ({0} 방값 남은 날)</summary>
        const string BedLineKey = "hub.bed.line";

        /// <summary>침대: 방값 기간이 끝나 못 잘 때 줄 키</summary>
        const string BedLockedKey = "hub.bed.locked";

        /// <summary>선택지: 자기 키</summary>
        const string ChoiceSleepKey = "hub.choice.sleep";

        /// <summary>자는 사이 목표가 바뀌었는지 (잠 연출이 다 걷힌 뒤 알림)</summary>
        bool _wakeObjectiveChanged;

        #region TalkBed - 침대: 오늘 방값 기간이면 잘지 묻고 (방값 남은 날), 끝났으면 못 잔다는 줄
        void TalkBed()
        {
            // 오늘 날짜
            int day = _clock.Day;
            if (!_inn.HasRoom(day))
            {
                LineOk(BedKey, BedLockedKey);
                return;
            }
            // 잘지 고르는 선택지
            var choices = new[]
            {
                new DialogueChoiceEntry(Table, ChoiceSleepKey, StartSleep),
                new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue),
            };
            UIManager.Instance.ShowDialogue(Table, BedKey, BedLineKey, choices, _inn.DaysLeft(day));
        }
        #endregion

        #region StartSleep - 자기: 대화를 닫고 잠 연출을 틀면(덮이면 날짜를 넘김, 걷히면 조작을 돌려줌) 조작·화면 글자·메모라이즈 칸 줄을 끔. 이미 도는 중이면 무시
        void StartSleep()
        {
            UIManager.Instance.HideDialogue();
            if (!_view.Sleep.Play(OnSleepBlack, OnSleepDone)) return;
            SetControl(false);
            _view.Hud.SetActive(false);
            _view.MemorizeBar.gameObject.SetActive(false);
        }
        #endregion

        #region OnSleepBlack - 잠 연출이 다 덮음: 시계 캡슐로 다음 날 아침, 마나 가득·그날 메모라이즈 기회, 주가 바뀌었으면 새 후보·게시판, 그날로 방값이 끝났는지, 침대 옆에 세우고 잠 깬 글(날짜·주·새 주·방값 끝)과 날짜 표시·목표를 맞춤
        void OnSleepBlack()
        {
            if (_view == null) return;
            // 자기 전에 방값 기간이었는지 (디버그로 침대 없이 자면 아닐 수 있음)
            bool hadRoom = _inn.HasRoom(_clock.Day);
            // 새 날짜
            int day = _clock.Sleep();
            _mana.Refill();
            _memorize.GrantChance(day);
            // 새 주가 와서 후보·게시판을 받았는지
            bool newWeek = RefreshWeek();
            PlacePlayer(_view.BedPoint);
            SetArgs(_view.SleepDay, day);
            SetArgs(_view.SleepWeek, _clock.Week);
            _view.SleepNewWeek.SetActive(newWeek);
            _view.SleepRentEnded.SetActive(hadRoom && !_inn.HasRoom(day));
            RefreshDate();
            _wakeObjectiveChanged = UpdateObjective(false);
        }
        #endregion

        #region OnSleepDone - 잠 연출이 다 걷힘: 화면 글자·메모라이즈 칸 줄·조작을 켜고, 자는 사이 목표가 바뀌었으면 알림
        void OnSleepDone()
        {
            if (_view == null) return;
            _view.Hud.SetActive(true);
            _view.MemorizeBar.gameObject.SetActive(true);
            SetControl(true);
            if (_wakeObjectiveChanged) NotifyObjective();
        }
        #endregion
    }
}
