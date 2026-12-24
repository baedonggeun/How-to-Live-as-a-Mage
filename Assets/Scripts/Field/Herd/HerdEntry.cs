using System.Collections.Generic;

namespace Mage
{
    /// <summary>전초기지 밖 무리 판 데이터 (RunEntry가 씬을 넘어 들고 다님): 쓰러뜨린 몬스터의 시체. 몇 마리가 사는지는 생태계가 앎. HerdService만 만짐</summary>
    public sealed class HerdEntry
    {
        /// <summary>쓰러뜨린 몬스터 (쓰러진 차례. 며칠 지나면 빠짐)</summary>
        public List<CorpseEntry> Corpses { get; } = new();
    }
}
