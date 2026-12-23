#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;

namespace Mage
{
    /// <summary>의뢰 캡슐(숲 쪽) 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 의뢰 값 줄(남은 소탕 대상), 마감날 바꾸기, 소탕 끝냄 켜고 끄기 (날짜·목표 갱신은 숲 상태 디버그 진입점이 함. 자기 의뢰 데이터만 씀)</summary>
    public sealed partial class FieldQuestService
    {
        #region DebugStatus - 받은 의뢰가 없으면 없음, 끝냈으면 목표 끝냄, 아니면 의뢰 이름·남은 소탕 대상 수
        [DebugControl("의뢰", "의뢰 상태")]
        string DebugStatus
        {
            get
            {
                if (_data.Current == null) return "없음";
                if (_data.Cleared) return string.Format(CultureInfo.InvariantCulture, "{0} · 목표 끝냄 (정문으로, 접수원에게 보고)", _data.Current.name);
                return string.Format(CultureInfo.InvariantCulture, "{0} · 남은 소탕 대상 {1}", _data.Current.name, _targets.Count);
            }
        }
        #endregion

        #region DebugSetLastDay - 받은 의뢰의 마감날을 바꿈 (지나도 숲에선 아무 일 없음, 보고하면 실패). 받은 의뢰가 없으면 false
        /// <param name="day">새 마감날</param>
        public bool DebugSetLastDay(int day)
        {
            if (_data.Held == null) return false;
            _data.Held = new QuestPostEntry(_data.Held.Quest, day);
            return true;
        }
        #endregion

        #region DebugTargets - 남은 소탕 대상 (쓰러뜨리는 동안 목록이 줄어서 사본을 줌. 진행 중인 의뢰가 없으면 빔)
        public IReadOnlyList<EnemyController> DebugTargets() => IsActive ? _targets.ToArray() : new EnemyController[0];
        #endregion

        #region DebugSetCleared - 받은 의뢰의 소탕을 끝냄·되돌림 (의뢰가 없으면 안 함)
        /// <param name="cleared">끝냈는지</param>
        public void DebugSetCleared(bool cleared)
        {
            if (_data.Current != null) _data.Cleared = cleared;
        }
        #endregion
    }
}
#endif
