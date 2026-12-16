using UnityEngine.InputSystem;

namespace Mage
{
    // 손에 든 코덱스: 메모라이즈 키(N), 펼친 동안 조준점 숨김 (연습 소리·메모라이즈 칸·토스트·다 배운 룬·마법 알림은 부모 PlayStateBase)
    public sealed partial class FieldState
    {
        #region OnMemorizeModeKey - 메모라이즈 키(N): 손에 든 코덱스에서 켰으면 끔. 켤 때 오늘 기회가 없으면 '기회 없음' 토스트만, 있으면 펼친 코덱스에서 켜거나 펼치며 켬. 죽어 가는 중·조작이 꺼졌거나 양피지·조준 중이면 무시
        /// <param name="context">입력 정보 (안 씀)</param>
        protected override void OnMemorizeModeKey(InputAction.CallbackContext context)
        {
            if (_view == null || _dying || !_view.Hands.isActiveAndEnabled || _view.Cast.IsBusy) return;
            if (_view.Hands.IsMemorizing)
            {
                _view.Hands.StopMemorize();
                return;
            }
            if (!_memorize.CanEdit)
            {
                OnMemorizeNoChance();
                return;
            }
            _view.Hands.StartMemorize();
        }
        #endregion

        #region ApplyReading - 손에 든 코덱스를 펼치거나 덮음 (부모 OnReadingChanged가 부름, HUD가 지워졌으면 안 부름): 펼친 동안 조준점을 숨김
        /// <param name="reading">펼쳤는지</param>
        protected override void ApplyReading(bool reading) => _view.Cast.SetReading(reading);
        #endregion
    }
}
