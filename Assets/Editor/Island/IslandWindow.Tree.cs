using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>섬 만들기 창 - 나무: 다섯 가지 모양(가까이·중간)과 자리. 나무 하나하나는 씬에 안 두고 지형 에셋에 심음. 아주 먼 나무는 숲 덩어리(Forest)가 대신함.
    /// 지형 나무는 한 그루씩 따로 그려지지만(SRP Batcher) 여러 스레드가 나눠 그려서, 가장 빽빽한 자리에서도 메인 스레드 4ms라 직접 묶어 그리지 않음</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>나무 파일에서 한 그루의 값 수 (동쪽, 북쪽, 종류, 크기, 돌린 각)</summary>
        const int TreeStride = 5;

        /// <summary>드라이어드 숲 가장자리에서 이만큼 안에는 지형 나무를 안 심음 (m. 숲의 나무는 씬에 따로 놓여 있음)</summary>
        const float GroveGap = 5f;

        /// <summary>줄기 충돌 반지름 (m, 지금 숲 나무와 같음)</summary>
        const float TrunkRadius = 0.3f;

        /// <summary>가까운 모양을 쓰는 거리 (m, 키 9m 나무 기준. 큰 나무는 더 멀리까지)</summary>
        const float NearTree = 120f;

        /// <summary>나무를 하나하나 그리는 거리 (m, 크기 1인 나무 기준). 그 밖은 숲 덩어리만 보임</summary>
        const float FarTree = 600f;

        /// <summary>카메라 세로 화각 (도). 카메라와 달라지면 위 거리도 달라짐</summary>
        const float ViewAngle = 70f;

        /// <summary>색 점 수 (모든 나무가 재질 하나·색 그림 하나를 같이 씀)</summary>
        const int PaletteSize = 8;

        /// <summary>나무 색: 줄기 셋, 잎 다섯</summary>
        static readonly Color32[] Palette =
        {
            new(94, 70, 48, 255), new(70, 54, 42, 255), new(120, 112, 104, 255), new(74, 104, 48, 255),
            new(54, 78, 40, 255), new(48, 76, 58, 255), new(104, 124, 66, 255), new(92, 84, 70, 255),
        };

        /// <summary>나무 한 종류의 모양 (단순한 모양. 진짜 그림이 오면 프리팹만 바꿈)</summary>
        readonly struct TreeEntry
        {
            /// <summary>프리팹 이름</summary>
            public readonly string Name;

            /// <summary>줄기 높이와 굵기(반지름) (m)</summary>
            public readonly float TrunkHeight, TrunkWidth;

            /// <summary>잎이 시작하는 높이와 나무 전체 높이 (m)</summary>
            public readonly float CrownFrom, Height;

            /// <summary>잎 반지름 (m)</summary>
            public readonly float CrownWidth;

            /// <summary>가장 넓은 데 (0 맨 아래 = 뾰족한 바늘잎나무, 0.5 가운데 = 둥근 나무)</summary>
            public readonly float Belly;

            /// <summary>줄기 색과 잎 색 번호</summary>
            public readonly int TrunkTone, CrownTone;

            #region TreeEntry - 모양 한 벌
            public TreeEntry(string name, float trunkHeight, float trunkWidth, float crownFrom, float height, float crownWidth, float belly, int trunkTone, int crownTone)
            {
                Name = name;
                TrunkHeight = trunkHeight;
                TrunkWidth = trunkWidth;
                CrownFrom = crownFrom;
                Height = height;
                CrownWidth = crownWidth;
                Belly = belly;
                TrunkTone = trunkTone;
                CrownTone = crownTone;
            }
            #endregion
        }

        /// <summary>나무 파일의 종류 번호 차례: 넓은잎나무, 큰 고목, 바늘잎나무, 마른 나무, 버드나무</summary>
        static readonly TreeEntry[] Shapes =
        {
            new("Tree_Broadleaf", 4f, 0.28f, 2.6f, 9f, 2.6f, 0.42f, 0, 3),
            new("Tree_Ancient", 6.5f, 0.6f, 4.2f, 14f, 4.2f, 0.45f, 1, 4),
            new("Tree_Conifer", 3f, 0.24f, 1.6f, 11f, 2f, 0.05f, 1, 5),
            new("Tree_Dead", 6f, 0.24f, 4.6f, 6.6f, 0.7f, 0.5f, 2, 7),
            new("Tree_Willow", 3.4f, 0.4f, 1.4f, 7f, 3.4f, 0.55f, 0, 6),
        };

        #region ReadTrees - 나무 자리를 장마다 묶음 (열린 씬에 놓인 드라이어드 숲과 겹치는 나무는 뺌)
        ILookup<TileEntry, TreeInstance> ReadTrees()
        {
            // 나무 파일 값, 씬에 놓인 숲
            float[] values = ReadFloats("trees.bin");
            GroveController[] groves = FindObjectsByType<GroveController>(FindObjectsSortMode.None);
            return Enumerable.Range(0, values.Length / TreeStride).Where(i => !groves.Any(grove => InGrove(grove, i))).Select(i =>
            {
                // 장 단위로 잰 자리
                float u = (values[i * TreeStride] - Plan.originX) / Plan.tile, v = (values[i * TreeStride + 1] - Plan.originZ) / Plan.tile;
                // 장 번호
                var tile = new TileEntry { x = (int)u, z = (int)v };
                return (tile, tree: new TreeInstance
                {
                    position = new Vector3(u - tile.x, 0f, v - tile.z),
                    prototypeIndex = (int)values[i * TreeStride + 2],
                    widthScale = values[i * TreeStride + 3],
                    heightScale = values[i * TreeStride + 3],
                    rotation = values[i * TreeStride + 4],
                    color = Color.white,
                    lightmapColor = Color.white,
                });
            }).ToLookup(pair => pair.tile, pair => pair.tree);

            // 몇 번째 나무가 그 숲과 겹치는지
            bool InGrove(GroveController grove, int tree) =>
                Vector2.Distance(new Vector2(values[tree * TreeStride], values[tree * TreeStride + 1]), new Vector2(grove.transform.position.x, grove.transform.position.z)) < grove.Radius + GroveGap;
        }
        #endregion

        #region EnsureTrees - 나무 다섯 가지 프리팹 (있으면 그대로 씀: 진짜 나무로 바꾼 뒤에 다시 깔아도 안 덮음)
        /// <param name="root">에셋을 둘 곳</param>
        static TreePrototype[] EnsureTrees(string root)
        {
            // 색 그림과 재질 (모든 나무가 같이 씀)
            Material material = EnsureTreeMaterial(root);
            return Array.ConvertAll(Shapes, shape =>
            {
                // 프리팹 자리
                string path = $"{root}/{shape.Name}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                return new TreePrototype { prefab = prefab != null ? prefab : MakeTree(shape, material, root, path) };
            });
        }
        #endregion

        #region EnsureTreeMaterial - 나무가 같이 쓰는 재질 하나 (있으면 그대로 씀)
        /// <param name="root">에셋을 둘 곳</param>
        static Material EnsureTreeMaterial(string root)
        {
            // 재질 자리
            string path = $"{root}/Trees.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            var texture = new Texture2D(PaletteSize, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(Palette);
            texture.Apply();
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { mainTexture = Replace(texture, $"{root}/Trees_Color.asset") };
            material.SetFloat("_Smoothness", 0f);
            return Replace(material, path);
        }
        #endregion

        #region MakeTree - 나무 프리팹: 가까운 모양·중간 모양·안 그림 (LODGroup), 줄기 충돌
        /// <param name="shape">모양</param>
        /// <param name="material">재질</param>
        /// <param name="root">에셋을 둘 곳</param>
        /// <param name="path">프리팹 자리</param>
        static GameObject MakeTree(TreeEntry shape, Material material, string root, string path)
        {
            // 프리팹 원본 (저장하고 지움)
            var tree = new GameObject(shape.Name);
            // 가까운 모양 (그림자 있음)과 중간 모양 (그림자 없음)
            Renderer near = AddLevel(tree, shape, material, root, "Near", 9, 2, true);
            Renderer middle = AddLevel(tree, shape, material, root, "Middle", 6, 1, false);
            var group = tree.AddComponent<LODGroup>();
            // 모양이 툭 바뀌지 않게 잠깐 겹쳐서 바꿈
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.SetLODs(new[] { new LOD(ScreenShare(9f, NearTree), new[] { near }), new LOD(ScreenShare(shape.Height, FarTree), new[] { middle }) });
            group.RecalculateBounds();
            var trunk = tree.AddComponent<CapsuleCollider>();
            trunk.radius = Mathf.Max(TrunkRadius, shape.TrunkWidth);
            trunk.height = 4f;
            trunk.center = Vector3.up * 2f;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tree, path);
            DestroyImmediate(tree);
            return prefab;
        }
        #endregion

        #region ScreenShare - 이 거리에서 화면 높이의 몇 배로 보이는지 (LODGroup에 넣는 값. 지금 품질의 LOD Bias까지 셈)
        /// <param name="size">크기 (m)</param>
        /// <param name="distance">거리 (m)</param>
        static float ScreenShare(float size, float distance) =>
            size / (2f * Mathf.Tan(ViewAngle / 2f * Mathf.Deg2Rad) * distance) * QualitySettings.lodBias;
        #endregion

        #region AddLevel - 모양 하나를 자식으로
        /// <param name="tree">나무</param>
        /// <param name="shape">모양</param>
        /// <param name="material">재질</param>
        /// <param name="root">에셋을 둘 곳</param>
        /// <param name="level">이름 뒤에 붙는 글</param>
        /// <param name="sides">몇 모로 만들지</param>
        /// <param name="detail">잎의 자세한 정도 (Rings 참고)</param>
        /// <param name="shadow">그림자를 만드는지</param>
        static Renderer AddLevel(GameObject tree, TreeEntry shape, Material material, string root, string level, int sides, int detail, bool shadow)
        {
            var draft = new MeshEntry();
            // 잎 반지름
            float crown = shape.CrownWidth * Fit(shape.Belly, sides, detail);
            AddTube(draft, Mathf.Min(sides, 6), 0f, shape.TrunkHeight, _ => shape.TrunkWidth, new[] { 0f, 1f }, shape.TrunkTone);
            AddTube(draft, sides, shape.CrownFrom, shape.Height, t => crown * Swell(t, shape.Belly), Rings(shape.Belly, detail), shape.CrownTone);
            var renderer = new GameObject(level, typeof(MeshFilter)).AddComponent<MeshRenderer>();
            renderer.transform.SetParent(tree.transform, false);
            renderer.GetComponent<MeshFilter>().sharedMesh = Replace(draft.Build($"{shape.Name}_{level}"), $"{root}/{shape.Name}_{level}.asset");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return renderer;
        }
        #endregion

        #region Swell - 잎의 굵기 (가장 굵은 자리에서 1. 그 자리가 맨 아래에 가까우면 고깔처럼 곧게, 아니면 둥글게 줄어듦)
        /// <param name="t">잎 안에서의 높이 (0~1)</param>
        /// <param name="belly">가장 굵은 자리 (0~1)</param>
        static float Swell(float t, float belly)
        {
            // 가장 굵은 자리에서 끝까지 남은 몫
            float left = Mathf.Clamp01(t < belly ? t / belly : (1f - t) / (1f - belly));
            return belly < 0.1f ? left : Mathf.Sqrt(left);
        }
        #endregion

        #region Rings - 잎의 층 높이 (0~1). 가장 굵은 자리에 층을 꼭 둬서 적은 면으로도 고깔·둥근 모양이 나옴
        /// <param name="belly">가장 굵은 자리 (0~1)</param>
        /// <param name="detail">2 가까운 모양, 1 중간 모양, 0 숲 덩어리 (고깔은 셋이 같음)</param>
        static float[] Rings(float belly, int detail) => belly < 0.1f || detail == 0
            ? new[] { 0f, belly, 1f }
            : detail == 1
                ? new[] { 0f, belly, Mathf.Lerp(belly, 1f, 0.6f), 1f }
                : new[] { 0f, belly / 2f, belly, Mathf.Lerp(belly, 1f, 0.45f), Mathf.Lerp(belly, 1f, 0.8f), 1f };
        #endregion

        #region Fit - 면이 적은 모양의 잎 반지름에 곱할 값 (옆에서 본 넓이를 가까운 모양과 같게. 안 맞추면 멀수록 숲이 성겨 보임)
        /// <param name="belly">가장 굵은 자리 (0~1)</param>
        /// <param name="sides">몇 모</param>
        /// <param name="detail">잎의 자세한 정도 (Rings 참고)</param>
        static float Fit(float belly, int sides, int detail)
        {
            return SideArea(9, 2) / SideArea(sides, detail);

            // 옆에서 본 넓이 (비교에만 써서 단위 없음)
            float SideArea(int corners, int level)
            {
                // 층 높이
                float[] rings = Rings(belly, level);
                // 층마다 더한 넓이
                float sum = 0f;
                for (int i = 1; i < rings.Length; i++)
                    sum += (Swell(rings[i - 1], belly) + Swell(rings[i], belly)) * (rings[i] - rings[i - 1]);
                return sum * corners * Mathf.Sin(Mathf.PI / corners);
            }
        }
        #endregion

        #region AddTube - 층층이 굵기가 다른 통 (줄기·잎)
        /// <param name="draft">넣을 면</param>
        /// <param name="sides">몇 모</param>
        /// <param name="from">아래 높이</param>
        /// <param name="to">위 높이</param>
        /// <param name="width">높이(0~1)마다의 반지름</param>
        /// <param name="rings">층 높이 (0~1, 아래부터)</param>
        /// <param name="tone">색 번호</param>
        static void AddTube(MeshEntry draft, int sides, float from, float to, Func<float, float> width, float[] rings, int tone)
        {
            // 색 그림에서 이 색의 자리
            var uv = new Vector2((tone + 0.5f) / PaletteSize, 0.5f);
            for (int ring = 1; ring < rings.Length; ring++)
            {
                // 이 층의 아래와 위 (0~1)
                float low = rings[ring - 1], high = rings[ring];
                for (int side = 0; side < sides; side++)
                    draft.Quad(Point(side, low), Point(side, high), Point(side + 1, high), Point(side + 1, low), uv);
            }

            // 둘레의 점 하나
            Vector3 Point(int side, float t)
            {
                // 둘레를 도는 각 (위에서 봐서 동쪽 → 북쪽 차례여야 면이 바깥을 봄)
                float angle = side * Mathf.PI * 2f / sides;
                return new Vector3(Mathf.Cos(angle) * width(t), Mathf.Lerp(from, to, t), Mathf.Sin(angle) * width(t));
            }
        }
        #endregion
    }
}
