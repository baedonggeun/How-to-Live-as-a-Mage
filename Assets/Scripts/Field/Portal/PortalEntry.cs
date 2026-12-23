using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>차원문 판 데이터 (RunEntry가 씬을 넘어 들고 다님). PortalService만 만짐</summary>
    public sealed class PortalEntry
    {
        /// <summary>열린 자리: 차원문 id → 후보 자리 번호. 처음 나갈 때 한 번 뽑고 그 판 동안 안 바뀜</summary>
        public Dictionary<string, int> Sites { get; } = new(StringComparer.Ordinal);

        /// <summary>발견한 차원문 id</summary>
        public HashSet<string> Found { get; } = new(StringComparer.Ordinal);
    }
}
