using System;

namespace Mage
{
    /// <summary>사는 자리의 남다른 점 (여럿일 수 있음)</summary>
    [Flags]
    public enum HabitatTraits
    {
        /// <summary>없음</summary>
        None = 0,

        /// <summary>전초기지 정문 둘레 (고블린이 못 차지함. 정문 앞 토끼굴과 정문 동굴)</summary>
        Gate = 1,

        /// <summary>아무도 못 차지하는 땅 (드라이어드 숲, 퀸의 늪)</summary>
        Free = 2,

        /// <summary>큰 늪</summary>
        Swamp = 4,

        /// <summary>굶은 늑대만 잠깐 내려와 사는 곳</summary>
        Low = 8,

        /// <summary>오크가 부락이 된 다음에야 야영지를 세우는 곳</summary>
        Late = 16,
    }
}
