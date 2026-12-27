using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 자원 군락 놓기: 도면의 자원 자리마다 그 종류의 모양을 여럿 놓음 (모양만 있고 줍기는 없음). 놓은 것은 다 묶음 프리팹 하나에 담겨서, 다시 놓아도 씬 파일은 안 바뀜.
    /// 빛버섯은 밤 불빛(NightLights)에 이미 있어 자리만 적음</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>놓은 자원을 다 담는 묶음 프리팹 (씬에 하나)</summary>
        const string ResourceBundle = IslandRoot + "/ResourceSites.prefab";

        /// <summary>종류마다의 프리팹을 두는 곳. 같은 이름의 파일을 진짜 모양으로 갈면 섬에서도 바뀌고, 다시 놓아도 안 덮음</summary>
        const string ResourcePrefabs = "Assets/Prefabs/World/Resource";

        /// <summary>놓을 데를 찾아보는 수</summary>
        const int SpotTries = 400;

        /// <summary>땅의 기울기를 재는 거리 (m)</summary>
        const float SpotSlope = 0.7f;

        /// <summary>조개를 두는 물의 깊이 (m). 다 잠기되 물낯 바로 밑이라 물가에서 보이는 깊이</summary>
        const float SunkShallow = 0.9f, SunkDeep = 1.3f;

        /// <summary>물이 가까운지 보는 거리 (m, 버드나무)</summary>
        const float ShoreSight = 14f;

        /// <summary>절벽 꽃이 도면 자리에서 벼랑을 찾는 거리와, 조개가 물가를 찾는 거리 (m)</summary>
        const int CliffSight = 14, LandSight = 20;

        /// <summary>벼랑으로 치는 비탈 (도). 이보다 가파르면 꽃이 땅에 안 붙음</summary>
        const float CliffLow = 35f, CliffHigh = 60f;

        /// <summary>자원을 땅에 놓는 법</summary>
        enum LieKind
        {
            /// <summary>땅의 기울기를 따라 (꽃밭, 버섯, 덤불, 광맥, 결정)</summary>
            Lean,

            /// <summary>곧게 (나무, 구덩이)</summary>
            Upright,

            /// <summary>곧게, 물에 가까운 데 (버드나무)</summary>
            Shore,

            /// <summary>땅의 기울기를 따라, 가까운 벼랑의 가파른 데 (절벽 꽃)</summary>
            Cliff,

            /// <summary>물 밑에, 가까운 물가를 보게 (검은 진주)</summary>
            Sunk,
        }

        /// <summary>자원 한 종류를 놓는 법 (수와 거리와 크기는 임시)</summary>
        sealed class ClusterEntry
        {
            /// <summary>종류 이름 (도면)</summary>
            public string Kind;

            /// <summary>프리팹 이름</summary>
            public string Name;

            /// <summary>임시 모양 만들기 (프리팹 이름, 종류 이름)</summary>
            public Func<string, string, GameObject> Make;

            /// <summary>놓는 법</summary>
            public LieKind Lie;

            /// <summary>한 군락에 놓는 수 (0 = 자리만 적음)</summary>
            public int Count;

            /// <summary>가운데에서 가장 먼 것까지의 거리와 놓는 것끼리의 거리 (m)</summary>
            public float Reach, Gap;

            /// <summary>숲의 나무에서 떨어지는 거리 (m)</summary>
            public float Clear = 1.2f;

            /// <summary>가운데 것과 나머지의 크기 (배)</summary>
            public float First = 1f, Rest = 1f;

            /// <summary>곧게 서는 것의 밑동 반지름 (m, 크기 1 기준). 이 둘레의 가장 낮은 땅까지 밑이 닿게 놓음</summary>
            public float Foot = 0.5f;

            /// <summary>가운데에 따로 하나 놓는 것 (없으면 null. 만드라고라의 큰 나무)</summary>
            public Func<GameObject> Middle;
        }

        /// <summary>자원 스물여덟 종류 (기획 노트의 차례 = 디버그 패널의 종류 번호)</summary>
        static readonly ClusterEntry[] Clusters =
        {
            new() { Kind = "톱풀", Name = "Yarrow", Make = MakeYarrow, Count = 6, Reach = 3.2f, Gap = 1.7f },
            new() { Kind = "마편초", Name = "Verbena", Make = MakeVerbena, Count = 6, Reach = 3.2f, Gap = 1.7f },
            new() { Kind = "달맞이꽃", Name = "EveningPrimrose", Make = MakeEveningPrimrose, Count = 6, Reach = 3.2f, Gap = 1.7f },
            new() { Kind = "투구꽃", Name = "Aconite", Make = MakeAconite, Count = 6, Reach = 3.2f, Gap = 1.7f },
            new() { Kind = "곰보버섯", Name = "Morel", Make = MakeMorel, Count = 5, Reach = 2.8f, Gap = 1.5f },
            new() { Kind = "먹물버섯", Name = "InkCap", Make = MakeInkCap, Count = 5, Reach = 2.8f, Gap = 1.5f },
            new() { Kind = "빛버섯" },
            new() { Kind = "사과나무", Name = "AppleTree", Make = MakeAppleTree, Lie = LieKind.Upright, Count = 4, Reach = 8f, Gap = 5.4f, Clear = 3.4f, Foot = 0.35f },
            new() { Kind = "참나무", Name = "Oak", Make = MakeOak, Lie = LieKind.Upright, Count = 3, Reach = 11f, Gap = 9.5f, Clear = 3.4f, Foot = 1.2f },
            new() { Kind = "버드나무", Name = "Willow", Make = MakeWillow, Lie = LieKind.Shore, Count = 3, Reach = 9f, Gap = 6.5f, Clear = 3.4f, Foot = 0.6f },
            new() { Kind = "산딸기", Name = "Raspberry", Make = MakeRaspberry, Count = 5, Reach = 3.4f, Gap = 2f },
            new() { Kind = "블루베리", Name = "Blueberry", Make = MakeBlueberry, Count = 6, Reach = 3.2f, Gap = 1.6f },
            new() { Kind = "황금딸기", Name = "GoldenRaspberry", Make = MakeGoldenRaspberry, Count = 5, Reach = 3.4f, Gap = 2f },
            new() { Kind = "철광맥", Name = "IronVein", Make = MakeIronVein, Count = 4, Reach = 4.4f, Gap = 2.7f, Clear = 2.8f, First = 1.7f, Rest = 0.85f },
            new() { Kind = "홍옥 광맥", Name = "RubyVein", Make = MakeRubyVein, Count = 4, Reach = 4.4f, Gap = 2.7f, Clear = 2.8f, First = 1.7f, Rest = 0.85f },
            new() { Kind = "청옥 광맥", Name = "SapphireVein", Make = MakeSapphireVein, Count = 4, Reach = 4.4f, Gap = 2.7f, Clear = 2.8f, First = 1.7f, Rest = 0.85f },
            new() { Kind = "황옥 광맥", Name = "TopazVein", Make = MakeTopazVein, Count = 4, Reach = 4.4f, Gap = 2.7f, Clear = 2.8f, First = 1.7f, Rest = 0.85f },
            new() { Kind = "옅은 마력 결정", Name = "PaleManaCrystal", Make = MakePaleManaCrystal, Count = 5, Reach = 3.4f, Gap = 2f },
            new() { Kind = "짙은 마력 결정", Name = "DeepManaCrystal", Make = MakeDeepManaCrystal, Count = 4, Reach = 4f, Gap = 2.8f },
            new() { Kind = "맑은 마력 결정", Name = "ClearManaCrystal", Make = MakeClearManaCrystal, Count = 4, Reach = 3.2f, Gap = 2f, First = 1.25f, Rest = 0.8f },
            new() { Kind = "불씨꽃", Name = "EmberFlower", Make = MakeEmberFlower, Lie = LieKind.Cliff, Count = 8, Reach = 7f, Gap = 1.6f },
            new() { Kind = "초롱꽃", Name = "Bellflower", Make = MakeBellflower, Lie = LieKind.Cliff, Count = 8, Reach = 7f, Gap = 1.6f },
            new() { Kind = "바람꽃", Name = "Windflower", Make = MakeWindflower, Lie = LieKind.Cliff, Count = 8, Reach = 7f, Gap = 1.6f },
            new() { Kind = "만드라고라", Name = "Mandragora", Make = MakeMandragora, Count = 7, Reach = 3.8f, Gap = 1.5f, Middle = MakeMandragoraTree },
            new() { Kind = "거미 비단", Name = "SpiderSilk", Make = MakeSpiderSilk, Count = 4, Reach = 3.4f, Gap = 2.4f },
            new() { Kind = "벼락 맞은 나무", Name = "StruckTree", Make = MakeStruckTree, Lie = LieKind.Upright, Count = 1, Clear = 3.4f, Foot = 1.8f },
            new() { Kind = "검은 진주", Name = "BlackPearl", Make = MakeBlackPearl, Lie = LieKind.Sunk, Count = 3, Reach = 17f, Gap = 2.4f, First = 0.9f, Rest = 0.8f },
            new() { Kind = "별똥돌", Name = "StarStone", Make = MakeStarStone, Lie = LieKind.Upright, Count = 1, Clear = 5f, Foot = 3.5f },
        };

        /// <summary>장 번호 → 지형 (자원을 놓는 동안만 씀. 땅 높이를 수십만 번 물어서 이름으로 안 찾음)</summary>
        Dictionary<Vector2Int, Terrain> _terrains;

        #region LayResources - 묶음 프리팹 안의 군락을 지우고 도면 자리마다 다시 놓음 (자리마다 늘 같은 모습). 씬에 묶음이 없으면 놓음
        void LayResources()
        {
            EnsureFolder(ResourcePrefabs);
            EnsureFolder(ResourceArt);
            GameObject bundle = EnsurePrefab(ResourceBundle, () => new GameObject("ResourceSites", typeof(ResourceController)));
            if (FindFirstObjectByType<ResourceController>() == null)
                PrefabUtility.InstantiatePrefab(bundle);
            _terrains = Terrain.activeTerrains.ToDictionary(t => TileOf(t.transform.position.x + 1f, t.transform.position.z + 1f));
            // 숲의 나무 (장마다)와 물
            ILookup<Vector2Int, Vector2> trees = _terrains.SelectMany(pair => pair.Value.terrainData.treeInstances.Select(tree =>
                (pair.Key, spot: new Vector2(pair.Value.transform.position.x, pair.Value.transform.position.z) + new Vector2(tree.position.x, tree.position.z) * Plan.tile))).ToLookup(pair => pair.Key, pair => pair.spot);
            (PoolEntry[] pools, (Vector3 middle, Vector3 side)[][] rivers) = ReadWater();
            Vector3[] nodes = rivers.SelectMany(river => river.Select(node => node.middle)).ToArray();
            Dictionary<string, (string portal, int candidate)> doors = ReadDoors();
            // 자리와 놓은 군락
            SiteEntry[] sites = Plan.sites.Where(site => site.k == "resource").ToArray();
            var laid = new List<ResourceView>();
            using (var scope = new PrefabUtility.EditPrefabContentsScope(ResourceBundle))
            {
                Transform root = scope.prefabContentsRoot.transform;
                foreach (Transform old in root.Cast<Transform>().ToArray())
                    DestroyImmediate(old.gameObject);
                foreach (ClusterEntry cluster in Clusters)
                {
                    GameObject prefab = cluster.Count > 0 ? EnsurePrefab($"{ResourcePrefabs}/{cluster.Name}.prefab", () => cluster.Make(cluster.Name, cluster.Kind)) : null;
                    GameObject middle = cluster.Middle != null ? EnsurePrefab($"{ResourcePrefabs}/{cluster.Name}Tree.prefab", cluster.Middle) : null;
                    foreach (SiteEntry site in sites.Where(s => s.t == cluster.Kind))
                    {
                        ResourceView group = LayCluster(cluster, site, root, prefab, middle, trees, pools, nodes);
                        Label(group, cluster.Kind, doors.TryGetValue(site.id, out var door) ? door : ("", 0));
                        laid.Add(group);
                    }
                }

                var fields = new SerializedObject(root.GetComponent<ResourceController>());
                Fill(fields.FindProperty("_sites"), laid.ToArray());
                fields.ApplyModifiedPropertiesWithoutUndo();
                Note($"자원 군락 {laid.Count}/{sites.Length}곳 (차원문에 딸린 것 {doors.Count}곳), 놓은 모양 {laid.Sum(group => group.transform.childCount)}개");
            }

            _terrains = null;
        }
        #endregion

        #region ReadDoors - 차원문에 딸린 자원 자리 → 차원문 id와 몇째 후보인지. 도면 파일의 portal 칸(후보 번호)을 씬의 차원문 후보와 맞춤
        Dictionary<string, (string portal, int candidate)> ReadDoors()
        {
            // 차원문 후보 (도면 차례)
            string[] spots = Plan.sites.Where(site => site.k == "portal").Select(site => site.id).ToArray();
            // 후보 자리 이름 → 차원문 id와 몇째
            Dictionary<string, (string portal, int candidate)> doors = FindObjectsByType<PortalView>(FindObjectsSortMode.None).SelectMany(portal => portal.Sites.Select((spot, i) => (spot.name, door: (portal.Id, i)))).ToDictionary(pair => pair.name, pair => pair.door, StringComparer.Ordinal);
            // JsonUtility는 없는 칸을 0으로 읽어 0번 후보와 안 갈리므로 글에서 바로 찾음
            return Regex.Matches(File.ReadAllText(Path.Combine(_folder, "island.json")), "\"id\":\"(\\w+)\"[^}]*\"portal\":(\\d+)").ToDictionary(match => match.Groups[1].Value, match => doors[spots[int.Parse(match.Groups[2].Value)]], StringComparer.Ordinal);
        }
        #endregion

        #region LayCluster - 군락 하나: 가운데부터 빈 데를 골라 하나씩 놓음
        /// <param name="cluster">놓는 법</param>
        /// <param name="site">도면 자리</param>
        /// <param name="root">묶음 프리팹의 뿌리</param>
        /// <param name="prefab">놓을 프리팹</param>
        /// <param name="middle">가운데에 따로 놓을 프리팹 (없으면 null)</param>
        /// <param name="woods">숲의 나무 (장마다)</param>
        /// <param name="waters">고인 물</param>
        /// <param name="flows">강마다의 물낯 가운데</param>
        ResourceView LayCluster(ClusterEntry cluster, SiteEntry site, Transform root, GameObject prefab, GameObject middle, ILookup<Vector2Int, Vector2> woods, PoolEntry[] waters, Vector3[] flows)
        {
            System.Random random = RandomOf(site);
            // 군락의 가운데 (절벽 꽃은 도면 자리에서 가장 가까운 벼랑)
            var heart = new Vector2(site.x, site.z);
            if (cluster.Lie == LieKind.Cliff)
                heart = Nearest(heart, CliffSight, spot => Vector3.Angle(SteepAt(spot), Vector3.up) is > CliffLow and < CliffHigh);
            Transform group = new GameObject($"Look_{site.id}").transform;
            group.SetParent(root, false);
            group.position = OnGround(heart);
            bool isTall = cluster.Lie is LieKind.Upright or LieKind.Shore;
            float sight = cluster.Reach + ShoreSight;
            // 둘레의 나무와 물
            Vector2[] trees = Enumerable.Range(0, 9).Select(i => TileOf(heart.x + (i % 3 - 1) * sight, heart.y + (i / 3 - 1) * sight)).Distinct().SelectMany(tile => woods[tile]).Where(tree => (tree - heart).sqrMagnitude < sight * sight).ToArray();
            PoolEntry[] pools = waters.Where(pool => pool.Parts.Any(part => new Rect(part.x - sight, part.y - sight, part.width + sight * 2f, part.height + sight * 2f).Contains(heart))).ToArray();
            Vector2[] shore = Array.Empty<Vector2>();
            Vector3[] rivers = flows.Where(node => (new Vector2(node.x, node.z) - heart).sqrMagnitude < (sight + RiverEdge) * (sight + RiverEdge)).ToArray();
            if (cluster.Lie == LieKind.Shore)
                shore = Enumerable.Range(0, 33 * 33).Select(i => heart + new Vector2(i % 33 - 16, i / 33 - 16) * (sight / 16f)).Where(spot => DepthAt(spot) > 0.05f).ToArray();

            // 놓은 자리
            var taken = new List<Vector2>();
            if (middle != null)
            {
                taken.Add(heart);
                // 숲의 나무는 밑동이 땅 높이에서 끝나므로 둘레의 가장 낮은 땅보다 조금 묻음
                Put(middle, cluster.Name + "Tree", group, new Vector3(heart.x, LowAt(heart, 1f) - 0.05f, heart.y), Quaternion.Euler(0f, Roll(random, 0f, 360f), 0f), 1f);
            }

            for (int i = 0; i < cluster.Count; i++)
            {
                Vector2? found = i == 0 && IsFree(heart) ? heart : Pick();
                if (found is not { } spot)
                {
                    Note($"{site.id} {site.t}: {cluster.Count}개 가운데 {i}개만 놓음 (둘레에 빈 데가 없음)");
                    break;
                }

                taken.Add(spot);
                // 하나뿐인 것은 안 돌리고 안 키움 (김이 나는 구덩이가 틀어지지 않게)
                bool isAlone = cluster.Count == 1;
                float size = isAlone ? 1f : (i == 0 ? cluster.First : cluster.Rest) * Roll(random, 0.88f, 1.12f);
                Vector3 at = OnGround(spot);
                float yaw = isAlone ? 0f : cluster.Lie == LieKind.Sunk ? LandSide(spot) + Roll(random, -25f, 25f) : Roll(random, 0f, 360f);
                Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                if (isTall)
                    // 밑동 둘레의 가장 낮은 땅까지 밑이 닿게 내림
                    at.y = Mathf.Min(at.y, LowAt(spot, cluster.Foot * size) + RootDepth * size);
                else
                    turn = Quaternion.FromToRotation(Vector3.up, SteepAt(spot)) * turn;
                Put(prefab, $"{cluster.Name}_{i}", group, at, turn, size);
            }

            return group.gameObject.AddComponent<ResourceView>();

            // 빈 데 하나: 가파른 데나 물에 가까운 데를 찾는 종류는 여럿 가운데 가장 맞는 데
            Vector2? Pick()
            {
                Vector2[] free = Enumerable.Range(0, SpotTries).Select(_ => heart + Turned(Roll(random, 0f, 360f)) * (cluster.Reach * Mathf.Sqrt(Roll(random, 0f, 1f)))).Where(IsFree).Take(cluster.Lie == LieKind.Cliff ? 4 : cluster.Lie is LieKind.Shore or LieKind.Sunk ? 16 : 1).ToArray();
                return free.Length == 0 ? null : cluster.Lie switch
                {
                    LieKind.Cliff => free.OrderBy(spot => SteepAt(spot).y).First(),
                    LieKind.Shore when shore.Length > 0 => free.OrderBy(spot => shore.Min(water => (water - spot).sqrMagnitude)).First(),
                    LieKind.Sunk => free.OrderBy(spot => (spot - heart).sqrMagnitude).First(),
                    _ => free[0],
                };
            }

            // 놓을 수 있는 데인지: 물 밑인지 아닌지, 너무 가파르지 않은지, 앞서 놓은 것과 숲의 나무에서 떨어졌는지
            bool IsFree(Vector2 spot)
            {
                float depth = DepthAt(spot);
                bool isWet = cluster.Lie == LieKind.Sunk ? depth is > SunkShallow and < SunkDeep : depth < -0.05f;
                float steep = Vector3.Angle(SteepAt(spot), Vector3.up);
                return isWet && steep < (cluster.Lie == LieKind.Cliff ? 66f : 42f) && taken.All(other => (other - spot).sqrMagnitude >= cluster.Gap * cluster.Gap) && trees.All(tree => (tree - spot).sqrMagnitude >= cluster.Clear * cluster.Clear);
            }

            // 물의 깊이 (m. 물이 없거나 땅이 더 높으면 0보다 작음)
            float DepthAt(Vector2 spot)
            {
                float level = float.MinValue;
                foreach (PoolEntry pool in pools)
                    if (pool.Parts.Any(part => part.Contains(spot)))
                        level = Mathf.Max(level, pool.Level);
                // 가장 가까운 강 마디의 물낯
                if (rivers.Length > 0 && rivers.OrderBy(node => (new Vector2(node.x, node.z) - spot).sqrMagnitude).First() is var near && (new Vector2(near.x, near.z) - spot).sqrMagnitude < RiverEdge * RiverEdge)
                    level = Mathf.Max(level, near.y);
                return level - OnGround(spot).y;
            }

            // 그 자리에서 가장 가까운 맞는 데 (없으면 그 자리). 1m씩 넓히며 24쪽을 봄
            Vector2 Nearest(Vector2 from, int reach, Func<Vector2, bool> fits) => Enumerable.Range(0, reach * 24).Select(i => from + Turned(i % 24 * 15f) * (i / 24 + 1)).Where(fits).DefaultIfEmpty(from).First();

            // 가장 가까운 물가 쪽 (도). 조개가 이쪽으로 입을 벌려서 오는 사람에게 알이 보임
            float LandSide(Vector2 spot)
            {
                Vector2 way = Nearest(spot, LandSight, at => DepthAt(at) < 0f) - spot;
                return Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            }

            // 땅이 보는 쪽 (평평하면 위)
            Vector3 SteepAt(Vector2 spot) => new Vector3(OnGround(spot - Vector2.right * SpotSlope).y - OnGround(spot + Vector2.right * SpotSlope).y, SpotSlope * 2f, OnGround(spot - Vector2.up * SpotSlope).y - OnGround(spot + Vector2.up * SpotSlope).y).normalized;

            // 둘레에서 가장 낮은 땅의 높이
            float LowAt(Vector2 spot, float gap) => Enumerable.Range(0, 8).Min(k => OnGround(spot + Turned(k * 45f) * gap).y);

            static Vector2 Turned(float degrees) => new(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

            Vector3 OnGround(Vector2 spot) => new(spot.x, _terrains.TryGetValue(TileOf(spot.x, spot.y), out Terrain ground) ? ground.transform.position.y + ground.SampleHeight(new Vector3(spot.x, 0f, spot.y)) : 0f, spot.y);
        }
        #endregion

        #region Label - 놓은 군락의 칸을 채움
        /// <param name="group">군락</param>
        /// <param name="kind">종류 이름</param>
        /// <param name="door">딸린 차원문 id(없으면 빔)와 몇째 후보인지</param>
        static void Label(ResourceView group, string kind, (string portal, int candidate) door)
        {
            var fields = new SerializedObject(group);
            fields.FindProperty("_kind").stringValue = kind;
            fields.FindProperty("_portal").stringValue = door.portal;
            fields.FindProperty("_candidate").intValue = door.candidate;
            Fill(fields.FindProperty("_looks"), group.GetComponentsInChildren<ResourceLookView>());
            fields.ApplyModifiedPropertiesWithoutUndo();
        }
        #endregion

        #region Fill - 인스펙터 목록 칸을 채움
        /// <param name="list">칸</param>
        /// <param name="items">넣을 것</param>
        static void Fill(SerializedProperty list, IReadOnlyList<UnityEngine.Object> items)
        {
            list.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
        #endregion
    }
}
