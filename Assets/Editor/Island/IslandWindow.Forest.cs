using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>섬 만들기 창 - 먼 숲: 128m 칸마다 나무를 여덟 면짜리로 합쳐 물건 하나로 그림. 가까워지면 꺼지고 지형에 심은 나무만 보임. 언덕 위에서는 화면 안 나무 4만 그루가 거의 다 멀리 있어서, 하나하나 고르고 그리면 CPU가 걸리기 때문</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>숲 덩어리 한 칸 (m)</summary>
        const float ForestCell = 128f;

        /// <summary>칸 가운데가 이보다 멀면 덩어리를 켬 (m). 가장 작은 나무가 꺼지는 480m에서 칸 대각선의 반(90m)을 뺀 값이라, 바뀌는 사이에 나무가 빠지는 자리가 안 생김</summary>
        const float ForestFrom = 390f;

        #region LayForest - 지형 한 장의 먼 숲 (면은 지형 에셋 안에 같이 저장)
        /// <param name="terrain">나무를 심은 지형</param>
        /// <param name="root">에셋을 둘 곳</param>
        static void LayForest(Terrain terrain, string root)
        {
            // 이 장의 지형 데이터
            TerrainData data = terrain.terrainData;
            // 나무와 같이 쓰는 재질
            Material material = EnsureTreeMaterial(root);
            foreach (IGrouping<(int x, int z), TreeInstance> cell in data.treeInstances.GroupBy(tree =>
                         ((int)(tree.position.x * data.size.x / ForestCell), (int)(tree.position.z * data.size.z / ForestCell))))
            {
                // 칸의 남서쪽 구석 (지형 장 안에서 잰 자리)
                var corner = new Vector3(cell.Key.x * ForestCell, 0f, cell.Key.z * ForestCell);
                var draft = new MeshEntry();
                foreach (TreeInstance tree in cell)
                    AddClump(draft, Shapes[tree.prototypeIndex], Vector3.Scale(tree.position, data.size) - corner, tree.heightScale, tree.rotation);

                // 합친 면 (이진 파일인 지형 에셋에 넣어야 글자로 풀려 두 배로 커지지 않음)
                Mesh mesh = draft.Build($"Forest_{cell.Key.x}_{cell.Key.z}");
                AssetDatabase.AddObjectToAsset(mesh, data);

                // 씬에 놓는 덩어리 (그림자 없음)
                var renderer = new GameObject(mesh.name, typeof(MeshFilter)).AddComponent<MeshRenderer>();
                renderer.transform.SetParent(terrain.transform, false);
                renderer.transform.localPosition = corner;
                renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;

                // 가까우면 아무것도 안 그리고, 멀면 섬 끝까지 그림
                Vector3 size = mesh.bounds.size;
                var group = renderer.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[]
                {
                    new LOD(ScreenShare(Mathf.Max(size.x, size.y, size.z), ForestFrom), Array.Empty<Renderer>()),
                    new LOD(0f, new Renderer[] { renderer }),
                });
                group.RecalculateBounds();
            }
        }
        #endregion

        #region AddClump - 덩어리 속 나무 한 그루: 위아래로 뾰족한 네모뿔 둘 (고깔 나무는 위만). 옆에서도 위에서도 나무로 보이게 납작한 그림 대신 씀
        /// <param name="draft">넣을 면</param>
        /// <param name="shape">나무 모양</param>
        /// <param name="foot">나무 밑동</param>
        /// <param name="scale">나무 크기</param>
        /// <param name="turn">돌린 각 (라디안)</param>
        static void AddClump(MeshEntry draft, TreeEntry shape, Vector3 foot, float scale, float turn)
        {
            // 첫 점 번호와, 잎 반지름
            int start = draft.Points.Count;
            float width = shape.CrownWidth * Fit(shape.Belly, 4, 0) * scale;
            for (int side = 0; side < 4; side++)
            {
                // 가장 굵은 자리를 도는 각
                float angle = turn + side * Mathf.PI / 2f;
                draft.Points.Add(foot + new Vector3(Mathf.Cos(angle) * width, Mathf.Lerp(shape.CrownFrom, shape.Height, shape.Belly) * scale, Mathf.Sin(angle) * width));
            }

            draft.Points.Add(foot + Vector3.up * (shape.Height * scale));
            draft.Points.Add(foot + Vector3.up * (shape.CrownFrom * scale));
            for (int i = 0; i < 6; i++)
                draft.Uvs.Add(new Vector2((shape.CrownTone + 0.5f) / PaletteSize, 0.5f));

            // 위쪽 네 면, 아래쪽 네 면 (둥근 나무만)
            for (int side = 0; side < 4; side++)
            {
                // 이웃한 두 점
                int a = start + side, b = start + (side + 1) % 4;
                draft.Triangles.AddRange(new[] { a, start + 4, b });
                if (shape.Belly > 0.1f)
                    draft.Triangles.AddRange(new[] { start + 5, a, b });
            }
        }
        #endregion
    }
}
