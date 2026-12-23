using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>숲 세계 하위 상태 (MonoBehaviour·FSM 노드 아님. FieldState가 캡슐을 다 만든 뒤 만들고 이음): 마법사와 숲 적·의뢰·용병·던전·숲 리셋·차원문·횃불·밟은 땅 캡슐을 받아, 리셋으로 살아난 적을 숲 적·의뢰 캡슐에 다시 넘기고, 0.5초마다 차원문 발견을 확인하고, 0.25초마다 밟은 땅을 보고 (물·용암에 빠지면 서 있던 땅으로), 높은 데서 떨어지면 다치게 하고, 숲을 나갈 때 기록을 남김. 차원문 발견·던전 클리어 토스트는 여기서 끝내고, 다른 곳에 영향 가는 결과(살아난 적을 다 넘김)만 이벤트로 알림. 알림 구독과 해제는 스스로 함 (조작을 시작할 때 Listen, 나갈 때 Unbind). 캡슐 만들기, 리셋 연출 시작, 씬 바꾸기는 FieldState가 함</summary>
    public sealed class WorldSubState
    {
        /// <summary>차원문 발견을 확인하는 간격 (초, 게임 시간이라 일시정지·로딩창엔 멈춤)</summary>
        const float PortalCheckSeconds = 0.5f;

        /// <summary>차원문을 발견했을 때 토스트 키 ({0} 지역 번호)</summary>
        const string PortalFoundKey = "field.portal_found";

        /// <summary>던전 보스를 쓰러뜨렸을 때 토스트 키</summary>
        const string DungeonClearedKey = "field.dungeon_cleared";

        /// <summary>숲 문구 테이블 (FieldState와 같은 값)</summary>
        static readonly TableReference Table = "Field";

        /// <summary>게임 전역 (차원문 발견 확인 코루틴을 돌림. 상태의 Game과 같은 것)</summary>
        static GameManager Game => GameManager.Instance;

        /// <summary>마법사 조작 (자리, 떨어진 높이 알림, 서 있던 땅으로 옮기기. 씬이 내려가면 지워짐)</summary>
        readonly PlayerController _player;

        /// <summary>마법사 몸 (떨어져 다침)</summary>
        readonly FieldUnitController _body;

        /// <summary>숲 적 캡슐</summary>
        readonly ForestEnemyService _forest;

        /// <summary>의뢰 캡슐 (숲 쪽)</summary>
        readonly FieldQuestService _quest;

        /// <summary>용병 파티 캡슐 (숲 쪽. 나갈 때 들고 있던 횃불을 거둠)</summary>
        readonly FieldPartyService _party;

        /// <summary>고블린 던전 캡슐</summary>
        readonly DungeonService _dungeon;

        /// <summary>숲 리셋 캡슐</summary>
        readonly ForestResetService _reset;

        /// <summary>차원문 캡슐</summary>
        readonly PortalService _portals;

        /// <summary>횃불 캡슐</summary>
        readonly TorchHandler _torch;

        /// <summary>밟은 땅 캡슐</summary>
        readonly GroundService _ground;

        /// <summary>차원문 발견 확인 코루틴 (GameManager가 돌림. 없으면 null)</summary>
        Coroutine _portalCheck;

        /// <summary>밟은 땅 확인 코루틴 (GameManager가 돌림. 없으면 null)</summary>
        Coroutine _groundCheck;

        /// <summary>리셋 연출이 끝나 살아난 적을 다 넘김 (숲 상태가 목표를 맞추고 HUD를 켜고 조작을 시작)</summary>
        public event Action ResetFinished;

        #region WorldSubState - 마법사와 숲 적·의뢰·용병·던전·숲 리셋·차원문·횃불·밟은 땅 캡슐을 받음
        /// <param name="player">마법사 조작</param>
        /// <param name="body">마법사 몸</param>
        /// <param name="forest">숲 적 캡슐</param>
        /// <param name="quest">의뢰 캡슐 (숲 쪽)</param>
        /// <param name="party">용병 파티 캡슐 (숲 쪽)</param>
        /// <param name="dungeon">고블린 던전 캡슐</param>
        /// <param name="reset">숲 리셋 캡슐</param>
        /// <param name="portals">차원문 캡슐</param>
        /// <param name="torch">횃불 캡슐</param>
        /// <param name="ground">밟은 땅 캡슐</param>
        public WorldSubState(PlayerController player, FieldUnitController body, ForestEnemyService forest, FieldQuestService quest, FieldPartyService party, DungeonService dungeon, ForestResetService reset, PortalService portals, TorchHandler torch, GroundService ground)
        {
            _player = player != null ? player : throw new ArgumentNullException(nameof(player));
            _body = body != null ? body : throw new ArgumentNullException(nameof(body));
            _forest = forest ?? throw new ArgumentNullException(nameof(forest));
            _quest = quest ?? throw new ArgumentNullException(nameof(quest));
            _party = party ?? throw new ArgumentNullException(nameof(party));
            _dungeon = dungeon ?? throw new ArgumentNullException(nameof(dungeon));
            _reset = reset ?? throw new ArgumentNullException(nameof(reset));
            _portals = portals ?? throw new ArgumentNullException(nameof(portals));
            _torch = torch ?? throw new ArgumentNullException(nameof(torch));
            _ground = ground ?? throw new ArgumentNullException(nameof(ground));
        }
        #endregion

        #region Listen - 리셋 끝·차원문 발견·던전 클리어·떨어짐·물에 빠짐 알림 구독, 차원문 발견과 밟은 땅 확인 시작 (FieldState가 조작을 시작할 때, 리셋 연출을 틀기 전에 부름. 다 그 뒤에만 나오는 알림이라 놓치는 게 없음)
        public void Listen()
        {
            _reset.Finished += OnResetFinished;
            _portals.Found += OnPortalFound;
            _dungeon.Cleared += OnDungeonCleared;
            _player.Landed += OnLanded;
            _ground.Sank += OnSank;
            _portalCheck = Game.StartCoroutine(PortalCheckRoutine());
            _groundCheck = Game.StartCoroutine(GroundCheckRoutine());
        }
        #endregion

        #region Unbind - 차원문 발견과 밟은 땅 확인을 멈추고 리셋 끝·차원문 발견·던전 클리어·떨어짐·물에 빠짐 알림 구독 해제 (FieldState가 Exit에서 부름)
        public void Unbind()
        {
            if (_portalCheck != null)
            {
                Game.StopCoroutine(_portalCheck);
                _portalCheck = null;
            }
            if (_groundCheck != null)
            {
                Game.StopCoroutine(_groundCheck);
                _groundCheck = null;
            }
            _reset.Finished -= OnResetFinished;
            _portals.Found -= OnPortalFound;
            _dungeon.Cleared -= OnDungeonCleared;
            if (_player != null) _player.Landed -= OnLanded;
            _ground.Sank -= OnSank;
        }
        #endregion

        #region MarkLeaving - 숲을 나갈 때(입구 귀환·죽음. FieldState가 씬을 바꾸기 전에 부름): 리셋 캡슐에 숲 적 자리 대비 쓰러뜨린 수를 넘기고(70% 이상이면 다음에 리셋), 던전 캡슐에 알림(클리어했으면 새 던전·보관 금화는 사라짐), 의뢰 캡슐에 하나도 안 남은 몬스터를 넘김(다음에 리셋될 차례면 없음. 게시판이 그 의뢰를 안 붙임), 용병이 들고 있던 횃불은 가진 횃불로 돌아감(바닥에 두고 나간 것은 잃음)
        public void MarkLeaving()
        {
            _reset.MarkLeaving(_forest.DeadCount, _forest.Total);
            _dungeon.MarkLeaving();
            _quest.SetWiped(_reset.IsPending ? null : _forest.WipedOut());
            foreach (TorchView torch in _party.ReleaseTorches()) _torch.Return(torch);
        }
        #endregion

        #region OnResetFinished - 리셋 연출이 끝나 시체가 일어남 (숲 리셋 캡슐 알림): 살아난 적을 숲 적 캡슐에 다시 넘기고(의뢰 캡슐이 소탕 대상이면 다시 셈), 남은 대상이 없으면 목표를 끝낸 뒤 알림 (씬이 내려갔으면 무시)
        /// <param name="revived">살아난 적</param>
        void OnResetFinished(IReadOnlyList<EnemyController> revived)
        {
            if (_player == null) return;
            _forest.Adopt(revived);
            _quest.SettleIfEmpty();
            ResetFinished?.Invoke();
        }
        #endregion

        #region PortalCheckRoutine - 0.5초(게임 시간)마다 마법사 자리로 차원문 발견을 확인 (Unbind에서 멈춤, 씬이 내려가면 끝)
        IEnumerator PortalCheckRoutine()
        {
            // 확인 간격
            var wait = new WaitForSeconds(PortalCheckSeconds);
            while (_player != null)
            {
                yield return wait;
                if (_player == null) yield break;
                _portals.Check(_player.transform.position);
            }
        }
        #endregion

        #region GroundCheckRoutine - 0.25초(게임 시간)마다 파티가 밟은 땅을 봄 (Unbind에서 멈춤, 씬이 내려가면 끝)
        IEnumerator GroundCheckRoutine()
        {
            // 확인 간격
            var wait = new WaitForSeconds(GroundService.CheckSeconds);
            while (_player != null)
            {
                yield return wait;
                if (_player == null) yield break;
                _ground.Check();
            }
        }
        #endregion

        #region OnLanded - 마법사가 땅에 닿음 (조작 알림): 5m 넘게 떨어졌으면 높이만큼 다침 (깊은 물이면 안 다침)
        /// <param name="height">몇 m에서 떨어진 것과 같은지</param>
        void OnLanded(float height)
        {
            if (!_ground.IsWater(_player.transform.position)) _body.TakeDamage(FallCalculator.DamageRatio(height) * _body.MaxHp, null);
        }
        #endregion

        #region OnSank - 마법사가 깊은 물이나 용암에 들어감 (밟은 땅 캡슐 알림): 마지막으로 서 있던 땅으로
        /// <param name="back">돌아갈 땅</param>
        void OnSank(Vector3 back) => _player.MoveTo(back);
        #endregion

        #region OnPortalFound - 차원문을 발견함 (차원문 캡슐이 자리를 남김): 토스트
        /// <param name="region">발견한 차원문 지역 번호</param>
        void OnPortalFound(int region) => UIManager.Instance.ShowToast(Table, PortalFoundKey, region);
        #endregion

        #region OnDungeonCleared - 던전 보스가 쓰러짐: 토스트
        void OnDungeonCleared() => UIManager.Instance.ShowToast(Table, DungeonClearedKey);
        #endregion
    }
}
