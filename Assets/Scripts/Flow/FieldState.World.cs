using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 숲 세계: 리셋 연출 끝·차원문 발견·던전 보스 쓰러짐 알림, 정문 귀환, 숲을 나갈 때 기록 (리셋·던전·의뢰·횃불)
    public sealed partial class FieldState
    {
        /// <summary>차원문 발견을 확인하는 간격 (초, 게임 시간이라 일시정지·로딩창엔 멈춤)</summary>
        const float PortalCheckSeconds = 0.5f;

        /// <summary>차원문을 발견했을 때 토스트 키 ({0} 지역 번호)</summary>
        const string PortalFoundKey = "field.portal_found";

        /// <summary>던전 보스를 쓰러뜨렸을 때 토스트 키</summary>
        const string DungeonClearedKey = "field.dungeon_cleared";

        #region OnResetFinished - 리셋 연출이 끝나 시체가 일어남: 살아난 적을 숲 적 캡슐에 다시 넘기고(의뢰 캡슐이 소탕 대상이면 다시 셈), 남은 대상이 없으면 목표를 끝냄, HUD를 켜고 조작 시작
        /// <param name="revived">살아난 적</param>
        void OnResetFinished(IReadOnlyList<EnemyController> revived)
        {
            if (_view == null) return;
            _forest.Adopt(revived);
            _quest.SettleIfEmpty();
            if (UpdateObjective(false)) _objectiveChanged = true;
            _view.HudCanvas.enabled = true;
            StartControl();
        }
        #endregion

        #region PortalCheckRoutine - 0.5초(게임 시간)마다 마법사 자리로 차원문 발견을 확인 (Exit에서 멈춤, 씬이 내려가면 끝)
        IEnumerator PortalCheckRoutine()
        {
            // 확인 간격
            var wait = new WaitForSeconds(PortalCheckSeconds);
            while (_view != null)
            {
                yield return wait;
                if (_view == null) yield break;
                _portals.Check(_view.Player.transform.position);
            }
        }
        #endregion

        #region OnPortalFound - 차원문을 발견함 (차원문 캡슐이 자리를 남김): 토스트
        /// <param name="region">발견한 차원문 지역 번호</param>
        void OnPortalFound(int region) => UIManager.Instance.ShowToast(Table, PortalFoundKey, region);
        #endregion

        #region OnDungeonCleared - 던전 보스가 쓰러짐: 토스트
        void OnDungeonCleared() => UIManager.Instance.ShowToast(Table, DungeonClearedKey);
        #endregion

        #region OnReturned - 정문에서 귀환함 (상호작용 하위 상태 알림): 나갈 때 기록을 남기고 전초기지로 (정문 밖에서 시작)
        void OnReturned()
        {
            MarkLeaving();
            Game.ChangeState(new HubState(HubArrival.FromField));
        }
        #endregion

        #region MarkLeaving - 숲을 나갈 때(입구 귀환·죽음): 리셋 캡슐에 숲 적 자리 대비 쓰러뜨린 수를 넘기고(70% 이상이면 다음에 리셋), 던전 캡슐에 알림(클리어했으면 새 던전·보관 금화는 사라짐), 의뢰 캡슐에 하나도 안 남은 몬스터를 넘김(다음에 리셋될 차례면 없음. 게시판이 그 의뢰를 안 붙임), 용병이 들고 있던 횃불은 가진 횃불로 돌아감(바닥에 두고 나간 것은 잃음)
        void MarkLeaving()
        {
            _reset.MarkLeaving(_forest.DeadCount, _forest.Total);
            _dungeon.MarkLeaving();
            _quest.SetWiped(_reset.IsPending ? null : _forest.WipedOut());
            foreach (TorchView torch in _party.ReleaseTorches()) _torch.Return(torch);
        }
        #endregion
    }
}
