namespace Mage
{
    // 코덱스 메모라이즈: N·버튼으로 켜고 끄기, 오늘 기회가 없으면 알림, 켰는지 바뀌면 알림
    public sealed partial class CodexController
    {
        /// <summary>마지막으로 알린 '메모라이즈를 켬'</summary>
        bool _memorizeShown;

        #region StartMemorize - 메모라이즈를 켜고 주문 연습 탭으로 (N. 덮여 있으면 펼침). 쓰는 중이 아니거나 연출·양피지 중이면 무시, 기회가 없으면 알림만
        public void StartMemorize()
        {
            if (!IsOpen || _busy || _drawing) return;
            if (!CanMemorize)
            {
                MemorizeNoChance?.Invoke();
                return;
            }
            SetMemorize(true);
            if (!_bookOpen) OpenBook(Tab.Practice);
            else if (_tab != Tab.Practice) ShowTab(Tab.Practice);
        }
        #endregion

        #region StopMemorize - 메모라이즈를 끔 (N을 다시 누름)
        public void StopMemorize()
        {
            if (IsOpen) SetMemorize(false);
        }
        #endregion

        #region OnMemorizePressed - 메모라이즈 버튼: 켜려는데 기회가 없으면 꺼 두고 알림, 아니면 켜거나 끔
        /// <param name="on">버튼을 켰는지</param>
        void OnMemorizePressed(bool on)
        {
            if (on && !CanMemorize)
            {
                _view.MemorizeButton.SetIsOnWithoutNotify(false);
                MemorizeNoChance?.Invoke();
                return;
            }
            SetMemorize(on);
        }
        #endregion

        #region SetMemorize - 메모라이즈를 켜거나 끄고 버튼을 맞춘 뒤 바뀌었으면 알림
        /// <param name="on">켤지</param>
        void SetMemorize(bool on)
        {
            _memorizing = on;
            _view.MemorizeButton.SetIsOnWithoutNotify(on);
            NotifyMemorizeMode();
        }
        #endregion

        #region NotifyMemorizeMode - 쓰는 동안 메모라이즈를 켰는지가 바뀌었으면 알림
        void NotifyMemorizeMode()
        {
            // 지금 메모라이즈를 켰는지
            bool on = IsMemorizing;
            if (on == _memorizeShown) return;
            _memorizeShown = on;
            MemorizeModeChanged?.Invoke(on);
        }
        #endregion
    }
}
