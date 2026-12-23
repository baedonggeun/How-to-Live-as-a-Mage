using System;

namespace Mage
{
    /// <summary>룬 묶음: 룬마다 비트 하나 (순서 상관없음). 주문 규칙을 룬으로 적을 때 씀 (SpellEffectCalculator). 이름이 룬 id와 같아야 함 (이름으로 찾음, 대소문자 무시). 원소 비트는 SpellElement와 같음. 룬이 32개를 넘어 64비트라 컴포넌트 필드로는 못 둠 (Unity가 저장 못 함)</summary>
    [Flags]
    public enum RuneSet : ulong
    {
        /// <summary>없음</summary>
        None = 0,

        /// <summary>마나 (원소)</summary>
        Mana = (ulong)SpellElement.Mana,

        /// <summary>흙 (원소)</summary>
        Earth = (ulong)SpellElement.Earth,

        /// <summary>물 (원소)</summary>
        Water = (ulong)SpellElement.Water,

        /// <summary>공기 (원소)</summary>
        Air = (ulong)SpellElement.Air,

        /// <summary>불 (원소)</summary>
        Fire = (ulong)SpellElement.Fire,

        /// <summary>전기 (원소)</summary>
        Electric = (ulong)SpellElement.Electric,

        /// <summary>빛 (원소)</summary>
        Light = (ulong)SpellElement.Light,

        /// <summary>어둠 (원소)</summary>
        Dark = (ulong)SpellElement.Dark,

        /// <summary>생명 (원소)</summary>
        Life = (ulong)SpellElement.Life,

        /// <summary>에테르 (원소)</summary>
        Ether = (ulong)SpellElement.Ether,

        /// <summary>자신 (대상)</summary>
        Self = 1UL << 10,

        /// <summary>좌표 (대상)</summary>
        Coordinate = 1UL << 11,

        /// <summary>특정 물체 (대상)</summary>
        Target = 1UL << 12,

        /// <summary>범위 (대상)</summary>
        Area = 1UL << 13,

        /// <summary>선 (형태)</summary>
        Line = 1UL << 14,

        /// <summary>원 (형태)</summary>
        Circle = 1UL << 15,

        /// <summary>정사각형 (형태)</summary>
        Square = 1UL << 16,

        /// <summary>구 (형태)</summary>
        Sphere = 1UL << 17,

        /// <summary>필드 (형태)</summary>
        Field = 1UL << 18,

        /// <summary>속도 (물리)</summary>
        Velocity = 1UL << 19,

        /// <summary>온도 (물리)</summary>
        Temperature = 1UL << 20,

        /// <summary>밀도 (물리)</summary>
        Density = 1UL << 21,

        /// <summary>탄성 (물리)</summary>
        Elasticity = 1UL << 22,

        /// <summary>회전 (물리)</summary>
        Rotation = 1UL << 23,

        /// <summary>진동 (물리)</summary>
        Vibration = 1UL << 24,

        /// <summary>소멸 (연산)</summary>
        Annihilate = 1UL << 25,

        /// <summary>증가 (연산)</summary>
        Increase = 1UL << 26,

        /// <summary>감소 (연산)</summary>
        Decrease = 1UL << 27,

        /// <summary>확산 (연산)</summary>
        Spread = 1UL << 28,

        /// <summary>전이 (연산)</summary>
        Transfer = 1UL << 29,

        /// <summary>시간 (시간)</summary>
        Time = 1UL << 30,

        /// <summary>지연 (시간)</summary>
        Delay = 1UL << 31,

        /// <summary>지속 (시간)</summary>
        Duration = 1UL << 32,

        /// <summary>주기 (시간)</summary>
        Cycle = 1UL << 33,
    }
}
