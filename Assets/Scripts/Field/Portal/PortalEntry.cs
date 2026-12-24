using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>차원문 판 데이터 (RunEntry가 씬을 넘어 들고 다님). PortalService만 만짐</summary>
    public sealed class PortalEntry
    {
        /// <summary>발견한 차원문 id</summary>
        public HashSet<string> Found { get; } = new(StringComparer.Ordinal);
    }
}
