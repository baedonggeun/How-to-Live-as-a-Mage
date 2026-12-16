namespace Mage
{
    // 잠금: 지금 상태(그리기·조준·갈무리)로 이동·시점·상호작용 잠금을 정해 바뀐 것만 알림
    public sealed partial class FieldCastController
    {
        /// <summary>마지막으로 알린 이동 잠금</summary>
        bool _moveLocked;

        /// <summary>마지막으로 알린 시점 잠금</summary>
        bool _lookLocked;

        /// <summary>마지막으로 알린 상호작용 잠금</summary>
        bool _interactLocked;

        #region UnlockAll - 꺼질 때: 잠금 기억을 비우고 이동·시점 잠금만 풀라고 알림 (상호작용 감지기는 상태가 조작과 같이 끔: 여기서 켜면 꺼 둔 감지기가 다시 켜짐)
        void UnlockAll()
        {
            _moveLocked = false;
            _lookLocked = false;
            _interactLocked = false;
            ControlLockChanged?.Invoke(false, false);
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
    }
}
