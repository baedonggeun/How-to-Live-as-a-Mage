using UnityEngine.InputSystem;

namespace Mage
{
    // 현장 시전: 시전 알림(받아들인 주문 소리·끝·조작과 상호작용 잠금·방호막)과 단축키·코덱스에서 누른 주문을 시전으로
    public sealed partial class FieldState
    {
        #region OnCastAccepted - 맞는 주문을 받아들임 (현장 시전 알림, 양피지를 완성한 뒤 조준·방호막 전): 그 주문의 성공 사운드를 2D로 냄 (소리를 안 넣었으면 조용히 넘어감), 주문 그리기 배움, 손에 든 코덱스를 덮음 (앞을 보고 조준하게. 조준을 취소한 갈무리도 덮인 채. 씬이 내려갔으면 덮기는 무시)
        /// <param name="cast">받아들여진 주문</param>
        void OnCastAccepted(FieldCastSpec cast)
        {
            // 소리를 낼 곳 (없으면 무음)
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.Play(cast.Sound);
            TutorialManager.Instance.MarkLearned(DrawTutorialId);
            if (_view != null) _view.Hands.Close();
        }
        #endregion

        #region OnCastEnded - 양피지·조준이 끝남 (현장 시전 알림): 메모라이즈 칸 테두리를 끔 (씬이 내려갔으면 무시)
        void OnCastEnded()
        {
            if (_view == null) return;
            _view.MemorizeBar.SetActive(-1);
        }
        #endregion

        #region OnMemorizeKey - 단축키(` 1~9 0): 그 칸에 주문이 있고 현장 시전이 받을 수 있으면 (펼친 코덱스는 덮고) HUD 양피지에 띄워 그리기 시작, 칸 테두리. 빈 칸·양피지·조준·갈무리 중·조작이 꺼졌거나 못 덮으면 무시 (마나 모자람·효과 없음은 현장 시전이 알림)
        /// <param name="context">입력 정보 (누른 키)</param>
        void OnMemorizeKey(InputAction.CallbackContext context)
        {
            if (_view == null || _dying) return;
            // 누른 칸 (바인딩 순서)
            int slot = context.action.GetBindingIndexForControl(context.control);
            if (!_memorize.TryGet(slot, out SpellSO spell, out RuneSO rune)) return;
            if (!_view.Cast.CanBegin(spell, rune) || !_view.Hands.TryClose()) return;
            if (_view.Cast.Begin(spell, rune)) _view.MemorizeBar.SetActive(slot);
        }
        #endregion

        #region OnCastControlLock - 현장 시전이 조작 잠금을 바꿈 (조준·갈무리): 손에 넣음 (손이 코덱스를 펼쳤는지에 맞춰 플레이어 이동·시점·커서를 맞춤. 씬이 내려갔으면 무시)
        /// <param name="move">이동 잠금</param>
        /// <param name="look">시점 잠금</param>
        void OnCastControlLock(bool move, bool look)
        {
            if (_view == null) return;
            _view.Hands.SetCastLock(move, look);
        }
        #endregion

        #region OnCastInteractLock - 현장 시전 그리기·조준·갈무리 동안 상호작용을 막음: 상호작용 감지기를 끄고 켬 (코덱스를 펼쳐 보는 중이면 꺼 둔 채. 씬이 내려갔으면 무시)
        /// <param name="locked">막을지</param>
        void OnCastInteractLock(bool locked)
        {
            if (_view == null) return;
            _view.Detector.enabled = !locked && !_view.Hands.IsReading;
        }
        #endregion

        #region OnCastShieldChanged - 방호막이 켜지거나 끝남 (현장 시전 알림): 마법사 몸이 받는 피해 배율에 넣음 (끝나면 1. 씬이 내려갔으면 무시)
        /// <param name="damageScale">받는 피해 배율</param>
        void OnCastShieldChanged(float damageScale)
        {
            if (_view == null) return;
            _view.PlayerUnit.DamageScale = damageScale;
        }
        #endregion

        #region OnMagicCast - 손에 든 코덱스에서 주문을 누름 (코덱스 알림): 현장 시전이 받을 수 있으면 코덱스를 덮고 HUD 양피지에 띄워 그리기 시작 (그 뒤는 단축키 시전과 같음). 마나 모자람·효과 없음이면 현장 시전 알림만 (코덱스는 펼친 채). 죽어 가는 중·씬이 내려갔으면 무시
        /// <param name="spell">누른 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">누른 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnMagicCast(SpellSO spell, RuneSO rune)
        {
            if (_view == null || _dying || !_view.Cast.CanBegin(spell, rune)) return;
            _view.Hands.Close();
            _view.Cast.Begin(spell, rune);
        }
        #endregion
    }
}
