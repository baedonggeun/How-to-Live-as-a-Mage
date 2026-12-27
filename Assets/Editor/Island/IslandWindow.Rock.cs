using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>섬 만들기 창 - 큰 바위와 쓰러진 거목: 도면의 볼거리 자리에 프리팹을 놓음 (충돌이 있어 놓은 뒤 길찾기를 다시 구움)</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>도면의 볼거리 이름 (놓는 것)</summary>
        const string BoulderSight = "큰 바위", LogSight = "쓰러진 거목";

        /// <summary>바위와 거목을 담는 뿌리 이름</summary>
        const string RocksName = "Rocks";

        /// <summary>큰 바위 모양 수</summary>
        const int BoulderShapes = 4;

        /// <summary>큰 바위 크기 (반지름, m)</summary>
        const float BoulderSmall = 1.7f, BoulderLarge = 3.8f;

        /// <summary>쓰러진 거목의 길이와 밑동 반지름 (m)</summary>
        const float LogLength = 15f, LogWidth = 0.75f;

        /// <summary>가까운 바위 모양을 쓰는 거리와 안 그리는 거리 (m, 반지름 1m 기준. 큰 바위는 더 멀리까지)</summary>
        const float NearRock = 25f, FarRock = 260f;

        #region LayRocks - 볼거리 자리마다 바위와 거목을 놓음 (자리마다 늘 같은 모양·크기·방향)
        /// <param name="root">에셋을 둘 곳</param>
        void LayRocks(string root)
        {
            TerrainLayer rock = EnsureLayers(root)[RockLayer];
            // 바위와 거목의 재질
            Material stone = EnsureMaterial(root, "Rock", "Mage/Rock", material => DressRock(material, root, rock));
            Material wood = EnsureMaterial(root, "Log", "Mage/Rock", material =>
            {
                DressRock(material, root, rock);
                material.color = new Color(0.78f, 0.6f, 0.44f);
                material.SetFloat("_RockSize", 2.2f);
            });
            GameObject[] boulders = Enumerable.Range(0, BoulderShapes).Select(i => EnsurePrefab($"{root}/Rock_{i}.prefab", () => MakeBoulder(i, stone, root))).ToArray();
            GameObject log = EnsurePrefab($"{root}/Log.prefab", () => MakeLog(wood, root));
            // 놓은 것을 담을 뿌리
            Transform rocks = new GameObject(RocksName).transform;
            foreach (SiteEntry site in Plan.sites)
            {
                // 자리마다 정해진 뽑기
                System.Random random = RandomOf(site);
                float turn = (float)random.NextDouble() * 360f;
                if (site.t == BoulderSight)
                {
                    // 크기와, 비탈에서도 안 뜨게 가장 낮은 둘레에 맞춘 높이
                    float size = Mathf.Lerp(BoulderSmall, BoulderLarge, Mathf.Pow((float)random.NextDouble(), 1.4f));
                    float low = Enumerable.Range(0, 8).Min(i => HeightAt(site.x + Mathf.Cos(i * Mathf.PI / 4f) * size * 0.8f, site.z + Mathf.Sin(i * Mathf.PI / 4f) * size * 0.8f));
                    Put(boulders[random.Next(BoulderShapes)], site.id, rocks, new Vector3(site.x, low + size * 0.35f, site.z), Quaternion.Euler(0f, turn, 0f), size);
                }
                else if (site.t == LogSight)
                {
                    // 두 끝의 높이가 가장 비슷한 방향으로 눕힘
                    (Vector3 from, Vector3 to) = Enumerable.Range(0, 12).Select(i => Quaternion.Euler(0f, turn + i * 15f, 0f) * Vector3.forward * (LogLength * 0.4f))
                        .Select(half => (from: OnGround(site.x - half.x, site.z - half.z), to: OnGround(site.x + half.x, site.z + half.z)))
                        .OrderBy(ends => Mathf.Abs(ends.from.y - ends.to.y)).First();
                    Put(log, site.id, rocks, (from + to) / 2f + Vector3.up * (LogWidth * 0.55f), Quaternion.LookRotation(to - from), 1f);
                }
            }

            Note($"바위와 거목 {rocks.childCount}개");
            Vector3 OnGround(float x, float z) => new(x, HeightAt(x, z), z);
        }
        #endregion

        #region RandomOf - 자리마다 정해진 뽑기 (다시 깔아도 같은 값이 나옴)
        /// <param name="site">자리</param>
        static System.Random RandomOf(SiteEntry site) => new(site.id.Aggregate(17, (sum, letter) => unchecked(sum * 31 + letter)));
        #endregion

        #region Put - 프리팹 하나를 놓음 (안 움직이는 것)
        /// <param name="prefab">프리팹</param>
        /// <param name="name">이름 (자리 id)</param>
        /// <param name="parent">담을 뿌리 (프리팹 속이어도 됨)</param>
        /// <param name="at">자리</param>
        /// <param name="turn">방향</param>
        /// <param name="size">크기 배수</param>
        static void Put(GameObject prefab, string name, Transform parent, Vector3 at, Quaternion turn, float size)
        {
            Transform laid = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            laid.name = $"Look_{name}";
            laid.SetPositionAndRotation(at, turn);
            laid.localScale = Vector3.one * size;
        }
        #endregion

        #region EnsurePrefab - 프리팹 하나 (있으면 그대로 씀: 진짜 모양으로 바꾼 뒤에 다시 깔아도 안 덮음)
        /// <param name="path">프리팹 자리</param>
        /// <param name="make">씬에 원본을 만드는 일 (저장하고 지움)</param>
        static GameObject EnsurePrefab(string path, Func<GameObject> make)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                return prefab;

            GameObject made = make();
            prefab = PrefabUtility.SaveAsPrefabAsset(made, path);
            DestroyImmediate(made);
            return prefab;
        }
        #endregion

        #region MakeBoulder - 반지름 1m쯤의 모난 바위: 공을 아무 방향의 평면 여럿으로 깎음
        /// <param name="shape">모양 번호</param>
        /// <param name="material">재질</param>
        /// <param name="root">에셋을 둘 곳</param>
        static GameObject MakeBoulder(int shape, Material material, string root)
        {
            Func<Vector3, Vector3> surface = BoulderSurface(shape);
            Mesh far = Replace(Carve(surface, 4).Build($"Rock_{shape}_4"), $"{root}/Rock_{shape}_Far.asset");
            var boulder = new GameObject($"Rock_{shape}");
            AddLevels(boulder, Replace(Carve(surface, 11).Build($"Rock_{shape}_11"), $"{root}/Rock_{shape}_Near.asset"), far, material, 2f);
            var hit = boulder.AddComponent<MeshCollider>();
            hit.convex = true;
            hit.sharedMesh = far;
            return boulder;
        }
        #endregion

        #region BoulderSurface - 모난 바위의 겉: 가운데에서 본 방향을 넣으면 그쪽 겉의 점. 공을 아무 방향의 평면 여럿으로 깎은 모양
        /// <param name="shape">모양 번호</param>
        static Func<Vector3, Vector3> BoulderSurface(int shape)
        {
            var random = new System.Random(shape * 7 + 3);
            // 깎는 평면 (방향과 가운데에서의 거리), 눌린 정도
            (Vector3 side, float reach)[] cuts = Enumerable.Range(0, 17).Select(_ =>
                (new Vector3(Roll(-1f, 1f), Roll(-0.7f, 1f), Roll(-1f, 1f)).normalized, Roll(0.6f, 0.98f))).ToArray();
            var squash = new Vector3(Roll(0.95f, 1.35f), Roll(0.7f, 1.05f), Roll(0.8f, 1.1f));
            // 이 방향에서 가장 가까운 평면까지
            return side => Vector3.Scale(side * cuts.Where(cut => Vector3.Dot(cut.side, side) > 0.05f).Select(cut => cut.reach / Vector3.Dot(cut.side, side)).Append(1.12f).Min(), squash);

            float Roll(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
        }
        #endregion

        #region Carve - 바위의 겉을 면으로: 정육면체 여섯 면을 잘게 나눠 공으로 부풀린 뒤 겉에 맞춤 (같은 자리의 점은 하나로)
        /// <param name="surface">겉 (방향 → 점)</param>
        /// <param name="parts">정육면체 한 면을 나누는 칸 수</param>
        static MeshEntry Carve(Func<Vector3, Vector3> surface, int parts)
        {
            var draft = new MeshEntry();
            var known = new Dictionary<Vector3Int, int>();
            foreach (Quaternion face in new[] { Quaternion.identity, Quaternion.Euler(90f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f), Quaternion.Euler(180f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f), Quaternion.Euler(0f, 0f, -90f) })
                for (int j = 0; j < parts; j++)
                for (int i = 0; i < parts; i++)
                {
                    // 이 칸의 네 점 (면은 +Y를 봄)
                    int a = Point(i, j), b = Point(i, j + 1), c = Point(i + 1, j + 1), d = Point(i + 1, j);
                    draft.Triangles.AddRange(new[] { a, b, c, a, c, d });

                    int Point(int x, int z)
                    {
                        Vector3 side = (face * new Vector3(x * 2f / parts - 1f, 1f, z * 2f / parts - 1f)).normalized;
                        Vector3Int key = Vector3Int.RoundToInt(side * 1000f);
                        if (known.TryGetValue(key, out int index))
                            return index;

                        draft.Points.Add(surface(side));
                        draft.Uvs.Add(Vector2.zero);
                        return known[key] = draft.Points.Count - 1;
                    }
                }

            return draft;
        }
        #endregion

        #region MakeLog - 누운 거목 (밑동이 굵고 뿌리 쪽이 벌어짐. 앞(+Z)이 우듬지 쪽)
        /// <param name="material">재질</param>
        /// <param name="root">에셋을 둘 곳</param>
        static GameObject MakeLog(Material material, string root)
        {
            var log = new GameObject("Log");
            AddLevels(log, Trunk("Near", 12), Trunk("Far", 6), material, 6f);
            var hit = log.AddComponent<CapsuleCollider>();
            hit.direction = 2;
            hit.radius = LogWidth * 0.85f;
            hit.height = LogLength;
            return log;

            // 세운 통을 만들어 앞으로 눕힘
            Mesh Trunk(string level, int sides)
            {
                var draft = new MeshEntry();
                AddTube(draft, sides, -LogLength / 2f, LogLength / 2f, Width, new[] { 0f, 0.002f, 0.03f, 0.09f, 0.3f, 0.52f, 0.55f, 0.8f, 0.985f, 1f }, 0);
                for (int i = 0; i < draft.Points.Count; i++)
                    draft.Points[i] = Quaternion.Euler(90f, 0f, 0f) * draft.Points[i];
                return Replace(draft.Build($"Log_{level}"), $"{root}/Log_{level}.asset");
            }

            // 밑동에서 잰 자리(0~1)의 반지름: 두 끝은 막힘
            static float Width(float t) => t is <= 0f or >= 1f ? 0f : LogWidth * (Mathf.Lerp(1f, 0.42f, t) + 0.75f * Mathf.Exp(-t * 26f)) * (t is > 0.51f and < 0.54f ? 1.12f : 1f);
        }
        #endregion

        #region AddLevels - 가까운 모양과 먼 모양을 자식으로 붙이고 거리에 따라 바꿈
        /// <param name="parent">붙일 곳</param>
        /// <param name="near">가까운 모양</param>
        /// <param name="far">먼 모양 (그림자는 먼 모양으로도 만듦)</param>
        /// <param name="material">재질</param>
        /// <param name="size">크기 (m)</param>
        static void AddLevels(GameObject parent, Mesh near, Mesh far, Material material, float size)
        {
            var group = parent.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.SetLODs(new[] { new LOD(ScreenShare(size, NearRock * size / 2f), new[] { Level(near) }), new LOD(ScreenShare(size, FarRock * size / 2f), new[] { Level(far) }) });
            group.RecalculateBounds();

            Renderer Level(Mesh mesh)
            {
                var renderer = new GameObject(mesh.name, typeof(MeshFilter)).AddComponent<MeshRenderer>();
                renderer.transform.SetParent(parent.transform, false);
                renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                return renderer;
            }
        }
        #endregion
    }
}
