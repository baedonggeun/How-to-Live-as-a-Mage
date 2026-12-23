using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>섬 만들기 창 - 물낯: 바다 한 장, 호수·늪·웅덩이 한 덩어리, 강 한 덩어리, 분화구 용암. 충돌은 없음 (깊은 물에 빠졌는지는 땅 지도로 앎).
    /// 물은 안 비치게 둠: 하늘 화면 마무리가 비치는 것을 그리기 전에 돌아서, 비치면 먼 바다가 안개와 밤에 안 묻힘</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>물 파일에서 분화구 용암을 뜻하는 갈래</summary>
        const int CraterKind = 7;

        /// <summary>물 파일에서 강 마디 하나의 값 수 (동쪽, 북쪽, 물낯 높이, 옆쪽 방향 둘)</summary>
        const int RiverStride = 5;

        /// <summary>강 물낯의 반폭 (m. 둑 안쪽까지 파고들어 가장자리가 안 보임)</summary>
        const float RiverHalf = 15f;

        /// <summary>강 무늬가 한 번 되풀이되는 길이 (m)</summary>
        const float RiverTiling = 10f;

        /// <summary>바다 한 변의 반 (m. 섬 끝의 높은 데서 카메라가 보는 데까지(10km) 봐도 바다 끝이 안 보이게)</summary>
        const float SeaHalf = 15000f;

        /// <summary>안 비치는 빛나는 재질의 그리는 차례 (하늘 화면 마무리 바로 뒤. Mage/Glow 설명 참고)</summary>
        const int GlowQueue = 2501;

        #region LayWater - 물 파일을 읽어 물낯을 깖
        /// <param name="root">에셋을 둘 곳</param>
        void LayWater(string root)
        {
            // 물 파일 값과 읽는 자리
            float[] values = ReadFloats("water.bin");
            int at = 0;
            // 고인 물과 분화구 용암
            MeshEntry still = new(), crater = new();
            for (int body = (int)values[at++]; body > 0; body--)
            {
                // 갈래와 물낯 높이
                int kind = (int)values[at++];
                float level = values[at++];
                for (int rect = (int)values[at++]; rect > 0; rect--, at += 4)
                    AddFlat(kind == CraterKind ? crater : still, values[at], values[at + 1], values[at + 2], values[at + 3], level);
            }

            // 강 둘
            var river = new MeshEntry();
            for (int line = (int)values[at++]; line > 0; line--)
            {
                // 마디 수
                int nodes = (int)values[at++];
                AddRiver(river, values, at, nodes);
                at += nodes * RiverStride;
            }

            // 바다
            var sea = new MeshEntry();
            // 섬 가운데
            float cx = Plan.originX + Plan.cols * Plan.tile / 2f, cz = Plan.originZ + Plan.rows * Plan.tile / 2f;
            AddFlat(sea, cx - SeaHalf, cz - SeaHalf, cx + SeaHalf, cz + SeaHalf, 0f);

            // 물과 용암의 재질
            Material water = EnsureMaterial(root, "Water", "Universal Render Pipeline/Lit", new Color32(41, 107, 143, 255), -1);
            Material lava = EnsureMaterial(root, "Lava", "Mage/Glow", new Color32(230, 82, 20, 255), GlowQueue);
            Place(sea, "Sea", water, root);
            Place(still, "StillWater", water, root);
            Place(river, "River", water, root);
            Place(crater, "CraterLava", lava, root);
        }
        #endregion

        #region AddFlat - 납작한 네모 하나
        /// <param name="draft">넣을 면</param>
        /// <param name="x0">서쪽 끝</param>
        /// <param name="z0">남쪽 끝</param>
        /// <param name="x1">동쪽 끝</param>
        /// <param name="z1">북쪽 끝</param>
        /// <param name="y">높이</param>
        static void AddFlat(MeshEntry draft, float x0, float z0, float x1, float z1, float y) =>
            draft.Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), Vector2.zero);
        #endregion

        #region AddRiver - 가운뎃줄을 따라 띠를 이음 (무늬는 흐르는 쪽으로 이어짐)
        /// <param name="draft">넣을 면</param>
        /// <param name="values">물 파일 값</param>
        /// <param name="at">첫 마디 자리</param>
        /// <param name="nodes">마디 수</param>
        static void AddRiver(MeshEntry draft, float[] values, int at, int nodes)
        {
            // 첫 점 번호와 흘러온 길이
            int start = draft.Points.Count;
            float length = 0f;
            for (int i = 0; i < nodes; i++, at += RiverStride)
            {
                // 가운데와 옆쪽
                Vector3 middle = new(values[at], values[at + 2], values[at + 1]);
                Vector3 side = new Vector3(values[at + 3], 0f, values[at + 4]) * RiverHalf;
                if (i > 0)
                    length += Vector2.Distance(new Vector2(values[at], values[at + 1]), new Vector2(values[at - RiverStride], values[at - RiverStride + 1]));
                draft.Points.Add(middle - side);
                draft.Points.Add(middle + side);
                draft.Uvs.Add(new Vector2(0f, length / RiverTiling));
                draft.Uvs.Add(new Vector2(RiverHalf * 2f / RiverTiling, length / RiverTiling));
                if (i == 0)
                    continue;

                // 앞 마디와 이은 네모 (옆쪽 = 흐르는 쪽의 왼편이라 이 차례가 위를 봄)
                int a = start + (i - 1) * 2;
                foreach (int offset in new[] { 0, 1, 3, 0, 3, 2 })
                    draft.Triangles.Add(a + offset);
            }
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

        #region EnsureMaterial - 한 가지 색 재질 (있으면 그대로 씀: 진짜 물로 바꾼 뒤에 다시 깔아도 안 덮음)
        /// <param name="root">에셋을 둘 곳</param>
        /// <param name="name">이름</param>
        /// <param name="shader">셰이더 이름</param>
        /// <param name="color">색</param>
        /// <param name="queue">그리는 차례 (-1이면 셰이더가 정한 대로)</param>
        static Material EnsureMaterial(string root, string name, string shader, Color color, int queue)
        {
            // 재질 자리
            string path = $"{root}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            return Replace(new Material(Shader.Find(shader)) { color = color, renderQueue = queue }, path);
        }
        #endregion
    }
}
