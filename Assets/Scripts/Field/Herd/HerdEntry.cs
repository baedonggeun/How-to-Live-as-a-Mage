using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>전초기지 밖 무리 판 데이터 (RunEntry가 씬을 넘어 들고 다님): 쓰러뜨린 몬스터의 시체, 오늘 파티를 찾아온 무리의 수, 짝을 잃은 무리. 몇 마리가 사는지는 생태계가 앎. HerdService만 만짐</summary>
    public sealed class HerdEntry
    {
        /// <summary>쓰러뜨린 몬스터 (쓰러진 차례. 며칠 지나면 빠짐)</summary>
        public List<CorpseEntry> Corpses { get; } = new();

        /// <summary>안 보는 데서 잡힌 시체를 어느 날 것까지 받았는지 (N일째)</summary>
        public int CorpseDay { get; set; }

        /// <summary>찾아온 무리를 센 날 (N일째), 그날 찾아온 수</summary>
        public int VisitDay { get; set; }
        public int Visits { get; set; }

        /// <summary>파티가 하나만 잡아서, 남은 것이 밤에 파티를 찾아갈 자리 (자리 id)</summary>
        public HashSet<string> Grudges { get; } = new(StringComparer.Ordinal);
    }
}
