using UnityEngine;

namespace Mage
{
    /// <summary>쓰러뜨린 적 하나의 기록: 쓰러진 곳과 그 자리에 다시 생기는 날</summary>
    public readonly struct CorpseSpec
    {
        /// <summary>쓰러진 곳</summary>
        public Vector3 At { get; }

        /// <summary>자기 자리에 다시 생기는 날 (N일째)</summary>
        public int ReturnDay { get; }

        #region CorpseSpec - 쓰러진 곳과 다시 생기는 날을 받음
        /// <param name="at">쓰러진 곳</param>
        /// <param name="returnDay">다시 생기는 날</param>
        public CorpseSpec(Vector3 at, int returnDay)
        {
            At = at;
            ReturnDay = returnDay;
        }
        #endregion
    }
}
