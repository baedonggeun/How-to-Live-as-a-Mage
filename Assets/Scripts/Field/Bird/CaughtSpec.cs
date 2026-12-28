using UnityEngine;

namespace Mage
{
    /// <summary>파티가 잡은 새 하나: 앉아 있던 자리와 잡은 날 (사흘 뒤에 그 자리에 다시 옴)</summary>
    public readonly struct CaughtSpec
    {
        /// <summary>앉아 있던 자리</summary>
        public Vector3 At { get; }

        /// <summary>잡은 날 (N일째)</summary>
        public int Day { get; }

        #region CaughtSpec - 앉아 있던 자리와 잡은 날을 받음
        /// <param name="at">앉아 있던 자리</param>
        /// <param name="day">잡은 날 (N일째)</param>
        public CaughtSpec(Vector3 at, int day)
        {
            At = at;
            Day = day;
        }
        #endregion
    }
}
