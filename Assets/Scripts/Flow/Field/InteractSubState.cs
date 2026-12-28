using System;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>숲 상호작용(F) 하위 상태 (MonoBehaviour·FSM 노드 아님. FieldState가 캡슐을 다 만든 뒤 만들고 이음): 지점 찾기·플레이어 조작·던전 씬 참조와 용병·던전·떨어진 금화·횃불 캡슐, 죽어 가는 중인지 묻는 함수를 받아, F를 누른 지점 id로 나눔 (정문 귀환, 떨어진 금화 줍기, 던전 드나들기(안에서는 눈이 보는 거리를 줄여 섬을 안 그림), 보관함 챙기기, 용병에게 횃불 건네기·돌려받기, 떨어진 횃불 줍기). 토스트·금화는 여기서 끝내고, 다른 곳에 영향 가는 결과(귀환, 옮기는 동안 조작 끄고 켜기)만 이벤트로 알림. 알림 구독과 해제는 스스로 함 (조작을 시작할 때 Listen, 나갈 때 Unbind)</summary>
    public sealed partial class InteractSubState
    {
        /// <summary>상호작용 튜토리얼 id (PlayStateBase와 같은 값)</summary>
        const string InteractTutorialId = "interact";

        /// <summary>정문 지점 id (귀환. 숲 가운데 닫힌 정문)</summary>
        const string ExitId = "forest_exit";

        /// <summary>떨어진 금화 지점 id (줍기)</summary>
        const string GoldId = "gold";

        /// <summary>던전 입구 지점 id (들어가기)</summary>
        const string DungeonEnterId = "dungeon_enter";

        /// <summary>던전 안 나가는 문 지점 id</summary>
        const string DungeonExitId = "dungeon_exit";

        /// <summary>던전 보관함 지점 id</summary>
        const string StashId = "stash";

        /// <summary>금화를 주웠을 때 토스트 키 ({0} 금화)</summary>
        const string GoldPickedKey = "field.gold_picked";

        /// <summary>보관함에서 금화를 챙겼을 때 토스트 키 ({0} 금화)</summary>
        const string StashTakenKey = "field.stash_taken";

        /// <summary>보관함이 비었을 때 토스트 키</summary>
        const string StashEmptyKey = "field.stash_empty";

        /// <summary>숲 문구 테이블 (FieldState와 같은 값)</summary>
        static readonly TableReference Table = "Field";

        /// <summary>게임 전역 (판 데이터의 금화. 상태의 Game과 같은 것)</summary>
        static GameManager Game => GameManager.Instance;

        /// <summary>바라본 지점 찾기 (F 알림)</summary>
        readonly InteractDetector _detector;

        /// <summary>플레이어 조작 (던전 드나들 때 옮김)</summary>
        readonly PlayerController _player;

        /// <summary>마법사의 눈 (던전 안에서는 보는 거리를 줄임)</summary>
        readonly Camera _eye;

        /// <summary>던전 밖에서 눈이 보는 거리 (m. 씬의 Player 카메라에 적힌 값)</summary>
        readonly float _outsideSight;

        /// <summary>마법사의 몸 (거미줄에 감겼는지)</summary>
        readonly FieldUnitController _body;

        /// <summary>던전 씬 참조 (안 시작 자리·입구 밖·던전 크기)</summary>
        readonly DungeonView _dungeonView;

        /// <summary>용병 파티 캡슐 (던전 드나들 때 같이 옮김)</summary>
        readonly FieldPartyService _party;

        /// <summary>고블린 던전 캡슐 (보관 금화, 옮길 자리가 던전 안인지)</summary>
        readonly DungeonService _dungeon;

        /// <summary>떨어진 금화 캡슐</summary>
        readonly FieldLootHandler _loot;

        /// <summary>횃불 캡슐</summary>
        readonly TorchHandler _torch;

        /// <summary>죽어서 마을로 가는 중인지 묻는 함수 (그동안 귀환·드나들기를 안 받음)</summary>
        readonly Func<bool> _isDying;

        /// <summary>정문에서 귀환함 (숲 상태가 나갈 때 기록을 남기고 전초기지로)</summary>
        public event Action Returned;

        /// <summary>던전을 드나드는 동안 조작을 끄고(false) 다 옮기면 켬(true) (숲 상태가 손·조작·지점 찾기·현장 시전을 끄고 켬)</summary>
        public event Action<bool> ControlChanged;

        #region InteractSubState - 지점 찾기·플레이어 조작·던전 씬 참조, 용병·던전·떨어진 금화·횃불 캡슐, 죽어 가는 중인지 묻는 함수를 받고, 던전 밖에서 눈이 보는 거리를 적어 둠
        /// <param name="detector">바라본 지점 찾기</param>
        /// <param name="player">플레이어 조작</param>
        /// <param name="body">마법사의 몸</param>
        /// <param name="dungeonView">던전 씬 참조</param>
        /// <param name="party">용병 파티 캡슐 (숲 쪽)</param>
        /// <param name="dungeon">고블린 던전 캡슐</param>
        /// <param name="loot">떨어진 금화 캡슐</param>
        /// <param name="torch">횃불 캡슐</param>
        /// <param name="isDying">죽어서 마을로 가는 중인지 묻는 함수</param>
        public InteractSubState(InteractDetector detector, PlayerController player, FieldUnitController body, DungeonView dungeonView, FieldPartyService party, DungeonService dungeon, FieldLootHandler loot, TorchHandler torch, Func<bool> isDying)
        {
            _detector = detector != null ? detector : throw new ArgumentNullException(nameof(detector));
            _player = player != null ? player : throw new ArgumentNullException(nameof(player));
            _eye = _player.Head.GetComponent<Camera>();
            _outsideSight = _eye.farClipPlane;
            _body = body != null ? body : throw new ArgumentNullException(nameof(body));
            _dungeonView = dungeonView != null ? dungeonView : throw new ArgumentNullException(nameof(dungeonView));
            _party = party ?? throw new ArgumentNullException(nameof(party));
            _dungeon = dungeon ?? throw new ArgumentNullException(nameof(dungeon));
            _loot = loot ?? throw new ArgumentNullException(nameof(loot));
            _torch = torch ?? throw new ArgumentNullException(nameof(torch));
            _isDying = isDying ?? throw new ArgumentNullException(nameof(isDying));
        }
        #endregion

        #region Listen - 용병 앞 안내 글을 정하고, F를 누른 지점·횃불 수 알림 구독 (FieldState가 조작을 시작할 때 부름. 로딩창을 넘길 때 누른 키는 구독 전이라 안 들어감)
        public void Listen()
        {
            UpdateTorchLabels();
            _torch.OwnedChanged += UpdateTorchLabels;
            ListenWeb();
            _detector.Interacted += OnInteracted;
        }
        #endregion

        #region Unbind - F를 누른 지점·횃불 수 알림 구독 해제 (FieldState가 Exit에서 부름)
        public void Unbind()
        {
            _torch.OwnedChanged -= UpdateTorchLabels;
            UnbindWeb();
            _detector.Interacted -= OnInteracted;
        }
        #endregion

        #region MoveParty - 화면이 덮인 사이 마법사·살아 있는 용병을 그 자리로 옮기고, 다 걷히면 조작을 돌려줌 (던전 드나들기. 디버그 패널의 파티 옮기기도 이 길)
        /// <param name="point">옮길 자리</param>
        public void MoveParty(Transform point)
        {
            if (_isDying() || point == null) return;
            if (!UIManager.Instance.FadeThrough(() => PlaceParty(point), () => { if (!_isDying()) ControlChanged?.Invoke(true); })) return;
            ControlChanged?.Invoke(false);
        }
        #endregion

        #region OnInteracted - 처음 쓰면 상호작용 배움. 정문이면 귀환, 떨어진 금화면 줍기, 던전 입구·나가는 문이면 드나들기, 보관함이면 챙기기, 용병이면 횃불 건네기·돌려받기, 떨어진 횃불이면 줍기, 몸에 감긴 거미줄이면 풀기, 거미줄이면 태우게 하기, 가시덤불이면 뚫게 하기. 모르는 id는 경고
        /// <param name="target">상호작용 키를 누를 때 바라본 지점</param>
        void OnInteracted(InteractPointView target)
        {
            TutorialManager.Instance.MarkLearned(InteractTutorialId);
            switch (target.Id)
            {
                case ExitId: Return(); break;
                case GoldId: PickGold(); break;
                case DungeonEnterId: MoveParty(_dungeonView.StartPoint); break;
                case DungeonExitId: MoveParty(_dungeonView.Outside); break;
                case StashId: TakeStash(); break;
                case MercenaryId: HandTorch(target.GetComponent<MercenaryController>()); break;
                case TorchId: _torch.Return(target.GetComponent<TorchView>()); break;
                case CocoonId: Unravel(target.GetComponent<CocoonController>()); break;
                case WebId: BurnWeb(target.GetComponent<WebController>()); break;
                case BrambleId: CutBramble(target.GetComponent<BrambleController>()); break;
                case MeatId: MeatPicked?.Invoke(target); break;
                default: Debug.LogWarning($"[Field] 모르는 지점 id: {target.Id} ({target.name})"); break;
            }
        }
        #endregion

        #region Return - 정문에서 귀환한다고 알림 (죽어 가는 중이면 무시)
        void Return()
        {
            if (_isDying()) return;
            Returned?.Invoke();
        }
        #endregion

        #region PickGold - 떨어진 금화를 다 주워 금화에 더함 (지점은 금화 캡슐이 지움)
        void PickGold()
        {
            // 주운 금화
            int gold = _loot.Pick();
            if (gold <= 0) return;
            Game.Run.Gold += gold;
            UIManager.Instance.ShowToast(Table, GoldPickedKey, gold);
        }
        #endregion

        #region PlaceParty - 마법사를 그 자리에(거미줄에 감겨 있었으면 풀고), 살아 있는 용병을 그 뒤 양옆에 순간이동 (용병 캡슐. 씬이 내려갔으면 무시). 그 자리가 던전 안이면 눈이 보는 거리를 던전 크기로 줄여 위에 있는 섬을 안 그리고, 밖이면 되돌림
        /// <param name="point">옮길 자리</param>
        void PlaceParty(Transform point)
        {
            if (_player == null) return;
            if (_body.IsWebbed) _body.Cocoon.Unwrap();
            _player.PlaceAt(point);
            _party.WarpTo(point);
            _eye.farClipPlane = _dungeon.IsInside(point.position) ? _dungeonView.Area.size.magnitude : _outsideSight;
        }
        #endregion

        #region TakeStash - 던전 보관 금화가 있으면 다 챙겨 금화에 더함 (없으면 비었다)
        void TakeStash()
        {
            // 챙긴 보관 금화
            int gold = _dungeon.TakeStash();
            if (gold <= 0)
            {
                UIManager.Instance.ShowToast(Table, StashEmptyKey);
                return;
            }
            Game.Run.Gold += gold;
            UIManager.Instance.ShowToast(Table, StashTakenKey, gold);
        }
        #endregion
    }
}
