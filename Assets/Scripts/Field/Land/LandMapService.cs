using System;
using UnityEngine;

namespace Mage
{
    /// <summary>땅 지도 캡슐 (MonoBehaviour 아님. FieldState가 만듦): 섬의 어느 자리가 어느 땅·지역·바닥인지 바로 답함. 도면에서 뽑은 칸(LandMapSO)만 읽고, 땅 높이는 안 봄</summary>
    public sealed partial class LandMapService
    {
        /// <summary>땅이 아닌 칸의 땅 번호 (바다)</summary>
        public const int Sea = 15;

        /// <summary>땅 지도 데이터</summary>
        readonly LandMapSO _map;

        /// <summary>칸마다 한 바이트 (아래 네 비트 땅 번호, 위 네 비트 바닥 종류. 줄은 남→북, 칸은 서→동)</summary>
        readonly byte[] _cells;

        /// <summary>가로 칸 수</summary>
        readonly int _width;

        /// <summary>세로 칸 수</summary>
        readonly int _height;

        /// <summary>지도가 덮는 네모 (x = 동쪽, y = 북쪽, m)</summary>
        public Rect Area { get; }

        #region LandMapService - 땅 지도 데이터를 받아 칸을 읽어 둠 (칸 수가 네모와 안 맞으면 예외)
        /// <param name="map">땅 지도 데이터</param>
        public LandMapService(LandMapSO map)
        {
            if (map == null || map.Cells == null) throw new ArgumentNullException(nameof(map));
            _map = map;
            _cells = map.Cells.bytes;
            Area = map.Area;
            _width = Mathf.RoundToInt(Area.width / map.CellSize);
            _height = Mathf.RoundToInt(Area.height / map.CellSize);
            if (_cells.Length != _width * _height) throw new ArgumentException("땅 지도 칸 수가 네모와 안 맞음", nameof(map));
        }
        #endregion

        #region LandAt - 땅 번호 (바다와 지도 밖은 Sea)
        /// <param name="position">자리</param>
        public int LandAt(Vector3 position) => At(position) & 15;
        #endregion

        #region RegionAt - 지역 번호 (바다와 지도 밖은 0)
        /// <param name="position">자리</param>
        public int RegionAt(Vector3 position)
        {
            // 땅 번호
            int land = LandAt(position);
            return land < _map.Regions.Length ? _map.Regions[land] : 0;
        }
        #endregion

        #region GroundAt - 바닥 종류 (지도 밖은 깊은 물)
        /// <param name="position">자리</param>
        public GroundKind GroundAt(Vector3 position) => (GroundKind)(At(position) >> 4);
        #endregion

        #region IsLand - 바다가 아닌지
        /// <param name="position">자리</param>
        public bool IsLand(Vector3 position) => LandAt(position) != Sea;
        #endregion

        #region IsMountain - 오르막에서 느려지는 산인지
        /// <param name="position">자리</param>
        public bool IsMountain(Vector3 position) => LandAt(position) == _map.Mountain;
        #endregion

        #region At - 자리의 칸 (지도 밖은 깊은 바다)
        /// <param name="position">자리</param>
        int At(Vector3 position)
        {
            // 칸 번호
            int x = Mathf.FloorToInt((position.x - Area.xMin) / _map.CellSize);
            int z = Mathf.FloorToInt((position.z - Area.yMin) / _map.CellSize);
            return x < 0 || z < 0 || x >= _width || z >= _height ? Sea | (int)GroundKind.DeepWater << 4 : _cells[z * _width + x];
        }
        #endregion
    }
}
