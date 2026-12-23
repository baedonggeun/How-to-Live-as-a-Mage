using UnityEngine;

namespace Mage
{
    /// <summary>무리의 지금 모습 (현장 규칙이 셈): 모두 몇 마리였고 몇이 살아 있는지, 어른은 어떤지, 산 무리의 가운데, 물어본 적이 산 무리에서 몇 번째인지</summary>
    public readonly struct PackSpec
    {
        /// <summary>무리 수 (쓰러진 것까지)</summary>
        public int Total { get; }

        /// <summary>살아 있는 수</summary>
        public int Alive { get; }

        /// <summary>어른 수 (쓰러진 것까지. 어른이 따로 없는 무리는 0)</summary>
        public int Leaders { get; }

        /// <summary>살아 있는 어른 수</summary>
        public int AliveLeaders { get; }

        /// <summary>물어본 적이 산 무리에서 몇 번째인지 (0부터, 등록 순서)</summary>
        public int Rank { get; }

        /// <summary>살아 있는 무리의 가운데 (월드)</summary>
        public Vector3 Center { get; }

        /// <summary>무리가 절반 아래로 줄었는지 (혼자인 무리는 안 줄어든 것)</summary>
        public bool IsHalved => Alive * 2 <= Total;

        /// <summary>어른이 있던 무리인데 다 쓰러졌는지</summary>
        public bool LostLeaders => Leaders > 0 && AliveLeaders == 0;

        #region PackSpec - 센 값을 받음
        /// <param name="total">무리 수</param>
        /// <param name="alive">살아 있는 수</param>
        /// <param name="leaders">어른 수</param>
        /// <param name="aliveLeaders">살아 있는 어른 수</param>
        /// <param name="rank">물어본 적이 산 무리에서 몇 번째인지</param>
        /// <param name="center">살아 있는 무리의 가운데</param>
        public PackSpec(int total, int alive, int leaders, int aliveLeaders, int rank, Vector3 center)
        {
            Total = total;
            Alive = alive;
            Leaders = leaders;
            AliveLeaders = aliveLeaders;
            Rank = rank;
            Center = center;
        }
        #endregion
    }
}
