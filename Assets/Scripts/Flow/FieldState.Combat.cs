using System.Collections;
using UnityEngine;

namespace Mage
{
    // 전투·죽음: 전투 중 안내 숨김·첫 전투 설명창, 용병을 잃음, 죽으면 금화를 떨구고 용병 도망을 돌린 뒤 전초기지로
    public sealed partial class FieldState
    {
        /// <summary>전투 설명창 튜토리얼 id (첫 전투에 한 번)</summary>
        const string CombatTutorialId = "combat";

        /// <summary>죽은 뒤 도망 시뮬 게임 속도 (임시)</summary>
        const float DeathGameSpeed = 6f;

        /// <summary>죽은 뒤 도망 시뮬 최대 게임 시간 (초, 임시)</summary>
        const float DeathMaxSeconds = 40f;

        /// <summary>동료를 잃었을 때 토스트 키 ({0} 이름)</summary>
        const string MercenaryLostKey = "field.mercenary_lost";

        #region OnCombatChanged - 전투 상황이면 12시 안내를 숨기고 (이 PC가 처음이면) 게임을 멈추고 설명창. 끝나면 안내를 다시 보임
        /// <param name="inCombat">전투 상황인지</param>
        void OnCombatChanged(bool inCombat)
        {
            TutorialManager.Instance.SetSuppressed(inCombat);
            if (inCombat) TryShowCombatTutorial();
        }
        #endregion

        #region TryShowCombatTutorial - 이 PC가 아직 안 본 전투 설명창이면 게임을 멈추고 띄움 (닫으면 배움). 죽어서 가는 중엔 안 띄움
        void TryShowCombatTutorial()
        {
            if (_dying || TutorialManager.Instance.IsLearned(CombatTutorialId)) return;
            // 전투 설명창 튜토리얼
            TutorialSO tutorial = DataManager.Instance.FindTutorial(CombatTutorialId);
            if (tutorial == null)
            {
                Debug.LogWarning($"[Field] 모르는 튜토리얼 id: {CombatTutorialId}");
                return;
            }
            UIManager.Instance.ShowTutorialWindow(tutorial, () => TutorialManager.Instance.MarkLearned(CombatTutorialId));
        }
        #endregion

        #region OnMercenaryLost - 용병을 잃음 (파티에서는 용병 캡슐이 뺌): 토스트
        /// <param name="entry">잃은 용병</param>
        void OnMercenaryLost(MercenaryEntry entry) => UIManager.Instance.ShowToast(Table, MercenaryLostKey, entry.Name.GetLocalizedString());
        #endregion

        #region OnPlayerDied - 한 번만: 조작 끔, 금화를 떨굼, 안내 정리, 덮개를 덮고 도망 시뮬 시작
        /// <param name="unit">죽은 몸 (마법사)</param>
        void OnPlayerDied(FieldUnitController unit)
        {
            if (_dying) return;
            _dying = true;
            SetControl(false);
            DropGold(Game.Run);
            TutorialManager.Instance.Clear();
            TransitionManager.Instance.ShowCover();
            _death = Game.StartCoroutine(DeathRoutine());
        }
        #endregion

        #region DropGold - 들고 있던 금화를 죽은 자리에 떨굼 (금화 캡슐이 앞 금화를 지우고 다음 진입 때 놓음. 없으면 떨어진 것 없음)
        /// <param name="run">이번 판 데이터</param>
        void DropGold(RunEntry run)
        {
            _loot.DropOnDeath(_view.Player.transform.position, run.Gold);
            run.Gold = 0;
        }
        #endregion

        #region DeathRoutine - 게임 속도를 올리고 살아 있는 용병을 숲 입구로 도망치게 해 돌림 (용병 캡슐이 무사·죽음을 정함). 다 정해지거나 40초가 지나면 속도를 되돌리고 죽어서 깨어남으로 전초기지로
        IEnumerator DeathRoutine()
        {
            _party.StartFlee(_view.ExitPoint);
            // 지난 게임 시간 (초)
            float elapsed = 0f;
            Game.SetGameSpeed(DeathGameSpeed);
            while (elapsed < DeathMaxSeconds)
            {
                yield return null;
                // 이번 프레임 게임 시간 (초)
                float dt = Time.deltaTime;
                elapsed += dt;
                if (!_party.UpdateFlee(dt)) break;
            }
            Game.SetGameSpeed(1f);
            _death = null;
            _worldSubState.MarkLeaving();
            Game.ChangeState(new HubState(HubArrival.FromDeath));
        }
        #endregion
    }
}
