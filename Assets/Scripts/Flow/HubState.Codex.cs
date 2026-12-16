using UnityEngine.InputSystem;

namespace Mage
{
    // 책상·손에 든 코덱스: 책상에 앉기, 메모라이즈 키(N), 손에 든 코덱스를 펼친 동안 화면 글자 숨김 (연습 소리·메모라이즈 칸·토스트·다 배운 룬·마법 알림은 부모 PlayStateBase)
    public sealed partial class HubState
    {
        #region UseDesk - 책상에 앉음: 조작·화면 글자를 끄고 책상 캡슐이 커서를 풀고 머리를 옮긴 뒤 코덱스를 엶 (코덱스·연구 캡슐과 메모라이즈를 켤 수 있는지 묻는 함수를 넘김. 메모라이즈 칸 줄은 보임). 메모라이즈(N)로 앉으면 펼치며 켬
        /// <param name="memorize">메모라이즈를 켜고 펼칠지 (N)</param>
        void UseDesk(bool memorize = false)
        {
            if (_desk.IsActive) return;
            SetControl(false);
            _view.Hud.SetActive(false);
            _desk.Sit(_codex, _research, () => _memorize.CanEdit, memorize);
        }
        #endregion

        #region OnMemorizeModeKey - 메모라이즈 키(N): 책상이면 책상 코덱스에서 켜고 끔, 손에 든 코덱스에서 켰으면 끔. 켤 때 오늘 기회가 없으면 '기회 없음' 토스트만. 있으면 펼친 코덱스에서 켜거나, 방 안이면 책상에 앉아 펼치며, 방 밖이면 손에 든 코덱스를 펼치며 켬. 조작이 꺼졌으면(문·잠·첫 도착 연출) 무시 (대화·창이 떠 있으면 입력 묶음이 꺼져 안 들어옴)
        /// <param name="context">입력 정보 (안 씀)</param>
        protected override void OnMemorizeModeKey(InputAction.CallbackContext context)
        {
            if (_view == null || _desk == null) return;
            if (_desk.ToggleMemorize()) return;
            if (!_view.Hands.isActiveAndEnabled) return;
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
            if (_inRoom && !_view.Hands.IsReading) UseDesk(true);
            else _view.Hands.StartMemorize();
        }
        #endregion

        #region OnDeskLeft - 책상에서 일어나기 연출이 끝남 (책상 캡슐 알림): 메모라이즈 바꾸기 끝, 화면 글자·조작 켬
        void OnDeskLeft()
        {
            if (_view == null) return;
            _memorize.EndEditing();
            _view.Hud.SetActive(true);
            SetControl(true);
        }
        #endregion

        #region ApplyReading - 손에 든 코덱스를 펼치거나 덮음 (부모 OnReadingChanged가 부름, 화면 글자가 지워졌으면 안 부름): 펼친 동안 화면 글자를 숨김 (책상과 같게. 메모라이즈 칸 줄은 보임)
        /// <param name="reading">펼쳤는지</param>
        protected override void ApplyReading(bool reading) => _view.Hud.SetActive(!reading);
        #endregion
    }
}
