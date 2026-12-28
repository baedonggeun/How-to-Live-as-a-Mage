using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 새 자리 놓기: 땅마다 그 땅의 새가 앉는 자리를 흩어 놓고, 산양 절벽마다 독수리 둥지를 하나씩 놓음. 놓은 것은 다 묶음 프리팹 하나에 들어가고, 씬에는 그 묶음 하나만 있음.
    /// 정문에서 걸어서 닿는 데에만 놓음</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>놓은 새 자리를 다 담는 묶음 프리팹 (씬에 하나)</summary>
        const string BirdBundle = IslandRoot + "/BirdSites.prefab";

        /// <summary>새 데이터를 두는 곳</summary>
        const string BirdData = "Assets/Data/Birds";

        /// <summary>독수리 둥지의 모양 (진짜 모양으로 갈면 섬에서도 바뀜)</summary>
        const string NestLook = "Assets/Prefabs/World/Bird/EagleNest.prefab";

        /// <summary>땅마다 앉는 자리 (임시)</summary>
        const int FlockSpots = 5;

        /// <summary>한 자리를 정할 때 견줘 보는 데 (앞서 놓은 자리에서 가장 먼 데를 고름)</summary>
        const int FlockTries = 12;

        /// <summary>몬스터와 동물이 사는 자리, 정문에서 떨어지는 거리 (m. 늘 놀라서 날아가 있지 않게)</summary>
        const float FlockClear = 70f;

        /// <summary>떼가 앉는 둘레 (칸 수. 이 안이 다 그 땅이고 걸어서 닿아야 함)</summary>
        const int FlockCells = 1;

        /// <summary>바닷가로 치는 바다까지의 거리와 바다에서의 높이 (m)</summary>
        const float BeachReach = 24f, BeachHigh = 5f;

        /// <summary>둥지를 놓는 산양 절벽 둘레 (m), 사는 자리(와이번 둥지)에서 떨어지는 거리 (m)</summary>
        const float NestLow = 14f, NestHigh = 50f, NestClear = 30f;

        /// <summary>한 둥지에 같이 앉는 독수리 사이의 거리 (m)</summary>
        const float NestGap = 1.3f;

        /// <summary>둥지 앞에서 다가오는 쪽을 보는 거리와 둥지가 놓인 땅의 기울기를 재는 거리 (m)</summary>
        const float NestFront = 45f, NestSlope = 1.2f;

        /// <summary>둘레를 보는 쪽 수</summary>
        const int BirdTurns = 16;

        /// <summary>한 가지 새가 앉는 땅</summary>
        sealed class FlockEntry
        {
            /// <summary>새 데이터 이름</summary>
            public string Bird;

            /// <summary>앉는 땅 (도면 이름). 땅마다 FlockSpots곳</summary>
            public string[] Lands;

            /// <summary>바닷가에만 앉는지 (땅을 다 합쳐서 FlockSpots곳)</summary>
            public bool IsBeach;

            /// <summary>한 떼의 수 (자리마다 이 사이에서 차례로)</summary>
            public int Low, High;
        }

        /// <summary>땅마다 앉는 새 (기획 노트의 차례. 골짜기, 벼랑길, 화산에는 없고 하늘섬 산은 독수리)</summary>
        static readonly FlockEntry[] Flocks =
        {
            new() { Bird = "Seagull", Lands = new[] { "서쪽 숲", "가운데 숲", "동쪽 숲" }, IsBeach = true, Low = 4, High = 6 },
            new() { Bird = "Pheasant", Lands = new[] { "서쪽 숲", "가운데 숲", "동쪽 숲", "드라이어드 숲" }, Low = 1, High = 3 },
            new() { Bird = "Quail", Lands = new[] { "언덕 들" }, Low = 9, High = 11 },
            new() { Bird = "Crane", Lands = new[] { "온천 기슭", "갈대 늪", "큰 늪" }, Low = 2, High = 4 },
        };

        #region LayBirds - 묶음 프리팹 안의 자리를 지우고 다시 놓음 (늘 같은 자리). 씬에 묶음이 없으면 놓고 현장 화면에 이음
        void LayBirds()
        {
            var land = new LandMapService(AssetDatabase.LoadAssetAtPath<LandMapSO>(IslandRoot + "/LandMap.asset"));
            // 정문에서 걸어서 닿는 칸 → 설 데, 몬스터와 동물이 사는 자리
            Dictionary<Vector2Int, Vector3> reached = Walk(Terrain.activeTerrains.ToDictionary(t => TileOf(t.transform.position.x + 1f, t.transform.position.z + 1f)));
            Vector3[] homes = FindObjectsByType<SpawnPointView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(home => home.transform.position).ToArray();
            GameObject bundle = EnsurePrefab(BirdBundle, () => new GameObject("BirdSites", typeof(BirdsView)));
            using (var scope = new PrefabUtility.EditPrefabContentsScope(BirdBundle))
            {
                Transform root = scope.prefabContentsRoot.transform;
                foreach (Transform old in root.Cast<Transform>().ToArray())
                    DestroyImmediate(old.gameObject);
                // 떼를 놓을 수 있는 칸: 둘레까지 걸어서 닿고 같은 땅이며, 뜨겁지 않고, 사는 자리와 정문에서 멂
                ILookup<string, Vector3> free = reached.Where(cell => IsFree(cell.Key)).ToLookup(cell => NameOf(cell.Value), cell => cell.Value);
                var spots = new List<BirdSpotView>();
                foreach (FlockEntry flock in Flocks)
                {
                    var bird = AssetDatabase.LoadAssetAtPath<BirdSO>($"{BirdData}/{flock.Bird}.asset");
                    // 자리를 나눠 놓을 땅마다의 칸 (바닷가는 하나로 침)
                    IEnumerable<Vector3[]> lands = flock.IsBeach
                        ? new[] { flock.Lands.SelectMany(name => free[name]).Where(IsBeach).ToArray() }
                        : flock.Lands.Select(name => free[name].ToArray());
                    foreach (Vector3[] cells in lands)
                        foreach (Vector3 at in Spread(cells, new System.Random(spots.Count)))
                            spots.Add(MakeSpot(root, bird, flock.Low + spots.Count % (flock.High - flock.Low + 1), at));
                }

                EagleNestView[] nests = FindObjectsByType<HideoutView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(cliff => cliff.Kind == HideoutKind.Cliff)
                    .OrderBy(cliff => cliff.transform.position.x).Select((cliff, i) => MakeNest(root, cliff.transform.position, 1 + i % 2)).ToArray();
                var fields = new SerializedObject(root.GetComponent<BirdsView>());
                Fill(fields.FindProperty("_spots"), spots);
                Fill(fields.FindProperty("_nests"), nests);
                fields.FindProperty("_eagle").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EagleSO>(BirdData + "/Eagle.asset");
                fields.FindProperty("_crow").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BirdSO>(BirdData + "/Crow.asset");
                fields.FindProperty("_bat").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BirdSO>(BirdData + "/Bat.asset");
                fields.FindProperty("_small").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BirdSO>(BirdData + "/SmallBird.asset");
                fields.ApplyModifiedPropertiesWithoutUndo();
                Note($"앉는 자리 {spots.Count}곳 ({string.Join(", ", spots.GroupBy(spot => $"{NameOf(spot.transform.position)} {spot.Bird.name}").Select(group => $"{group.Key} {group.Count()}"))}), 독수리 둥지 {nests.Length}곳 ({nests.Sum(nest => nest.Seats.Count)}마리)");
            }

            if (FindFirstObjectByType<BirdsView>() != null)
                return;

            // 씬에 처음 놓은 묶음을 현장 화면에 이음
            var view = new SerializedObject(FindFirstObjectByType<FieldView>());
            view.FindProperty("_birds").objectReferenceValue = ((GameObject)PrefabUtility.InstantiatePrefab(bundle)).GetComponent<BirdsView>();
            view.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            // 그 자리 땅의 도면 이름 (바다면 빈 글)
            string NameOf(Vector3 at) => land.LandAt(at) is var id && id < Plan.lands.Length ? Plan.lands[id].name : string.Empty;

            bool IsFree(Vector2Int cell)
            {
                Vector3 at = reached[cell];
                for (int z = -FlockCells; z <= FlockCells; z++)
                for (int x = -FlockCells; x <= FlockCells; x++)
                    if (!reached.TryGetValue(cell + new Vector2Int(x, z), out Vector3 near) || land.LandAt(near) != land.LandAt(at) || land.GroundAt(near) == GroundKind.Hot)
                        return false;
                return HerdCalculator.FlatDistance(at, new Vector3(Plan.gate.x, 0f, Plan.gate.z)) > FlockClear && homes.All(home => HerdCalculator.FlatDistance(at, home) > FlockClear);
            }

            // 바다가 가깝고 바다에서 높지 않은지
            bool IsBeach(Vector3 at) => at.y < BeachHigh && Enumerable.Range(0, BirdTurns).Any(i => land.LandAt(at + Side(i) * BeachReach) == LandMapService.Sea);

            // 칸에서 자리를 고름: 첫 자리는 정문에서 가장 가까운 데, 다음부터는 몇 군데를 견줘 앞서 고른 데서 가장 먼 데
            List<Vector3> Spread(Vector3[] cells, System.Random random)
            {
                var chosen = new List<Vector3>();
                if (cells.Length == 0) return chosen;
                chosen.Add(cells.OrderBy(at => HerdCalculator.FlatDistance(at, new Vector3(Plan.gate.x, 0f, Plan.gate.z))).First());
                while (chosen.Count < FlockSpots)
                    chosen.Add(Enumerable.Range(0, FlockTries).Select(_ => cells[random.Next(cells.Length)]).OrderByDescending(at => chosen.Min(other => HerdCalculator.FlatDistance(at, other))).First());
                return chosen;
            }

            // 앉는 자리 하나 (앞 = 걸어서 다가오기 좋은 쪽)
            BirdSpotView MakeSpot(Transform root, BirdSO bird, int count, Vector3 at)
            {
                var spot = new GameObject($"Spot_{bird.name}", typeof(BirdSpotView)).GetComponent<BirdSpotView>();
                spot.transform.SetParent(root, false);
                spot.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Approach(at, bird.Startle)));
                var fields = new SerializedObject(spot);
                fields.FindProperty("_bird").objectReferenceValue = bird;
                fields.FindProperty("_count").intValue = count;
                fields.ApplyModifiedPropertiesWithoutUndo();
                return spot;
            }

            // 절벽 둘레에서 가장 높은 설 데에 둥지 하나 (앞 = 걸어서 다가오기 좋은 쪽)
            EagleNestView MakeNest(Transform root, Vector3 cliff, int eagles)
            {
                Vector3 at = reached.Values.Where(cell => HerdCalculator.FlatDistance(cell, cliff) is > NestLow and < NestHigh
                    && homes.All(home => HerdCalculator.FlatDistance(home, cliff) < 1f || HerdCalculator.FlatDistance(home, cell) > NestClear)).OrderByDescending(cell => cell.y).First();
                var nest = new GameObject("Nest", typeof(EagleNestView)).GetComponent<EagleNestView>();
                nest.transform.SetParent(root, false);
                nest.transform.SetPositionAndRotation(OnGround(at), Quaternion.LookRotation(Approach(at, NestFront)));
                // 둥지 모양 (비탈에 맞춰 기욺)
                Transform look = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NestLook), nest.transform)).transform;
                look.up = new Vector3(HeightAt(at.x - NestSlope, at.z) - HeightAt(at.x + NestSlope, at.z), NestSlope * 2f, HeightAt(at.x, at.z - NestSlope) - HeightAt(at.x, at.z + NestSlope));
                Transform[] seats = Enumerable.Range(0, eagles).Select(i =>
                {
                    Transform seat = new GameObject($"Seat_{i}").transform;
                    seat.SetParent(nest.transform, false);
                    seat.localPosition = Vector3.right * (NestGap * (i - (eagles - 1) / 2f));
                    seat.position = OnGround(seat.position);
                    return seat;
                }).ToArray();
                var fields = new SerializedObject(nest);
                Fill(fields.FindProperty("_seats"), seats);
                fields.ApplyModifiedPropertiesWithoutUndo();
                return nest;
            }

            // 그 거리의 설 데 가운데 높이가 가장 비슷한 쪽 (없으면 북쪽)
            Vector3 Approach(Vector3 at, float gap) => Enumerable.Range(0, BirdTurns).Select(Side)
                .Where(side => reached.ContainsKey(CellOf(at.x + side.x * gap, at.z + side.z * gap)))
                .OrderBy(side => Mathf.Abs(reached[CellOf(at.x + side.x * gap, at.z + side.z * gap)].y - at.y)).FirstOrDefault() is var best && best != Vector3.zero ? best : Vector3.forward;

            Vector3 OnGround(Vector3 at) => new(at.x, HeightAt(at.x, at.z), at.z);

            static Vector3 Side(int i) => Quaternion.Euler(0f, 360f / BirdTurns * i, 0f) * Vector3.forward;
        }
        #endregion
    }
}
