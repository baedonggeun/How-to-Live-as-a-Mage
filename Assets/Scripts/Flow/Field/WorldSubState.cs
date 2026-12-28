using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>바깥 세계 하위 상태 (MonoBehaviour·FSM 노드 아님. FieldState가 캡슐을 다 만든 뒤 만들고 이음): 마법사와 시계·생태계·무리·무리의 건물·거미굴·드라이어드 숲·의뢰·용병·던전·차원문·횃불·밟은 땅·남은 체력 캡슐을 받아, 매 프레임 가까운 무리를 나타내고 먼 무리를 치우고, 무리의 건물과 거미줄을 지금 모습에 맞추고, 하루가 지난 숲의 나무를 다시 세우고, 마법사가 낮은 턱을 뛰어내렸는지 보고 (용병이 따라 뛰어내림), 하나나 우두머리가 쓰러지거나 다른 종에게 잡히면 그 자리에 사는 수를 줄이고 의뢰를 보고, 하루가 지나면 생태계를 세고, 던전을 깨면 정문 동굴을 비우고, 0.5초마다 차원문 발견을 확인하고, 0.25초마다 밟은 땅을 보고 (물·용암에 빠지면 서 있던 땅으로), 높은 데서 떨어지면 다치게 하고, 현장을 나갈 때 기록을 남김. 차원문 발견·던전 클리어 토스트는 여기서 끝냄. 알림 구독과 해제는 스스로 함 (조작을 시작할 때 Listen, 나갈 때 Unbind). 캡슐 만들기와 씬 바꾸기는 FieldState가 함</summary>
    public sealed class WorldSubState
    {
        /// <summary>차원문 발견을 확인하는 간격 (초, 게임 시간이라 일시정지·로딩창엔 멈춤)</summary>
        const float PortalCheckSeconds = 0.5f;

        /// <summary>차원문을 발견했을 때 토스트 키 ({0} 지역 번호)</summary>
        const string PortalFoundKey = "field.portal_found";

        /// <summary>던전 보스를 쓰러뜨렸을 때 토스트 키</summary>
        const string DungeonClearedKey = "field.dungeon_cleared";

        /// <summary>정문 동굴의 자리 id (던전 입구가 있는 고블린 동굴. 던전을 깨면 빔)</summary>
        const string GateCaveId = "lair_003";

        /// <summary>숲 문구 테이블 (FieldState와 같은 값)</summary>
        static readonly TableReference Table = "Field";

        /// <summary>게임 전역 (차원문 발견 확인 코루틴을 돌림. 상태의 Game과 같은 것)</summary>
        static GameManager Game => GameManager.Instance;

        /// <summary>마법사 조작 (자리, 떨어진 높이 알림, 서 있던 땅으로 옮기기. 씬이 내려가면 지워짐)</summary>
        readonly PlayerController _player;

        /// <summary>마법사 몸 (떨어져 다침)</summary>
        readonly FieldUnitController _body;

        /// <summary>시계 (하루가 지남 알림)</summary>
        readonly FieldClockController _clock;

        /// <summary>생태계 캡슐</summary>
        readonly EcosystemService _ecosystem;

        /// <summary>전초기지 밖 무리 캡슐</summary>
        readonly HerdService _herds;

        /// <summary>무리의 건물 캡슐</summary>
        readonly CampService _camps;

        /// <summary>거미굴 캡슐 (거미줄)</summary>
        readonly DenService _dens;

        /// <summary>드라이어드 숲 캡슐 (거미굴 둘레의 나무도)</summary>
        readonly GroveService _groves;

        /// <summary>의뢰 캡슐 (숲 쪽)</summary>
        readonly FieldQuestService _quest;

        /// <summary>용병 파티 캡슐 (숲 쪽. 마법사가 뛰어내린 턱을 따라 뛰어내림, 나갈 때 들고 있던 횃불을 거둠)</summary>
        readonly FieldPartyService _party;

        /// <summary>고블린 던전 캡슐</summary>
        readonly DungeonService _dungeon;

        /// <summary>차원문 캡슐</summary>
        readonly PortalService _portals;

        /// <summary>횃불 캡슐</summary>
        readonly TorchHandler _torch;

        /// <summary>밟은 땅 캡슐</summary>
        readonly GroundService _ground;

        /// <summary>남은 체력 캡슐 (나갈 때 적음)</summary>
        readonly HealthService _health;

        /// <summary>무리와 무리의 건물, 거미줄, 숲의 나무를 나타내고 치우는 코루틴 (GameManager가 돌림. 없으면 null)</summary>
        Coroutine _herdCheck;

        /// <summary>차원문 발견 확인 코루틴 (GameManager가 돌림. 없으면 null)</summary>
        Coroutine _portalCheck;

        /// <summary>밟은 땅 확인 코루틴 (GameManager가 돌림. 없으면 null)</summary>
        Coroutine _groundCheck;

        #region WorldSubState - 마법사와 시계·생태계·무리·무리의 건물·거미굴·드라이어드 숲·의뢰·용병·던전·차원문·횃불·밟은 땅·남은 체력 캡슐을 받음
        /// <param name="player">마법사 조작</param>
        /// <param name="body">마법사 몸</param>
        /// <param name="clock">시계</param>
        /// <param name="ecosystem">생태계 캡슐</param>
        /// <param name="herds">전초기지 밖 무리 캡슐</param>
        /// <param name="camps">무리의 건물 캡슐</param>
        /// <param name="dens">거미굴 캡슐</param>
        /// <param name="groves">드라이어드 숲 캡슐</param>
        /// <param name="quest">의뢰 캡슐 (숲 쪽)</param>
        /// <param name="party">용병 파티 캡슐 (숲 쪽)</param>
        /// <param name="dungeon">고블린 던전 캡슐</param>
        /// <param name="portals">차원문 캡슐</param>
        /// <param name="torch">횃불 캡슐</param>
        /// <param name="ground">밟은 땅 캡슐</param>
        /// <param name="health">남은 체력 캡슐</param>
        public WorldSubState(PlayerController player, FieldUnitController body, FieldClockController clock, EcosystemService ecosystem, HerdService herds, CampService camps, DenService dens, GroveService groves, FieldQuestService quest, FieldPartyService party, DungeonService dungeon, PortalService portals, TorchHandler torch, GroundService ground, HealthService health)
        {
            _player = player != null ? player : throw new ArgumentNullException(nameof(player));
            _body = body != null ? body : throw new ArgumentNullException(nameof(body));
            _clock = clock != null ? clock : throw new ArgumentNullException(nameof(clock));
            _ecosystem = ecosystem ?? throw new ArgumentNullException(nameof(ecosystem));
            _herds = herds ?? throw new ArgumentNullException(nameof(herds));
            _camps = camps ?? throw new ArgumentNullException(nameof(camps));
            _dens = dens ?? throw new ArgumentNullException(nameof(dens));
            _groves = groves ?? throw new ArgumentNullException(nameof(groves));
            _quest = quest ?? throw new ArgumentNullException(nameof(quest));
            _party = party ?? throw new ArgumentNullException(nameof(party));
            _dungeon = dungeon ?? throw new ArgumentNullException(nameof(dungeon));
            _portals = portals ?? throw new ArgumentNullException(nameof(portals));
            _torch = torch ?? throw new ArgumentNullException(nameof(torch));
            _ground = ground ?? throw new ArgumentNullException(nameof(ground));
            _health = health ?? throw new ArgumentNullException(nameof(health));
        }
        #endregion

        #region Listen - 하루가 지남·무리에서 하나나 우두머리가 쓰러지거나 다른 종에게 잡힘·차원문 발견·던전 클리어·떨어짐·물에 빠짐 알림 구독, 무리와 차원문 발견과 밟은 땅 확인 시작 (FieldState가 조작을 시작할 때 부름. 다 그 뒤에만 나오는 알림이라 놓치는 게 없음)
        public void Listen()
        {
            _clock.DayPassed += OnDayPassed;
            _herds.Killed += OnHerdKilled;
            _herds.LeaderKilled += OnLeaderKilled;
            _herds.Slain += OnHerdSlain;
            _portals.Found += OnPortalFound;
            _dungeon.Cleared += OnDungeonCleared;
            _player.Landed += OnLanded;
            _ground.Sank += OnSank;
            _herdCheck = Game.StartCoroutine(HerdRoutine());
            _portalCheck = Game.StartCoroutine(PortalCheckRoutine());
            _groundCheck = Game.StartCoroutine(GroundCheckRoutine());
        }
        #endregion

        #region Unbind - 무리와 차원문 발견과 밟은 땅 확인을 멈추고 하루가 지남·무리에서 하나나 우두머리가 쓰러지거나 다른 종에게 잡힘·차원문 발견·던전 클리어·떨어짐·물에 빠짐 알림 구독 해제 (FieldState가 Exit에서 부름)
        public void Unbind()
        {
            if (_herdCheck != null)
            {
                Game.StopCoroutine(_herdCheck);
                _herdCheck = null;
            }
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
            if (_clock != null) _clock.DayPassed -= OnDayPassed;
            _herds.Killed -= OnHerdKilled;
            _herds.LeaderKilled -= OnLeaderKilled;
            _herds.Slain -= OnHerdSlain;
            _portals.Found -= OnPortalFound;
            _dungeon.Cleared -= OnDungeonCleared;
            if (_player != null) _player.Landed -= OnLanded;
            _ground.Sank -= OnSank;
        }
        #endregion

        #region MarkLeaving - 현장을 나갈 때(정문 귀환·죽음. FieldState가 씬을 바꾸기 전에 부름): 던전 캡슐에 알림(클리어했으면 새 던전·보관 금화는 사라짐), 용병이 들고 있던 횃불은 가진 횃불로 돌아감(바닥에 두고 나간 것은 잃음), 살아 있는 마법사와 용병의 남은 체력을 적음(다음에 들어올 때 그만큼으로 시작), 거미줄에 감긴 용병은 거미굴에 묶인 채 남음
        public void MarkLeaving()
        {
            _dungeon.MarkLeaving();
            foreach (TorchView torch in _party.ReleaseTorches()) _torch.Return(torch);
            if (_body.IsAlive) _health.KeepPlayer(_body.HpRatio);
            foreach (MercenaryController mercenary in _party.Mercenaries)
                if (mercenary.Unit.IsAlive) _health.KeepMember(mercenary.Entry, mercenary.Unit.HpRatio);
            _party.KeepTied();
        }
        #endregion

        #region OnDayPassed - 현장에서 하루가 지남 (시계 알림): 생태계를 하루 세고 (눈앞에 나와 있는 무리는 그대로), 그동안 안 보는 데서 잡힌 것의 시체를 놓고, 차원문 번짐이 넓어지고, 없어진 나무를 다시 세울 차례가 됨
        /// <param name="day">새 날짜</param>
        void OnDayPassed(int day)
        {
            _ecosystem.CountTo(day);
            _herds.LayCorpses(_ecosystem.FindUnseen());
            _portals.Spread(day);
            _groves.PassDay();
        }
        #endregion

        #region OnHerdKilled - 사는 자리에서 하나가 쓰러짐 (무리 캡슐 알림): 그 자리에 사는 수가 줄고, 의뢰의 마지막 대상이었으면 목표를 끝냄
        /// <param name="id">사는 자리 id</param>
        void OnHerdKilled(string id)
        {
            _ecosystem.Kill(id);
            _quest.Check();
        }
        #endregion

        #region OnLeaderKilled - 사는 자리의 우두머리가 쓰러짐 (무리 캡슐 알림): 그 자리의 절반이 흩어지고, 의뢰의 마지막 대상이었으면 목표를 끝냄
        /// <param name="id">사는 자리 id</param>
        void OnLeaderKilled(string id)
        {
            _ecosystem.KillLeader(id);
            _quest.Check();
        }
        #endregion

        #region OnHerdSlain - 다른 종이 눈앞에서 하나를 잡음 (무리 캡슐 알림): 그 자리에 사는 수가 줄고, 잡은 쪽은 그만큼 먹은 것으로 침
        /// <param name="id">잡힌 자리 id</param>
        /// <param name="hunterId">잡은 자리 id</param>
        void OnHerdSlain(string id, string hunterId)
        {
            _ecosystem.Slay(id, hunterId);
            _quest.Check();
        }
        #endregion

        #region HerdRoutine - 매 프레임(게임 시간이 흐를 때) 마법사 둘레의 무리를 나타내고 먼 것을 치우고, 안 보이는 데 있는 무리의 건물과 거미줄과 숲의 나무를 지금 모습에 맞추고, 마법사가 턱을 내려갔는지 봄 (Unbind에서 멈춤, 씬이 내려가면 끝)
        IEnumerator HerdRoutine()
        {
            while (_player != null)
            {
                yield return null;
                if (_player == null) yield break;
                if (Time.deltaTime <= 0f) continue;
                _camps.Step(_player.Head, Time.deltaTime);
                _dens.Step(_player.transform.position, Time.deltaTime);
                _groves.Step(_player.Head, Time.deltaTime);
                _herds.Step(_player.transform.position, Time.deltaTime);
                _party.WatchLeader();
            }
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

        #region OnDungeonCleared - 던전 보스가 쓰러짐: 정문 동굴이 비고 (거기를 소탕하는 의뢰면 끝남) 토스트
        void OnDungeonCleared()
        {
            _ecosystem.Empty(GateCaveId);
            _herds.Clear(GateCaveId);
            _quest.Check();
            UIManager.Instance.ShowToast(Table, DungeonClearedKey);
        }
        #endregion
    }
}
