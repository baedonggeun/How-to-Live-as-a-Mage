#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;

namespace Mage
{
    /// <summary>현장 시전 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 좌표·범위 룬이 든 주문이 아직 없어 조준 단계를 바꿔 시험, 지금 시전 상태 (자기 데이터만 씀)</summary>
    public sealed partial class FieldCastController
    {
        /// <summary>조준 시험 (0 끔, 1 좌표, 2 범위, 3 물체 + 좌표)</summary>
        int _debugAimTest;

        #region DebugAimTest - 조준 시험 번호 (다음 시전부터. 0 끔, 1 좌표, 2 범위, 3 물체 + 좌표. 자신 주문은 안 바꿈)
        [DebugControl("시전", "조준 시험 (0 끔·1 좌표·2 범위·3 물체+좌표)")]
        int DebugAimTest
        {
            get => _debugAimTest;
            set => _debugAimTest = value < 0 || value > 3 ? 0 : value;
        }
        #endregion

        #region DebugState - 지금 시전 상태 ("Aiming 2/2 · Fireball")
        [DebugControl("시전", "상태")]
        string DebugState => _state == CastState.Aiming
            ? string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2} · {3}", _state, _step + 1, _steps.Count, _cast.Name)
            : _state.ToString();
        #endregion

        #region DebugOverrideSteps - 조준 시험이 켜져 있고 조준하는 주문이면 단계를 바꿈 (1 좌표, 2 범위, 3 물체 + 좌표)
        /// <param name="steps">정한 조준 단계</param>
        partial void DebugOverrideSteps(List<SpellAimStep> steps)
        {
            if (_debugAimTest == 0 || steps.Count == 0) return;
            steps.Clear();
            if (_debugAimTest == 3) steps.Add(SpellAimStep.Target);
            steps.Add(_debugAimTest == 2 ? SpellAimStep.Area : SpellAimStep.Point);
        }
        #endregion
    }
}
#endif
