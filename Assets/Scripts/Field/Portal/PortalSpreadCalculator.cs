using UnityEngine;

namespace Mage
{
    /// <summary>차원문 번짐 계산: 며칠째인지로 번짐이 얼마나 넓은지</summary>
    public static class PortalSpreadCalculator
    {
        /// <summary>첫날 반지름 (m)</summary>
        const float First = 100f;

        /// <summary>하루에 넓어지는 거리 (m)</summary>
        const float PerDay = 10f;

        /// <summary>가장 넓은 반지름 (m. 걸어서 반나절)</summary>
        const float Widest = 850f;

        #region Radius - 그날의 번짐 반지름 (m)
        /// <param name="day">며칠째인지 (1부터)</param>
        public static float Radius(int day) => Mathf.Clamp(First + PerDay * (day - 1), First, Widest);
        #endregion
    }
}
