using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    // 마나 회복 붙잡기: 시작·채우기·움직이거나 다른 입력이면 풀림·끝
    public sealed partial class FieldCastController
    {
        /// <summary>이동 입력이 이만큼 넘으면 움직인 것 (마나 회복이 풀림)</summary>
        const float MoveDeadZone = 0.1f;

        /// <summary>마나 회복 유지 글 키 ({0} 이름)</summary>
        const string ChannelKey = "field.channel";

        /// <summary>알림: 마나 회복으로 가득 참</summary>
        const string ManaFullKey = "field.note.mana_full";

        /// <summary>알림: 마나 회복이 풀림 ({0} 주문 이름)</summary>
        const string ChannelBrokenKey = "field.note.channel_broken";

        #region StartChannel - 마나 회복을 붙잡기 시작 (마나를 쓰지 않음): 유지 글
        void StartChannel()
        {
            _state = CastState.Channeling;
            ShowAimText(ChannelKey, null);
        }
        #endregion

        #region UpdateChannel - 마나 회복: 움직이거나 푸는 입력을 눌렀으면 풀고, 아니면 초당 위력만큼 채움. 가득 차면 끝 (알림)
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateChannel(float dt)
        {
            if (Broken())
            {
                BreakChannel();
                return;
            }
            _mana.Gain(_cast.Power * dt);
            if (!_mana.IsFull) return;
            StopChannel();
            Note(ManaFullKey);
        }
        #endregion

        #region Broken - 마나 회복이 풀릴 입력: 이동 입력이 있거나 푸는 입력을 이번 프레임에 누름 (시점 돌리기는 됨)
        bool Broken()
        {
            if (_moveAction != null && _moveAction.ReadValue<Vector2>().sqrMagnitude > MoveDeadZone * MoveDeadZone) return true;
            foreach (InputAction action in _breakActions)
                if (action.WasPressedThisFrame()) return true;
            return false;
        }
        #endregion

        #region BreakChannel - 마나 회복이 풀림 (움직임·입력·새 시전): 끝내고 알림
        void BreakChannel()
        {
            StopChannel();
            Note(ChannelBrokenKey, _cast.Name);
        }
        #endregion

        #region StopChannel - 마나 회복을 끝냄: 유지 글을 끔 (붙잡는 중이 아니면 무시)
        void StopChannel()
        {
            if (_state != CastState.Channeling) return;
            _state = CastState.Idle;
            _aimShownKey = null;
            _aimShownTarget = null;
            if (_hud != null) _hud.AimText.gameObject.SetActive(false);
        }
        #endregion
    }
}
