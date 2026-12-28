using UnityEngine;

namespace Mage
{
    /// <summary>박쥐가 사는 동굴 하나: 생태계의 자리 id와 저녁에 나오는 어귀</summary>
    public readonly struct RoostSpec
    {
        /// <summary>박쥐 자리 id</summary>
        public string Id { get; }

        /// <summary>박쥐가 나오는 어귀 (차원문이면 열린 자리를 따라 옮겨짐)</summary>
        public Transform Mouth { get; }

        #region RoostSpec - 자리 id와 어귀를 받음
        /// <param name="id">박쥐 자리 id</param>
        /// <param name="mouth">박쥐가 나오는 어귀</param>
        public RoostSpec(string id, Transform mouth)
        {
            Id = id;
            Mouth = mouth;
        }
        #endregion
    }
}
