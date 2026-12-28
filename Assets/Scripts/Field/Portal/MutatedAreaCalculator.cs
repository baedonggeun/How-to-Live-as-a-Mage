using UnityEngine;

namespace Mage
{
    /// <summary>변이한 지역 모양 읽기: 문을 가운데로 4m 칸마다 '문에서 땅 표면을 따라 잰 거리'가 적힌 모양에서, 어떤 자리가 문에서 얼마나 먼지. 모양은 '섬 만들기' 창이 재고, 땅 셰이더(Land.hlsl)도 같은 칸을 읽음</summary>
    public static class MutatedAreaCalculator
    {
        /// <summary>칸 한 변 (m)</summary>
        public const int CellSize = 4;

        /// <summary>문에서 모양 끝까지 칸 수 (484m. 이보다 큰 크기를 쓰려면 이것부터 키움)</summary>
        public const int HalfCells = 121;

        /// <summary>모양 한 줄의 칸 수</summary>
        public const int Side = HalfCells * 2 + 1;

        /// <summary>칸에 적힌 수 1이 몇 m인지 (1cm. 655m보다 먼 칸은 655m로 적힘)</summary>
        public const float Unit = 0.01f;

        #region DistanceAt - 문에서 그만큼 떨어진 자리까지 땅 표면을 따라 잰 거리 (m. 칸 사이는 곧게 이음. 모양 밖이면 무한히 멂)
        /// <param name="cells">모양 (줄은 남→북, 칸은 서→동)</param>
        /// <param name="east">문에서 동쪽으로 (m)</param>
        /// <param name="north">문에서 북쪽으로 (m)</param>
        public static float DistanceAt(ushort[] cells, float east, float north)
        {
            // 칸 번호 (소수점 아래 = 다음 칸 쪽으로 간 만큼)
            float x = east / CellSize + HalfCells, z = north / CellSize + HalfCells;
            if (x < 0f || z < 0f || x >= Side - 1 || z >= Side - 1) return float.PositiveInfinity;
            // 남서쪽 칸
            int at = (int)z * Side + (int)x;
            // 남쪽 두 칸 사이, 북쪽 두 칸 사이의 값
            float low = Mathf.Lerp(cells[at], cells[at + 1], x % 1f), high = Mathf.Lerp(cells[at + Side], cells[at + Side + 1], x % 1f);
            return Mathf.Lerp(low, high, z % 1f) * Unit;
        }
        #endregion
    }
}
