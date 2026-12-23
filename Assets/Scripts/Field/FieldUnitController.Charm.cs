using UnityEngine;

namespace Mage
{
    // 홀림: 하피의 노래에 홀린 동안은 아무것도 못 하고 그 자리로 걸어감 (모험가만. 걷는 것은 모험가가 함)
    public sealed partial class FieldUnitController
    {
        /// <summary>홀려 있는지</summary>
        public bool IsCharmed { get; private set; }

        /// <summary>홀려서 걸어가는 곳 (벼랑 끝, 벼랑이 없으면 노래하는 하피 밑)</summary>
        public Vector3 Lure { get; private set; }

        /// <summary>거기서 더 걸어 나갈 쪽 (벼랑 밖, 평면). 벼랑이 아니면 0</summary>
        public Vector3 LureStep { get; private set; }

        #region Charm - 홀림: 그 곳으로 걸어가기 시작함
        /// <param name="lure">걸어갈 곳</param>
        /// <param name="step">거기서 더 걸어 나갈 쪽 (벼랑이 아니면 0)</param>
        public void Charm(Vector3 lure, Vector3 step)
        {
            IsCharmed = true;
            Lure = lure;
            LureStep = step;
        }
        #endregion

        #region Uncharm - 홀림에서 깨어남 (안 홀렸으면 아무 일 없음)
        public void Uncharm() => IsCharmed = false;
        #endregion
    }
}
