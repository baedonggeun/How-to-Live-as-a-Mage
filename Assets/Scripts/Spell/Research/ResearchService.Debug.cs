#if UNITY_EDITOR
using System.Globalization;
using System.Linq;

namespace Mage
{
    /// <summary>연구 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 가진 남의 코덱스·공부 중인 룬·주문 값 줄, 오늘 공부할 수 있는지 바꾸기, 보상 코덱스 하나 넣기 (접수원 보고 보상과 같은 경로), 가진 코덱스·공부 수 다 버리기 (자기 연구 데이터만 씀)</summary>
    public sealed partial class ResearchService
    {
        #region DebugStatus - 가진 남의 코덱스 (에셋 이름, 없으면 없음)
        [DebugControl("연구", "가진 코덱스")]
        string DebugStatus => _data.Codices.Count == 0 ? "없음" : string.Join(", ", _data.Codices.Select(codex => codex.name));
        #endregion

        #region DebugStudying - 공부 중인 룬·주문 (에셋 이름 인정/횟수, 없으면 없음)
        [DebugControl("연구", "공부 중")]
        string DebugStudying
        {
            get
            {
                // 공부 중인 룬·주문 글
                var lines = _data.RuneStudied.Select(pair => string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2}", pair.Key.name, pair.Value, StudyCount(pair.Key)))
                    .Concat(_data.SpellStudied.Select(pair => string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2}", pair.Key.name, pair.Value, StudyCount(pair.Key))))
                    .ToArray();
                return lines.Length == 0 ? "없음" : string.Join(", ", lines);
            }
        }
        #endregion

        #region DebugStudyReady - 오늘 공부할 수 있는지 (켜면 오늘 다시 공부 가능, 끄면 오늘은 이미 공부한 걸로. 켜 두면 화면마다 다시 켜짐)
        [DebugControl("연구", "오늘 공부 가능")]
        bool DebugStudyReady
        {
            get => StudyReady;
            set => _data.StudiedDay = value ? 0 : _today();
        }
        #endregion

        #region DebugGive - 보상 코덱스 하나 넣기 (안 가진 것 중 무작위). 받은 코덱스 에셋 이름 (줄 게 없으면 그렇다고)
        [DebugControl("연구", "코덱스 하나 넣기")]
        string DebugGive()
        {
            // 받은 코덱스
            OtherCodexSO codex = GiveReward();
            return codex == null ? "줄 코덱스 없음 (다 가짐)" : codex.name;
        }
        #endregion

        #region DebugClear - 가진 코덱스·공부 수를 다 버림 (익힌 룬·등록한 주문은 그대로)
        [DebugControl("연구", "가진 코덱스 다 버리기")]
        string DebugClear()
        {
            _data.Codices.Clear();
            _data.RuneStudied.Clear();
            _data.SpellStudied.Clear();
            return "가진 코덱스·공부 수를 다 지움";
        }
        #endregion
    }
}
#endif
