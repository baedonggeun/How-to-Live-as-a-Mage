using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>새 하위 상태 (MonoBehaviour·FSM 노드 아님. FieldState가 캡슐을 다 만든 뒤 만들고 이음): 새 캡슐을 매 프레임 돌리고, 까마귀가 모일 곳(시체·떨어진 물건·모험가가 묶인 거미굴)을 알려 주고, 찾아오는 무리가 가까워지면 그쪽에서 새 떼를 날리고, 떨어진 박쥐를 생태계에서 빼고, 주운 고기를 식량에 더함</summary>
    public sealed class BirdSubState
    {
        /// <summary>고기를 주웠을 때 토스트 키 ({0} 고기 이름, {1} 남은 식량)</summary>
        const string MeatPickedKey = "field.meat_picked";

        /// <summary>고기 하나로 느는 식량 (인분)</summary>
        const int MeatRations = 1;

        /// <summary>숲 문구 테이블 (FieldState와 같은 값)</summary>
        static readonly TableReference Table = "Field";

        /// <summary>게임 전역 (코루틴을 돌림. 상태의 Game과 같은 것)</summary>
        static GameManager Game => GameManager.Instance;

        /// <summary>마법사 조작 (자리. 씬이 내려가면 지워짐)</summary>
        readonly PlayerController _player;

        /// <summary>시계 (오늘)</summary>
        readonly FieldClockController _clock;

        /// <summary>현장 규칙 (떨어진 금화 지점)</summary>
        readonly FieldService _field;

        /// <summary>거미굴</summary>
        readonly IReadOnlyList<DenView> _dens;

        /// <summary>새 캡슐</summary>
        readonly BirdService _birds;

        /// <summary>전초기지 밖 무리 캡슐 (시체, 찾아오는 무리)</summary>
        readonly HerdService _herds;

        /// <summary>생태계 캡슐 (박쥐 수)</summary>
        readonly EcosystemService _ecosystem;

        /// <summary>용병 파티 캡슐 (거미굴에 묶인 용병)</summary>
        readonly FieldPartyService _party;

        /// <summary>원정 캡슐 (식량)</summary>
        readonly ExpeditionService _expedition;

        /// <summary>새를 돌리는 코루틴 (GameManager가 돌림. 없으면 null)</summary>
        Coroutine _routine;

        #region BirdSubState - 마법사와 시계와 현장 규칙과 거미굴, 새·무리·생태계·용병·원정 캡슐을 받고, 까마귀가 모일 곳을 새 캡슐에 이음
        /// <param name="player">마법사 조작</param>
        /// <param name="clock">시계</param>
        /// <param name="field">현장 규칙</param>
        /// <param name="dens">거미굴</param>
        /// <param name="birds">새 캡슐</param>
        /// <param name="herds">전초기지 밖 무리 캡슐</param>
        /// <param name="ecosystem">생태계 캡슐</param>
        /// <param name="party">용병 파티 캡슐 (숲 쪽)</param>
        /// <param name="expedition">원정 캡슐</param>
        public BirdSubState(PlayerController player, FieldClockController clock, FieldService field, IReadOnlyList<DenView> dens, BirdService birds, HerdService herds, EcosystemService ecosystem, FieldPartyService party, ExpeditionService expedition)
        {
            _player = player != null ? player : throw new ArgumentNullException(nameof(player));
            _clock = clock != null ? clock : throw new ArgumentNullException(nameof(clock));
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _dens = dens ?? throw new ArgumentNullException(nameof(dens));
            _birds = birds ?? throw new ArgumentNullException(nameof(birds));
            _herds = herds ?? throw new ArgumentNullException(nameof(herds));
            _ecosystem = ecosystem ?? throw new ArgumentNullException(nameof(ecosystem));
            _party = party ?? throw new ArgumentNullException(nameof(party));
            _expedition = expedition ?? throw new ArgumentNullException(nameof(expedition));
            _birds.FindCarrion = FindCarrion;
        }
        #endregion

        #region Listen - 찾아오는 무리가 가까이 옴·박쥐가 떨어짐 알림 구독, 새 돌리기 시작 (FieldState가 조작을 시작할 때 부름)
        public void Listen()
        {
            _herds.Neared += _birds.Warn;
            _birds.BatDowned += _ecosystem.Kill;
            _routine = Game.StartCoroutine(BirdRoutine());
        }
        #endregion

        #region Unbind - 새 돌리기를 멈추고 구독 해제 (FieldState가 Exit에서 부름)
        public void Unbind()
        {
            if (_routine != null)
            {
                Game.StopCoroutine(_routine);
                _routine = null;
            }
            _herds.Neared -= _birds.Warn;
            _birds.BatDowned -= _ecosystem.Kill;
        }
        #endregion

        #region Pick - 떨어진 새나 박쥐를 주움 (상호작용 하위 상태 알림): 하나가 한 사람 하루치 식량
        /// <param name="point">주울 지점</param>
        public void Pick(InteractPointView point)
        {
            // 고기 이름 (주우면 지점이 없어짐)
            string meat = point.Label.GetLocalizedString();
            if (!_birds.Pick(point)) return;
            _expedition.AddRations(MeatRations);
            UIManager.Instance.ShowToast(Table, MeatPickedKey, meat, _expedition.Rations);
        }
        #endregion

        #region BirdRoutine - 매 프레임(게임 시간이 흐를 때) 마법사 둘레의 새를 돌림 (Unbind에서 멈춤, 씬이 내려가면 끝)
        IEnumerator BirdRoutine()
        {
            while (_player != null)
            {
                yield return null;
                if (_player == null) yield break;
                if (Time.deltaTime > 0f) _birds.Step(_player.transform.position, Time.deltaTime);
            }
        }
        #endregion

        #region FindCarrion - 까마귀가 모일 곳을 채움: 시체, 땅에 떨어진 물건, 모험가가 묶인 거미굴 (0.25초마다 불려서, 메모리를 새로 안 쓰게 번호로 돎)
        /// <param name="into">채울 목록</param>
        void FindCarrion(List<CarrionSpec> into)
        {
            for (int i = 0; i < _herds.Corpses.Count; i++)
            {
                CorpseEntry corpse = _herds.Corpses[i];
                into.Add(new CarrionSpec(corpse.At, BirdCalculator.Crows(corpse.Role.Monster.Size, _clock.Day - corpse.Day)));
            }
            if (_field.Loot != null && FieldService.IsOutside(_field.Loot.position)) into.Add(new CarrionSpec(_field.Loot.position, BirdCalculator.GoodsCrows));
            for (int i = 0; i < _dens.Count; i++)
                if (_party.HasTied(_dens[i])) into.Add(new CarrionSpec(_dens[i].transform.position, BirdCalculator.GoodsCrows));
        }
        #endregion
    }
}
