using UnityEngine;

namespace Mage
{
    /// <summary>뛰어내리는 턱 하나 (턱을 알아챈 쪽이 만듦): 위에서 마지막으로 선 자리, 아래에서 다시 선 자리, 내려간 쪽</summary>
    public readonly struct LedgeSpec
    {
        /// <summary>턱 위 (걸을 수 있는 땅의 끝)</summary>
        public Vector3 Top { get; }

        /// <summary>턱 아래 (다시 선 땅)</summary>
        public Vector3 Foot { get; }

        /// <summary>내려간 쪽 (평면, 길이 1)</summary>
        public Vector3 Way { get; }

        #region LedgeSpec - 턱 위아래와 내려간 쪽을 받음
        /// <param name="top">턱 위</param>
        /// <param name="foot">턱 아래</param>
        /// <param name="way">내려간 쪽 (평면, 길이 1)</param>
        public LedgeSpec(Vector3 top, Vector3 foot, Vector3 way)
        {
            Top = top;
            Foot = foot;
            Way = way;
        }
        #endregion
    }
}
