using System.Collections.Generic;

namespace Mage
{
    /// <summary>새 판 데이터 (RunEntry가 씬을 넘어 들고 다님): 파티가 잡은 새. 새는 수를 안 세므로 이것뿐이고, 박쥐만 생태계가 셈</summary>
    public sealed class BirdEntry
    {
        /// <summary>잡은 새 (사흘이 지나면 빠짐)</summary>
        public List<CaughtSpec> Caught { get; } = new();
    }
}
