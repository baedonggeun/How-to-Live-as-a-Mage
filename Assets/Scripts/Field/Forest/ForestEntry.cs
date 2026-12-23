using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>현장 적 판 데이터 (RunEntry가 씬을 넘어 들고 다님). ForestEnemyService만 만짐</summary>
    public sealed class ForestEntry
    {
        /// <summary>쓰러뜨린 적: 적 자리 키({자리 id}.{번호}) → 쓰러진 곳과 다시 생기는 날. 그날이 되기 전에는 다시 들어가도 그곳에 시체로 남음</summary>
        public Dictionary<string, CorpseSpec> Dead { get; } = new(StringComparer.Ordinal);
    }
}
