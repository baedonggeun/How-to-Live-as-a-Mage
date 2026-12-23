using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>섬 만들기 창 - 면 만들기 (나무와 숲 덩어리가 같이 씀)</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>만드는 중인 면</summary>
        sealed class MeshEntry
        {
            /// <summary>점</summary>
            public readonly List<Vector3> Points = new();

            /// <summary>무늬 자리</summary>
            public readonly List<Vector2> Uvs = new();

            /// <summary>점마다 더 넘길 값 넷 (김의 크기 같은 것. 없으면 비움)</summary>
            public readonly List<Vector4> Extras = new();

            /// <summary>세모 (점 번호 셋씩)</summary>
            public readonly List<int> Triangles = new();

            #region Quad - 네모 하나 (왼아래 → 왼위 → 오른위 → 오른아래 차례면 위를 봄)
            /// <param name="a">첫 점</param>
            /// <param name="b">둘째 점</param>
            /// <param name="c">셋째 점</param>
            /// <param name="d">넷째 점</param>
            /// <param name="uv">네 점이 같이 쓰는 무늬 자리</param>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv)
            {
                // 첫 점 번호
                int start = Points.Count;
                foreach (Vector3 point in new[] { a, b, c, d })
                {
                    Points.Add(point);
                    Uvs.Add(uv);
                }

                foreach (int offset in new[] { 0, 1, 2, 0, 2, 3 })
                    Triangles.Add(start + offset);
            }
            #endregion

            #region Build - 면 에셋으로
            /// <param name="name">이름</param>
            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = Points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(Points);
                mesh.SetUVs(0, Uvs);
                if (Extras.Count > 0)
                    mesh.SetUVs(1, Extras);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
            #endregion
        }
    }
}
