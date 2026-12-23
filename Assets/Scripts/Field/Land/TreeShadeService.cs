using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>나무 그늘 캡슐 (MonoBehaviour 아님. FieldState가 만듦): 지형에 심긴 나무의 자리와 가지 너비를 한 번 읽어 두고, 어떤 자리 위를 나뭇가지가 가리는지 답함 (하늘에서 못 내려오는 곳)</summary>
    public sealed class TreeShadeService
    {
        /// <summary>칸 한 변 (m. 가장 넓은 가지보다 넓어야 함)</summary>
        const float CellSize = 16f;

        /// <summary>가지가 하늘을 가리는 데 (잎 덩어리 너비에서 이만큼. 가장자리는 성김)</summary>
        const float LeafShare = 0.8f;

        /// <summary>칸이 시작하는 자리 (x·z)</summary>
        readonly Vector2 _origin;

        /// <summary>한 줄의 칸 수</summary>
        readonly int _columns;

        /// <summary>칸마다 나무가 시작하는 번호 (끝에 하나 더)</summary>
        readonly int[] _starts;

        /// <summary>나무 (칸 차례. x·z 자리, 가지 반지름)</summary>
        readonly Vector3[] _trees;

        #region TreeShadeService - 지형 장들의 나무를 읽어 칸마다 모아 둠
        /// <param name="tiles">지형 장들</param>
        public TreeShadeService(IReadOnlyList<Terrain> tiles)
        {
            if (tiles == null) throw new ArgumentNullException(nameof(tiles));
            // 읽은 나무, 가장 낮은 자리와 가장 높은 자리
            var found = new List<Vector3>();
            Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
            foreach (Terrain tile in tiles)
            {
                TerrainData land = tile.terrainData;
                Vector3 corner = tile.transform.position, size = land.size;
                float[] reaches = Array.ConvertAll(land.treePrototypes, ReachOf);
                foreach (TreeInstance tree in land.treeInstances)
                {
                    var at = new Vector2(corner.x + tree.position.x * size.x, corner.z + tree.position.z * size.z);
                    found.Add(new Vector3(at.x, at.y, reaches[tree.prototypeIndex] * tree.widthScale));
                    low = Vector2.Min(low, at);
                    high = Vector2.Max(high, at);
                }
            }
            _trees = new Vector3[found.Count];
            _origin = found.Count > 0 ? low : Vector2.zero;
            _columns = found.Count > 0 ? Mathf.FloorToInt((high.x - low.x) / CellSize) + 1 : 1;
            int rows = found.Count > 0 ? Mathf.FloorToInt((high.y - low.y) / CellSize) + 1 : 1;
            _starts = new int[_columns * rows + 1];
            // 칸마다 세고, 앞 칸까지의 합을 시작 번호로
            foreach (Vector3 tree in found) _starts[CellOf(tree.x, tree.y) + 1]++;
            for (int i = 1; i < _starts.Length; i++) _starts[i] += _starts[i - 1];
            // 칸마다 다음에 채울 번호
            var next = (int[])_starts.Clone();
            foreach (Vector3 tree in found) _trees[next[CellOf(tree.x, tree.y)]++] = tree;
        }
        #endregion

        #region Covers - 그 자리 위를 나뭇가지가 가리는지
        /// <param name="point">볼 자리</param>
        public bool Covers(Vector3 point)
        {
            // 그 자리의 칸
            int column = Mathf.FloorToInt((point.x - _origin.x) / CellSize), row = Mathf.FloorToInt((point.z - _origin.y) / CellSize), rows = (_starts.Length - 1) / _columns;
            for (int z = Mathf.Max(0, row - 1); z <= Mathf.Min(rows - 1, row + 1); z++)
                for (int x = Mathf.Max(0, column - 1); x <= Mathf.Min(_columns - 1, column + 1); x++)
                    for (int i = _starts[z * _columns + x]; i < _starts[z * _columns + x + 1]; i++)
                        if (new Vector2(_trees[i].x - point.x, _trees[i].y - point.z).sqrMagnitude <= _trees[i].z * _trees[i].z) return true;
            return false;
        }
        #endregion

        #region CellOf - 그 자리의 칸 번호
        /// <param name="x">자리 x</param>
        /// <param name="z">자리 z</param>
        int CellOf(float x, float z) => Mathf.FloorToInt((z - _origin.y) / CellSize) * _columns + Mathf.FloorToInt((x - _origin.x) / CellSize);
        #endregion

        #region ReachOf - 나무 종류의 가지 반지름 (m, 크기 배수 1일 때)
        /// <param name="kind">나무 종류</param>
        static float ReachOf(TreePrototype kind)
        {
            // 나무 모양
            Bounds shape = kind.prefab.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
            return Mathf.Max(shape.extents.x, shape.extents.z) * LeafShare;
        }
        #endregion
    }
}
