using System;

namespace Mage
{
    /// <summary>주문 원소 (주문에 든 원소 룬. 섞인 원소면 다 켜짐). 몸이 맞은 주문·주문이 떨어진 자리를 알릴 때 씀. 불이 든 주문인지 = (element &amp; SpellElement.Fire) != 0</summary>
    [Flags]
    public enum SpellElement
    {
        /// <summary>원소 룬 없음 (구속·서리처럼 대상에 이미 있는 것을 다룸)</summary>
        None = 0,

        /// <summary>마나</summary>
        Mana = 1 << 0,

        /// <summary>흙</summary>
        Earth = 1 << 1,

        /// <summary>물</summary>
        Water = 1 << 2,

        /// <summary>공기</summary>
        Air = 1 << 3,

        /// <summary>불</summary>
        Fire = 1 << 4,

        /// <summary>전기</summary>
        Electric = 1 << 5,

        /// <summary>빛</summary>
        Light = 1 << 6,

        /// <summary>어둠</summary>
        Dark = 1 << 7,

        /// <summary>생명</summary>
        Life = 1 << 8,

        /// <summary>에테르</summary>
        Ether = 1 << 9,
    }
}
