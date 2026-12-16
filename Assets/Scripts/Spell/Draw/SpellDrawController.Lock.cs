using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    // 갈무리·커서: 갈무리(룬 수 × 1초) 동안 막고 남은 시간 글, 그리는 동안 커서 잠그기·포인터 되돌리기
    public sealed partial class SpellDrawController
    {
        /// <summary>갈무리 중 글 키 ({0} 남은 초)</summary>
        const string RecoverKey = "cast.recover";

        /// <summary>갈무리 글에 마지막으로 넣은 남은 시간 (0.1초 단위, 바뀔 때만 글을 다시 씀)</summary>
        int _lockShown = -1;

        /// <summary>그리기를 시작하기 전 커서 잠금 상태</summary>
        CursorLockMode _prevCursor;

        /// <summary>그리는 동안 이 캔버스 포인터 입력(UI 클릭)을 꺼 뒀는지</summary>
        bool _raycasterOff;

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

        #region UpdateRestore - 커서를 푼 다음 프레임에 포인터를 그리기 시작할 때 자리로 되돌림 (그 사이 다시 잠겼으면 안 함)
        void UpdateRestore()
        {
            if (!_restorePending) return;
            _restorePending = false;
            if (_pointerBefore.HasValue && Mouse.current != null && Cursor.lockState != CursorLockMode.Locked)
                Mouse.current.WarpCursorPosition(_pointerBefore.Value);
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

        #region UnlockCursor - 커서·UI 클릭을 되돌림. 커서는 우리가 잠근 그대로일 때만 (그 사이 일시정지가 풀었으면 건드리지 않음). 그리기 전 포인터 자리로 되돌릴 차례를 받음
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

        #region ShowLockText - "갈무리 중 · N초" (0.1초가 바뀔 때만 다시 씀)
        void ShowLockText()
        {
            if (_view == null) return;
            // 보일 남은 시간 (0.1초 단위)
            int tenths = Mathf.CeilToInt(_lockLeft * 10f);
            if (tenths == _lockShown) return;
            _lockShown = tenths;
            SetText(_view.Result, RecoverKey, (tenths / 10f).ToString("F1", CultureInfo.InvariantCulture));
        }
        #endregion
    }
}
