#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>전초기지 상태 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 디버그 패널(DebugWindow)에 붙일 곳(이 상태·시계·코덱스·연구 캡슐)을 넘기고, 여러 캡슐·판 데이터에 걸치는 조작(금화·첫 도착 연출·방·방값 남은 날·용병·식량·첫 출발·의뢰·소탕·마감 지나게·숲에 안 남은 몬스터·게시판 다시 붙이기·연구 넣기)을 캡슐 진입점으로 만든 뒤 화면 글자·목표를 맞춤. 어디서든 경비병·접수원과 말하기, 침대 없이 자고 일어나기 (실제 경로 그대로)</summary>
    public sealed partial class HubState
    {
        /// <summary>조작을 막을지 (씬 준비 전·첫 도착 연출 중·잠 연출 중)</summary>
        public override bool DebugBusy => _view == null || _arriving || _view.Sleep.IsPlaying;

        #region DebugTargets - 조작을 붙일 곳: 기본(이 상태·튜토리얼 담당), 시계·코덱스·연구·메모라이즈·마나 캡슐 (씬 준비 전엔 기본만)
        public override IEnumerable<object> DebugTargets()
        {
            foreach (object target in base.DebugTargets()) yield return target;
            if (_view == null) yield break;
            yield return _clock;
            yield return _codex;
            yield return _research;
            yield return _memorize;
            yield return _mana;
        }
        #endregion

        #region DebugGold - 금화 (넣으면 0 이상으로 자르고 금화·식량 표시 갱신)
        [DebugControl("판", "금화")]
        int DebugGold
        {
            get => Game.Run.Gold;
            set
            {
                Game.Run.Gold = Mathf.Max(0, value);
                RefreshMoney();
            }
        }
        #endregion

        #region DebugArrived - 첫 도착 연출(역마차)을 봤는지 (끄면 다음 전초기지 진입 때 연출부터)
        [DebugControl("판", "첫 도착 연출 봄")]
        bool DebugArrived
        {
            get => Game.Run.HasArrived;
            set => Game.Run.HasArrived = value;
        }
        #endregion

        #region DebugRoom - 오늘 방값 기간인지 (켜면 여관 캡슐로 오늘부터 7일치, 끄면 방 없음. 금화는 안 씀). 목표 갱신
        [DebugControl("전초기지", "여관 방 잡음")]
        bool DebugRoom
        {
            get => _inn.HasRoom(_clock.Day);
            set
            {
                if (value == _inn.HasRoom(_clock.Day)) return;
                if (value) _inn.Rent(_clock.Day);
                else _inn.DebugSetDaysLeft(_clock.Day, 0);
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugRoomDays - 오늘부터 방값 남은 날 (0이면 방 없음, 1이면 오늘 밤이 마지막). 목표 갱신
        [DebugControl("전초기지", "방값 남은 날")]
        int DebugRoomDays
        {
            get => _inn.DaysLeft(_clock.Day);
            set
            {
                _inn.DebugSetDaysLeft(_clock.Day, Mathf.Max(0, value));
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugMembers - 파티 용병 수 (0~최대. 영입 캡슐로 그 주 후보를 받고 앞에서부터 영입, 줄이면 뒤에서부터 내보냄). 파티 수·목표 갱신
        [DebugControl("전초기지", "용병 수")]
        int DebugMembers
        {
            get => _recruit.MemberCount;
            set
            {
                // 맞출 용병 수
                int target = Mathf.Clamp(value, 0, RecruitService.MaxMembers);
                _recruit.RefreshWeek(_clock.Week, DataManager.Instance.Jobs);
                foreach (MercenaryEntry entry in _recruit.Candidates)
                    if (_recruit.MemberCount < target) _recruit.Hire(entry);
                // 지금 파티 (뒤에서부터 내보냄)
                MercenaryEntry[] members = _recruit.Members;
                for (int i = members.Length - 1; i >= 0 && _recruit.MemberCount > target; i--) _recruit.Dismiss(members[i]);
                RefreshParty();
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugRations - 원정 식량 (인분, 금화는 안 씀). 금화·식량 표시 갱신
        [DebugControl("전초기지", "식량 (인분)")]
        int DebugRations
        {
            get => _expedition.Rations;
            set
            {
                _expedition.DebugSetRations(value);
                RefreshMoney();
            }
        }
        #endregion

        #region DebugDeparted - 첫 출발을 했는지 (켜면 경비병이 모자란 걸 안 따짐). 목표 갱신
        [DebugControl("전초기지", "첫 출발함")]
        bool DebugDeparted
        {
            get => _expedition.HasDeparted;
            set
            {
                if (value == _expedition.HasDeparted) return;
                _expedition.DebugSetDeparted(value);
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugTalkGuard - 정문 경비병과 말하기 (모자란 게 있으면 막는 말, 아니면 출발 선택지)
        [DebugControl("전초기지", "경비병과 말하기")]
        string DebugTalkGuard()
        {
            if (DebugBusy) return "지금은 안 됨";
            TalkGuard();
            return "경비병 대화 (출발을 고르면 숲으로)";
        }
        #endregion

        #region DebugTalkClerk - 길드 접수원과 말하기 (받은 의뢰가 있으면 의뢰 보고 선택지)
        [DebugControl("전초기지", "접수원과 말하기")]
        string DebugTalkClerk()
        {
            if (DebugBusy) return "지금은 안 됨";
            TalkClerk();
            return "접수원 대화 (의뢰 보고·용병 구하기)";
        }
        #endregion

        #region DebugSleep - 침대 없이 자고 일어나기 (잠 연출·날짜·주 갱신·방값 끝 실제 경로. 방값 검사 없음)
        [DebugControl("전초기지", "자고 일어나기")]
        string DebugSleep()
        {
            if (DebugBusy || _desk.IsActive) return "지금은 안 됨";
            StartSleep();
            return string.Format(CultureInfo.InvariantCulture, "잠 연출 → {0}일째 아침", _clock.Day + 1);
        }
        #endregion

        #region DebugQuestTaken - 첫 의뢰를 받았는지 (켜면 의뢰 캡슐로 게시판과 상관없이 받기, 끄면 의뢰를 비움). 목표 갱신
        [DebugControl("의뢰", "첫 의뢰 받음")]
        bool DebugQuestTaken
        {
            get => _quest.HasQuest;
            set
            {
                if (value == _quest.HasQuest) return;
                if (value)
                {
                    // 게시판 의뢰 목록
                    IReadOnlyList<QuestSO> quests = DataManager.Instance.Quests;
                    if (quests.Count == 0 || quests[0] == null) return;
                    _quest.DebugTake(quests[0], _clock.Day);
                }
                else _quest.DebugDrop();
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugQuestCleared - 받은 의뢰의 소탕을 끝냈는지 (의뢰가 없으면 안 바뀜. 접수원에게 보고하면 정산). 목표 갱신
        [DebugControl("의뢰", "소탕 끝냄")]
        bool DebugQuestCleared
        {
            get => _quest.DebugCleared;
            set
            {
                _quest.DebugSetCleared(value);
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugQuestLate - 받은 의뢰의 마감날을 어제로 (보고하면 실패, 게시판 바꾸기 막힘). 목표 갱신
        [DebugControl("의뢰", "마감 지나게")]
        string DebugQuestLate()
        {
            if (!_quest.DebugSetLastDay(_clock.Day - 1)) return "받은 의뢰 없음";
            UpdateObjective(true);
            return "마감날 = 어제 (보고하면 실패, 게시판 바꾸기 막힘)";
        }
        #endregion

        #region DebugWipedStatus - 숲에 하나도 안 남은 몬스터 (의뢰 캡슐. 이 몬스터의 의뢰는 게시판에 안 붙음)
        [DebugControl("의뢰", "숲에 안 남은 몬스터")]
        string DebugWipedStatus => _quest.DebugWiped;
        #endregion

        #region DebugRepost - 이번 주 게시판을 다시 붙임 (받은 의뢰는 그대로)
        [DebugControl("의뢰", "게시판 다시 붙이기")]
        string DebugRepost()
        {
            _quest.DebugRepost(_clock.Week, _clock.Day, DataManager.Instance.Quests, !_expedition.HasDeparted);
            return string.Format(CultureInfo.InvariantCulture, "{0}주째 게시판 {1}개", _clock.Week, _quest.Board.Length);
        }
        #endregion

        #region DebugGiveRune - 룬 주문 연구 하나 넣기 (쉬운 의뢰 보고 보상과 같은 경로, 없으면 안 줌)
        [DebugControl("연구", "룬 주문 연구 넣기")]
        string DebugGiveRune() => DebugGive(false);
        #endregion

        #region DebugGiveMagic - 다중 룬 마법 연구 하나 넣기 (어려운 의뢰 보고 보상과 같은 경로, 없으면 룬 주문 연구)
        [DebugControl("연구", "다중 룬 마법 연구 넣기")]
        string DebugGiveMagic() => DebugGive(true);
        #endregion

        #region DebugGive - 연구 캡슐이 코덱스에 없는 것 중 하나를 줌. 받은 연구 이름·횟수 (줄 게 없으면 그렇다고)
        /// <param name="magic">다중 룬 마법 연구를 먼저 줄지 (아니면 룬 주문 연구만)</param>
        string DebugGive(bool magic)
        {
            // 받은 연구
            ResearchItemEntry item = _research.GiveReward(magic, _codex.LearnedRunes(), _codex.CollectedSpells());
            return item == null
                ? "줄 연구 없음 (다 알거나 다 가짐, 연구 글 있는 것만)"
                : string.Format(CultureInfo.InvariantCulture, "{0} ({1}번)", ResearchService.NameOf(item), ResearchService.StudyCount(item));
        }
        #endregion
    }
}
#endif
