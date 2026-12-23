using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>섬 만들기 창 - 물낯: 바다 한 장, 호수·늪·웅덩이 한 덩어리, 강 한 덩어리, 분화구 용암. 충돌은 없음 (깊은 물에 빠졌는지는 땅 지도로 앎)</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>물 파일에서 분화구 용암을 뜻하는 갈래</summary>
        const int CraterKind = 7;

        /// <summary>강 물낯의 반폭 (m. 둑 안쪽까지 파고들어 가장자리가 안 보임)</summary>
        const float RiverHalf = 15f;

        /// <summary>강 가운데에서 물가까지 (m. 여기서부터 둑이 오름)</summary>
        const float RiverEdge = 12f;

        /// <summary>강 면을 나누는 간격 (m, 흐르는 쪽)</summary>
        const float RiverStep = 3f;

        /// <summary>강 면을 너비로 나눈 점 수</summary>
        const int RiverColumns = 11;

        /// <summary>물낯보다 높은 강바닥을 덮는 물의 두께 (m. 가파른 데의 급류)</summary>
        const float RiverSkin = 0.25f;

        /// <summary>바다 한 변의 반 (m. 섬 끝의 높은 데서 카메라가 보는 데까지(10km) 봐도 바다 끝이 안 보이게)</summary>
        const float SeaHalf = 15000f;

        /// <summary>고인 물 하나 (물 파일)</summary>
        sealed class PoolEntry
        {
            /// <summary>갈래 (4 = 늪과 온천, 7 = 분화구 용암)</summary>
            public int Kind;

            /// <summary>물낯 높이 (m)</summary>
            public float Level;

            /// <summary>물낯을 이루는 네모들 (x = 동쪽, y = 북쪽)</summary>
            public Rect[] Parts;
        }

        #region ReadWater - 물 파일: 고인 물과 분화구 용암, 강마다의 마디(물낯 가운데와 옆쪽 방향)
        (PoolEntry[] pools, (Vector3 middle, Vector3 side)[][] rivers) ReadWater()
        {
            // 파일 값과 읽는 자리
            float[] values = ReadFloats("water.bin");
            int at = 0;
            var pools = new PoolEntry[(int)values[at++]];
            for (int i = 0; i < pools.Length; i++)
            {
                pools[i] = new PoolEntry { Kind = (int)values[at++], Level = values[at++], Parts = new Rect[(int)values[at++]] };
                for (int part = 0; part < pools[i].Parts.Length; part++, at += 4)
                    pools[i].Parts[part] = Rect.MinMaxRect(values[at], values[at + 1], values[at + 2], values[at + 3]);
            }

            var rivers = new (Vector3 middle, Vector3 side)[(int)values[at++]][];
            for (int i = 0; i < rivers.Length; i++)
            {
                rivers[i] = new (Vector3 middle, Vector3 side)[(int)values[at++]];
                // 마디 하나 = 동쪽, 북쪽, 물낯 높이, 옆쪽 방향 둘
                for (int node = 0; node < rivers[i].Length; node++, at += 5)
                    rivers[i][node] = (new Vector3(values[at], values[at + 2], values[at + 1]), new Vector3(values[at + 3], 0f, values[at + 4]));
            }

            return (pools, rivers);
        }
        #endregion

        #region LayWater - 물낯과 김을 깖
        /// <param name="root">에셋을 둘 곳</param>
        void LayWater(string root)
        {
            (PoolEntry[] pools, (Vector3 middle, Vector3 side)[][] rivers) = ReadWater();
            // 고인 물, 분화구 용암, 강 둘, 바다
            MeshEntry still = new(), crater = new(), river = new(), sea = new();
            foreach (PoolEntry pool in pools)
            foreach (Rect part in pool.Parts)
                AddFlat(pool.Kind == CraterKind ? crater : still, part, pool.Level);
            foreach ((Vector3 middle, Vector3 side)[] nodes in rivers)
                AddRiver(river, nodes);
            // 섬 가운데
            var center = new Vector2(Plan.originX + Plan.cols * Plan.tile / 2f, Plan.originZ + Plan.rows * Plan.tile / 2f);
            AddFlat(sea, new Rect(center - Vector2.one * SeaHalf, Vector2.one * (SeaHalf * 2f)), 0f);

            // 바다는 물결이 크고 푸르며, 고인 물은 잔잔하고 탁하고, 강은 맑고 빠름
            Place(sea, "Sea", EnsureWater(root, "Water_Sea", new Color(0.13f, 0.34f, 0.42f), new Vector4(0.42f, 0.11f, 0.08f), 0.42f, 13f, 0.45f), root);
            Place(still, "StillWater", EnsureWater(root, "Water_Still", new Color(0.24f, 0.32f, 0.24f), new Vector4(0.75f, 0.42f, 0.5f), 0.1f, 5f, 0.03f), root);
            Place(river, "River", EnsureWater(root, "Water_River", new Color(0.26f, 0.42f, 0.42f), new Vector4(0.55f, 0.24f, 0.2f), 0.4f, 6f, 0.1f, true), root);
            Place(crater, "CraterLava", EnsureMaterial(root, "Lava", "Mage/Lava", material => material.SetTexture("_NoiseTex", EnsureNoise(root))), root);
            LaySteam(pools, rivers, root);
        }
        #endregion

        #region AddFlat - 납작한 네모 하나
        /// <param name="draft">넣을 면</param>
        /// <param name="part">네모 (x = 동쪽, y = 북쪽)</param>
        /// <param name="y">높이</param>
        static void AddFlat(MeshEntry draft, Rect part, float y) =>
            draft.Quad(new Vector3(part.xMin, y, part.yMin), new Vector3(part.xMin, y, part.yMax), new Vector3(part.xMax, y, part.yMax), new Vector3(part.xMax, y, part.yMin), Vector2.zero);
        #endregion

        #region AddRiver - 가운뎃줄을 따라 촘촘한 면을 이음 (무늬 자리 = 가로와 흘러온 길이, m). 가파른 데서 물낯 위로 나온 강바닥은 얇은 물로 덮음
        /// <param name="draft">넣을 면</param>
        /// <param name="nodes">마디 (물낯 가운데와 옆쪽 방향)</param>
        void AddRiver(MeshEntry draft, (Vector3 middle, Vector3 side)[] nodes)
        {
            // 줄마다의 가운데, 옆쪽, 흘러온 길이
            var rows = new List<(Vector3 middle, Vector3 side, float length)>();
            float length = 0f;
            for (int i = 1; i < nodes.Length; i++)
            {
                (Vector3 from, Vector3 sideFrom) = nodes[i - 1];
                (Vector3 to, Vector3 sideTo) = nodes[i];
                // 마디 사이의 길이와 나누는 수
                float gap = new Vector2(to.x - from.x, to.z - from.z).magnitude;
                int parts = Mathf.Max(1, Mathf.RoundToInt(gap / RiverStep));
                for (int p = 0; p < (i == nodes.Length - 1 ? parts + 1 : parts); p++)
                    rows.Add((Vector3.Lerp(from, to, (float)p / parts), Vector3.Lerp(sideFrom, sideTo, (float)p / parts).normalized, length + gap * p / parts));
                length += gap;
            }

            // 점마다 가장 낮은 물 높이와, 이웃과 고르게 맞춘 높이
            var floor = new float[rows.Count, RiverColumns];
            for (int r = 0; r < rows.Count; r++)
            for (int c = 0; c < RiverColumns; c++)
            {
                // 가운데에서 떨어진 거리와 그 자리의 땅
                float offset = Offset(c);
                Vector3 place = rows[r].middle + rows[r].side * offset;
                float ground = HeightAt(place.x, place.z);
                // 물가 밖은 둑 속에 묻음 (비탈 바깥쪽이 공중에 안 뜨게)
                floor[r, c] = Mathf.Abs(offset) < RiverEdge ? Mathf.Max(place.y, ground + RiverSkin) : Mathf.Min(place.y, ground - RiverSkin);
            }

            float[,] height = (float[,])floor.Clone();
            for (int pass = 0; pass < 4; pass++)
            {
                // 앞 차례의 높이
                var last = (float[,])height.Clone();
                for (int r = 1; r < rows.Count - 1; r++)
                for (int c = 1; c < RiverColumns - 1; c++)
                    if (Mathf.Abs(Offset(c)) < RiverEdge)
                        height[r, c] = Mathf.Max(floor[r, c], (last[r - 1, c] + last[r + 1, c] + last[r, c - 1] + last[r, c + 1] + 2f * last[r, c]) / 6f);
            }

            // 첫 점 번호
            int start = draft.Points.Count;
            for (int r = 0; r < rows.Count; r++)
            for (int c = 0; c < RiverColumns; c++)
            {
                Vector3 place = rows[r].middle + rows[r].side * Offset(c);
                draft.Points.Add(new Vector3(place.x, height[r, c], place.z));
                draft.Uvs.Add(new Vector2(Offset(c), rows[r].length));
                if (r == 0 || c == 0)
                    continue;

                // 앞줄과 이은 네모 (옆쪽 = 흐르는 쪽의 왼편이라 이 차례가 위를 봄)
                int a = start + (r - 1) * RiverColumns + c - 1;
                foreach (int offset in new[] { 0, 1, RiverColumns + 1, 0, RiverColumns + 1, RiverColumns })
                    draft.Triangles.Add(a + offset);
            }

            // 가운데에서 떨어진 거리 (m)
            static float Offset(int column) => Mathf.Lerp(-RiverHalf, RiverHalf, column / (RiverColumns - 1f));
        }
        #endregion

        #region CraterMiddle - 분화구 용암의 가운데 (동쪽, 북쪽)
        Vector2 CraterMiddle()
        {
            Rect[] parts = ReadWater().pools.First(p => p.Kind == CraterKind).Parts;
            return new Vector2(parts.Min(p => p.xMin) + parts.Max(p => p.xMax), parts.Min(p => p.yMin) + parts.Max(p => p.yMax)) / 2f;
        }
        #endregion

        #region Place - 면을 저장하고 씬에 놓음 (그림자 없음)
        /// <param name="draft">면</param>
        /// <param name="name">이름</param>
        /// <param name="material">재질</param>
        /// <param name="root">에셋을 둘 곳</param>
        static void Place(MeshEntry draft, string name, Material material, string root)
        {
            var renderer = new GameObject(name, typeof(MeshFilter)).AddComponent<MeshRenderer>();
            renderer.GetComponent<MeshFilter>().sharedMesh = Replace(draft.Build(name), $"{root}/{name}.asset");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        #endregion

        #region EnsureWater - 물 재질 (Mage/Water)
        /// <param name="root">에셋을 둘 곳</param>
        /// <param name="name">이름</param>
        /// <param name="color">깊은 물색</param>
        /// <param name="murk">1m마다 흡수되는 빛 (빨강, 초록, 파랑)</param>
        /// <param name="wave">물결 세기</param>
        /// <param name="size">물결 크기 (m)</param>
        /// <param name="foam">물가 거품 너비 (m, 물 깊이로 잼)</param>
        /// <param name="flows">흐르는 물인지</param>
        static Material EnsureWater(string root, string name, Color color, Vector4 murk, float wave, float size, float foam, bool flows = false) =>
            EnsureMaterial(root, name, "Mage/Water", material =>
            {
                material.color = color;
                material.SetVector("_Murk", murk);
                material.SetFloat("_Wave", wave);
                material.SetFloat("_WaveSize", size);
                material.SetFloat("_Foam", foam);
                material.SetFloat("_Flow", flows ? 1f : 0f);
                material.SetTexture("_NoiseTex", EnsureNoise(root));
                if (flows)
                    material.EnableKeyword("_FLOW");
            });
        #endregion

        #region EnsureMaterial - 재질 하나 (있으면 그대로 씀: 손으로 고친 값을 다시 깔아도 안 덮음)
        /// <param name="root">에셋을 둘 곳</param>
        /// <param name="name">이름</param>
        /// <param name="shader">셰이더 이름</param>
        /// <param name="dress">새로 만들 때 값을 넣는 일</param>
        static Material EnsureMaterial(string root, string name, string shader, Action<Material> dress)
        {
            // 재질 자리
            string path = $"{root}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(Shader.Find(shader));
            dress(material);
            return Replace(material, path);
        }
        #endregion
    }
}
