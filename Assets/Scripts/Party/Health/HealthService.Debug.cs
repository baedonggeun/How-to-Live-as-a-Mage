#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>남은 체력 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 전초기지에서 볼 마법사·모험가의 남은 체력 (자기 데이터만 씀. 밖에서는 화면의 체력 막대를 봄)</summary>
    public sealed partial class HealthService
    {
        #region DebugPlayer - 마법사의 남은 체력 (%, 넣으면 1 ~ 100으로 자름)
        [DebugControl("체력", "마법사 남은 체력 (%)")]
        int DebugPlayer
        {
            get => Mathf.RoundToInt(_data.Player * 100f);
            set => _data.Player = Mathf.Clamp(value, 1, 100) / 100f;
        }
        #endregion

        #region DebugMembers - 다친 모험가의 남은 체력 (이름과 %. 없으면 -)
        [DebugControl("체력", "다친 모험가")]
        string DebugMembers
        {
            get
            {
                // 한 사람씩
                var lines = new List<string>();
                foreach (KeyValuePair<MercenaryEntry, float> pair in _data.Members)
                    if (pair.Value < 1f) lines.Add(string.Format(CultureInfo.InvariantCulture, "{0} {1:F0}%", pair.Key.Name.GetLocalizedString(), pair.Value * 100f));
                return lines.Count > 0 ? string.Join(", ", lines) : "-";
            }
        }
        #endregion
    }
}
#endif
