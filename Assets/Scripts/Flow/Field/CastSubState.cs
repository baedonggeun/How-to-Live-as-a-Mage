using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    /// <summary>현장 시전 하위 상태 (MonoBehaviour·FSM 노드 아님. FieldState가 캡슐을 다 만든 뒤 만듦): 현장 시전·두 손·메모라이즈 칸 줄·지점 찾기·마법사 몸·플레이어 조작·메모라이즈 캡슐과 죽어 가는 중인지 묻는 함수를 받아, 시전 알림(받아들인 주문 소리·끝·조작과 상호작용 잠금·방호막·순간이동)을 손·칸 줄·감지기·몸·플레이어에 잇고 단축키·손에 든 코덱스에서 누른 주문을 시전으로 넘김. 마법사가 몬스터에게 잡히면 하던 시전을 취소하고 움직임과 상호작용을 막음. 알림 구독과 해제는 스스로 함 (시전·손 알림은 만들 때, 단축키는 조작을 시작할 때 ListenKey, 해제는 나갈 때 Unbind). 캡슐 만들기와 현장 시전을 켜고 끄는 건 FieldState가 함</summary>
    public sealed class CastSubState
    {
        /// <summary>단축키 입력 액션 경로 (전역 액션, ` 1~9 0. 칸 번호 = 바인딩 순서)</summary>
        const string MemorizeActionPath = "Player/Memorize";

        /// <summary>주문 그리기 튜토리얼 id (PlayStateBase와 같은 값)</summary>
        const string DrawTutorialId = "draw";

        /// <summary>현장 시전</summary>
        readonly FieldCastController _cast;

        /// <summary>두 손 (코덱스를 덮고 조작 잠금을 받음)</summary>
        readonly HandsController _hands;

        /// <summary>메모라이즈 칸 줄 (시전 중인 칸 테두리)</summary>
        readonly MemorizeBarController _memorizeBar;

        /// <summary>바라본 지점 찾기 (시전하는 동안 상호작용을 막음)</summary>
        readonly InteractDetector _detector;

        /// <summary>마법사 몸 (방호막이 받는 피해 배율을 바꿈, 몬스터에게 잡히고 풀려나는 것을 알림)</summary>
        readonly FieldUnitController _body;

        /// <summary>플레이어 조작 (순간이동하면 옮기고, 잡히면 그 자리를 따라다니게 함)</summary>
        readonly PlayerController _player;

        /// <summary>메모라이즈 캡슐 (단축키 칸에 든 주문)</summary>
        readonly MemorizeService _memorize;

        /// <summary>죽어서 마을로 가는 중인지 묻는 함수 (그동안 새 시전을 안 받음)</summary>
        readonly Func<bool> _isDying;

        /// <summary>단축키 입력 (ListenKey가 구독, Unbind가 해제)</summary>
        InputAction _memorizeKey;

        #region CastSubState - 현장 시전·손·칸 줄·지점 찾기·마법사 몸·플레이어 조작·메모라이즈 캡슐과 죽어 가는 중인지 묻는 함수를 받아 시전·손·잡힘 알림을 구독
        /// <param name="cast">현장 시전</param>
        /// <param name="hands">두 손 (왼손 코덱스)</param>
        /// <param name="memorizeBar">메모라이즈 칸 줄</param>
        /// <param name="detector">바라본 지점 찾기</param>
        /// <param name="body">마법사 몸</param>
        /// <param name="player">플레이어 조작</param>
        /// <param name="memorize">메모라이즈 캡슐</param>
        /// <param name="isDying">죽어서 마을로 가는 중인지 묻는 함수</param>
        public CastSubState(FieldCastController cast, HandsController hands, MemorizeBarController memorizeBar, InteractDetector detector, FieldUnitController body, PlayerController player, MemorizeService memorize, Func<bool> isDying)
        {
            _cast = cast != null ? cast : throw new ArgumentNullException(nameof(cast));
            _hands = hands != null ? hands : throw new ArgumentNullException(nameof(hands));
            _memorizeBar = memorizeBar != null ? memorizeBar : throw new ArgumentNullException(nameof(memorizeBar));
            _detector = detector != null ? detector : throw new ArgumentNullException(nameof(detector));
            _body = body != null ? body : throw new ArgumentNullException(nameof(body));
            _player = player != null ? player : throw new ArgumentNullException(nameof(player));
            _memorize = memorize ?? throw new ArgumentNullException(nameof(memorize));
            _isDying = isDying ?? throw new ArgumentNullException(nameof(isDying));
            _cast.CastAccepted += OnCastAccepted;
            _cast.CastEnded += OnCastEnded;
            _cast.ControlLockChanged += OnCastControlLock;
            _cast.InteractLockChanged += OnCastInteractLock;
            _cast.ShieldChanged += OnCastShieldChanged;
            _cast.Teleported += OnCastTeleported;
            _hands.MagicCast += OnMagicCast;
            _body.HeldChanged += OnHeldChanged;
        }
        #endregion

        #region ListenKey - 단축키(` 1~9 0) 구독 (FieldState가 조작을 시작할 때 부름. 로딩창을 넘길 때 누른 키는 구독 전이라 안 들어감). 액션이 없으면 에러 로그
        public void ListenKey()
        {
            _memorizeKey = InputSystem.actions.FindAction(MemorizeActionPath);
            if (_memorizeKey != null) _memorizeKey.performed += OnMemorizeKey;
            else Debug.LogError($"[Field] {MemorizeActionPath} 액션 없음. 단축키 시전을 못 함");
        }
        #endregion

        #region Unbind - 시전·손·잡힘 알림과 단축키 구독 해제 (FieldState가 Exit에서 조작을 끈 뒤 부름: 시전을 끌 때 나오는 잠금 풀기·끝 알림까지 받음)
        public void Unbind()
        {
            _cast.CastAccepted -= OnCastAccepted;
            _cast.CastEnded -= OnCastEnded;
            _cast.ControlLockChanged -= OnCastControlLock;
            _cast.InteractLockChanged -= OnCastInteractLock;
            _cast.ShieldChanged -= OnCastShieldChanged;
            _cast.Teleported -= OnCastTeleported;
            _hands.MagicCast -= OnMagicCast;
            _body.HeldChanged -= OnHeldChanged;
            if (_memorizeKey != null) _memorizeKey.performed -= OnMemorizeKey;
            _memorizeKey = null;
        }
        #endregion

        #region OnCastAccepted - 맞는 주문을 받아들임 (현장 시전 알림, 양피지를 완성한 뒤 조준·방호막 전): 그 주문의 성공 사운드를 2D로 냄 (소리를 안 넣었으면 조용히 넘어감), 주문 그리기 배움, 손에 든 코덱스를 덮음 (앞을 보고 조준하게. 조준을 취소한 갈무리도 덮인 채. 씬이 내려갔으면 덮기는 무시)
        /// <param name="cast">받아들여진 주문</param>
        void OnCastAccepted(FieldCastSpec cast)
        {
            // 소리를 낼 곳 (없으면 무음)
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.Play(cast.Sound);
            TutorialManager.Instance.MarkLearned(DrawTutorialId);
            if (_hands != null) _hands.Close();
        }
        #endregion

        #region OnCastEnded - 양피지·조준이 끝남 (현장 시전 알림): 메모라이즈 칸 테두리를 끔 (씬이 내려갔으면 무시)
        void OnCastEnded()
        {
            if (_memorizeBar == null) return;
            _memorizeBar.SetActive(-1);
        }
        #endregion

        #region OnMemorizeKey - 단축키(` 1~9 0): 그 칸에 주문이 있고 현장 시전이 받을 수 있으면 (펼친 코덱스는 덮고) HUD 양피지에 띄워 그리기 시작, 칸 테두리. 빈 칸·양피지·조준·갈무리 중·조작이 꺼졌거나 못 덮으면 무시 (마나 모자람·효과 없음은 현장 시전이 알림)
        /// <param name="context">입력 정보 (누른 키)</param>
        void OnMemorizeKey(InputAction.CallbackContext context)
        {
            if (_cast == null || _isDying()) return;
            // 누른 칸 (바인딩 순서)
            int slot = context.action.GetBindingIndexForControl(context.control);
            if (!_memorize.TryGet(slot, out SpellSO spell, out RuneSO rune)) return;
            if (!_cast.CanBegin(spell, rune) || !_hands.TryClose()) return;
            if (_cast.Begin(spell, rune)) _memorizeBar.SetActive(slot);
        }
        #endregion

        #region OnCastControlLock - 현장 시전이 조작 잠금을 바꿈 (조준·갈무리): 손에 넣음 (손이 코덱스를 펼쳤는지에 맞춰 플레이어 이동·시점·커서를 맞춤. 씬이 내려갔으면 무시)
        /// <param name="move">이동 잠금</param>
        /// <param name="look">시점 잠금</param>
        void OnCastControlLock(bool move, bool look)
        {
            if (_hands == null) return;
            _hands.SetCastLock(move, look);
        }
        #endregion

        #region OnCastInteractLock - 현장 시전 그리기·조준·갈무리 동안 상호작용을 막음: 상호작용 감지기를 끄고 켬 (코덱스를 펼쳐 보는 중이면 꺼 둔 채. 씬이 내려갔으면 무시)
        /// <param name="locked">막을지</param>
        void OnCastInteractLock(bool locked)
        {
            if (_detector == null) return;
            _detector.enabled = !locked && !_hands.IsReading;
        }
        #endregion

        #region OnCastShieldChanged - 방호막이 켜지거나 끝남 (현장 시전 알림): 마법사 몸이 받는 피해 배율에 넣음 (끝나면 1. 씬이 내려갔으면 무시)
        /// <param name="damageScale">받는 피해 배율</param>
        void OnCastShieldChanged(float damageScale)
        {
            if (_body == null) return;
            _body.DamageScale = damageScale;
        }
        #endregion

        #region OnCastTeleported - 순간이동 주문을 냄 (현장 시전 알림): 플레이어를 그 자리로 옮기고, 잡혀 있었으면 빠져나옴 (거미줄에 감겼으면 감긴 채로. 씬이 내려갔으면 무시)
        /// <param name="position">옮겨 갈 땅 자리</param>
        void OnCastTeleported(Vector3 position)
        {
            if (_player == null) return;
            _player.MoveTo(position);
            _body.Free(position);
        }
        #endregion

        #region OnHeldChanged - 마법사가 몬스터에게 잡히거나 풀려남 (몸 알림): 잡히면 하던 시전을 취소하고 그 몬스터를 따라다니며 상호작용을 못 하게, 풀려나면 되돌림 (단축키·코덱스·시점은 잡힌 동안에도 됨. 씬이 내려갔으면 무시)
        /// <param name="body">마법사 몸</param>
        void OnHeldChanged(FieldUnitController body)
        {
            if (_player == null || _cast == null || _detector == null) return;
            if (body.IsHeld) _cast.Cancel();
            _player.Ride(body.Seat);
            _detector.Blocked = body.IsHeld;
        }
        #endregion

        #region OnMagicCast - 손에 든 코덱스에서 주문을 누름 (코덱스 알림): 현장 시전이 받을 수 있으면 코덱스를 덮고 HUD 양피지에 띄워 그리기 시작 (그 뒤는 단축키 시전과 같음). 마나 모자람·효과 없음이면 현장 시전 알림만 (코덱스는 펼친 채). 죽어 가는 중·씬이 내려갔으면 무시
        /// <param name="spell">누른 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">누른 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnMagicCast(SpellSO spell, RuneSO rune)
        {
            if (_cast == null || _isDying() || !_cast.CanBegin(spell, rune)) return;
            _hands.Close();
            _cast.Begin(spell, rune);
        }
        #endregion
    }
}
