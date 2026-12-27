using System;

namespace Mage
{
    /// <summary>그 때에 조가 하는 일 (HauntEntry. 여럿을 같이 켬)</summary>
    [Flags]
    public enum HauntHabit
    {
        /// <summary>둘레를 돌아다님</summary>
        None = 0,

        /// <summary>엎드려 쉼. 나는 종은 둥지에 내려앉음</summary>
        Rests = 1,

        /// <summary>사는 자리 한가운데(모닥불)에 둘러앉음</summary>
        Gathers = 2,

        /// <summary>떠나기 전에 고개를 들고 욺</summary>
        Cries = 4,

        /// <summary>먼저 나간 조와 같은 곳으로 감 (따라갈 조가 없으면 사는 자리에 남음)</summary>
        Follows = 8,

        /// <summary>땅속에 사는 종이 땅 위로 올라옴</summary>
        Surfaces = 16,

        /// <summary>사냥하러 나감: 갈 수 있는 거리에 사냥감이 살면 사는 자리 둘레 대신 그리로 감</summary>
        Hunts = 32,

        /// <summary>파티를 먼저 보면 바로 안 덤비고 무리와 수를 견줘 꾀를 고름 (고블린)</summary>
        Schemes = 64,
    }
}
