#if UNITY_EDITOR
using System.Globalization;
using System.Linq;

namespace Mage
{
    /// <summary>연구 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 가진 연구 값 줄, 오늘 공부할 수 있는지 바꾸기, 첫 연구 한 부분 인정 (그리기·룬 조건 없이. 다 배우면 Learned로 알려 상태가 코덱스에 넣음), 연구 다 버리기 (자기 연구 데이터만 씀. 연구 넣기는 코덱스를 봐야 해서 전초기지 상태 디버그 진입점)</summary>
    public sealed partial class ResearchService
    {
        #region DebugStatus - 가진 연구 (에셋 이름 인정/횟수, 없으면 없음)
        [DebugControl("연구", "가진 연구")]
        string DebugStatus => _data.Items.Count == 0
            ? "없음"
            : string.Join(", ", _data.Items.Select(item => string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2}",
                item.Spell != null ? item.Spell.name : item.Rune.name, item.Studied, StudyCount(item))));
        #endregion

        #region DebugStudyReady - 오늘 공부할 수 있는지 (켜면 오늘 다시 공부 가능, 끄면 오늘은 이미 공부한 걸로. 켜 두면 화면마다 다시 켜짐)
        [DebugControl("연구", "오늘 공부 가능")]
        bool DebugStudyReady
        {
            get => StudyReady;
            set => _data.StudiedDay = value ? 0 : _today();
        }
        #endregion

        #region DebugStudyFirst - 첫 연구를 한 부분 인정 (기회·룬·그리기 없이. 다 배우면 빼고 Learned)
        [DebugControl("연구", "첫 연구 한 부분 인정")]
        string DebugStudyFirst()
        {
            if (_data.Items.Count == 0) return "가진 연구 없음";
            // 인정할 연구
            ResearchItemEntry item = _data.Items[0];
            item.Studied++;
            if (item.Studied < StudyCount(item)) return string.Format(CultureInfo.InvariantCulture, "{0} → {1}/{2}", NameOf(item), item.Studied, StudyCount(item));
            _data.Items.Remove(item);
            Learned?.Invoke(item);
            return string.Format(CultureInfo.InvariantCulture, "{0} 다 배움 → 코덱스에", NameOf(item));
        }
        #endregion

        #region DebugClear - 가진 연구를 다 버림
        [DebugControl("연구", "연구 다 버리기")]
        string DebugClear()
        {
            _data.Items.Clear();
            return "가진 연구를 다 지움";
        }
        #endregion
    }
}
#endif
