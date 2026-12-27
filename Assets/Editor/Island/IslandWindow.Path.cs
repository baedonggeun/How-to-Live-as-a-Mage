using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>섬 만들기 창 - 길찾기 굽기: 지형은 그대로 읽고, 유니티가 안 봐 주는 지형 나무와 깊은 물·용암은 못 걷는 상자로 넣음</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>못 걷는 곳을 뜻하는 길찾기 영역 번호 (유니티 기본)</summary>
        const int NotWalkable = 1;

        /// <summary>땅 지도에서 깊은 물과 용암을 뜻하는 바닥 번호</summary>
        const int DeepWater = 3, Lava = 4;

        /// <summary>바위 속을 채우는 상자 한 변 (바위 크기의 배수. 둥근 바위 안에 들어가는 네모)</summary>
        const float RockCore = 1.4f;

        /// <summary>땅 지도 한 칸 (m)</summary>
        const float GroundCell = 4f;

        /// <summary>길찾기를 재는 칸 크기 (m, 지금 숲과 같음). 0.25m로 키우면 파일이 3할 작아지지만 걷는 사람이 나무줄기에 파고듦</summary>
        const float Voxel = 1f / 6f;

        /// <summary>길찾기 조각 한 변의 칸 수 (85m). 길을 막는 것(거미줄·덤불·야영지) 하나를 켜고 끌 때마다 유니티가 섬의 조각을 다 훑어서, 작게 자르면 화면이 멈춤 (256칸이면 0.5초, 512칸이면 0.03초). 1024칸이면 비탈에서 몸이 땅에서 뜸</summary>
        const int TileCells = 512;

        /// <summary>섬 길찾기를 가진 오브젝트 이름 (던전 길찾기는 따로임)</summary>
        const string PathName = "Path";

        /// <summary>굽는 중인 일 (안 굽는 중이면 null)</summary>
        AsyncOperation _bake;

        #region BakePath - 장들을 덮는 길찾기를 뒤에서 굽기 시작
        /// <param name="tiles">덮을 장</param>
        /// <param name="root">에셋을 둘 곳</param>
        void BakePath(IReadOnlyList<TileEntry> tiles, string root)
        {
            // 걸린 시간
            Stopwatch watch = Stopwatch.StartNew();
            // 구울 씬과 네모
            Scene scene = SceneManager.GetActiveScene();
            Bounds bounds = BoundsOf(tiles);
            // 길을 정하는 모양 (지형·성벽·바위의 충돌)
            var sources = new List<NavMeshBuildSource>();
            Physics.SyncTransforms();
            List<NavMeshBuildMarkup> marks = Movers(scene);
            // 바위와 거목 위는 길이 아님 (못 올라가는 데가 둘레의 가까운 길로 잡히지 않게)
            GameObject rocks = GameObject.Find(RocksName);
            if (rocks != null)
                marks.Add(new NavMeshBuildMarkup { root = rocks.transform, overrideArea = true, area = NotWalkable });
            UnityEditor.AI.NavMeshEditorHelpers.CollectSourcesInStage(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, marks, scene, sources);
            // 걷는 사람 모양 (지금 숲과 같은 설정)
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            settings.overrideVoxelSize = true;
            settings.voxelSize = Voxel;
            settings.overrideTileSize = true;
            settings.tileSize = TileCells;
            settings.minRegionArea = 8f;
            // 나무와 막힌 바닥 상자 수
            int trees = AddTrees(sources), blocked = AddBlocked(sources, bounds);
            if (rocks != null)
                AddRocks(sources, rocks.transform);
            AddVolumes(sources, scene);
            var data = new NavMeshData(settings.agentTypeID);
            _bake = NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, sources, bounds);
            _bake.completed += _ => FinishPath(data, scene, root, watch);
            EditorApplication.update += Repaint;
            Note($"길찾기 시작: 나무 {trees}그루, 막힌 바닥 상자 {blocked}개");
        }
        #endregion

        #region FinishPath - 다 구운 길찾기를 저장하고 씬에 연결 (씬도 저장). 굽는 동안 그 씬을 닫았으면 버림 (다른 씬에 붙지 않게)
        /// <param name="data">구운 길찾기</param>
        /// <param name="scene">굽기 시작한 씬</param>
        /// <param name="root">에셋을 둘 곳</param>
        /// <param name="watch">걸린 시간</param>
        void FinishPath(NavMeshData data, Scene scene, string root, Stopwatch watch)
        {
            _bake = null;
            EditorApplication.update -= Repaint;
            if (!scene.isLoaded)
            {
                Note("길찾기 버림: 굽는 동안 씬을 닫음");
                return;
            }

            // 씬의 길찾기 표면 (옛 길찾기를 지우기 전에 뗌)
            NavMeshSurface surface = scene.GetRootGameObjects().Where(o => o.name == PathName).Select(o => o.GetComponent<NavMeshSurface>()).FirstOrDefault(s => s != null);
            if (surface == null)
                surface = new GameObject(PathName).AddComponent<NavMeshSurface>();
            surface.RemoveData();
            // 저장한 자리
            string path = $"{root}/Path.asset";
            surface.navMeshData = Replace(data, path);
            surface.AddData();
            EditorUtility.SetDirty(surface);
            EditorSceneManager.SaveScene(scene);
            Note($"길찾기 끝: {watch.Elapsed.TotalSeconds:0.0}초, 파일 {Megabytes(path):0.0}MB");
        }
        #endregion

        #region Movers - 길을 구울 때 빼는 것: 스스로 길을 막는 것(차원문처럼 자리를 옮김)과 걷는 사람
        /// <param name="scene">구울 씬</param>
        static List<NavMeshBuildMarkup> Movers(Scene scene) => scene.GetRootGameObjects()
            .SelectMany(o => o.GetComponentsInChildren<Component>(true))
            .Where(c => c is NavMeshObstacle or CharacterController)
            .Select(c => new NavMeshBuildMarkup { root = c.transform, ignoreFromBuild = true })
            .ToList();
        #endregion

        #region AddTrees - 나무마다 줄기 크기의 못 걷는 상자 (걷는 사람 반지름만큼 떨어지는 것은 Unity가 구울 때 스스로 함)
        /// <param name="sources">넣을 목록</param>
        static int AddTrees(List<NavMeshBuildSource> sources)
        {
            // 넣은 수
            int count = 0;
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                TerrainData data = terrain.terrainData;
                // 종류마다의 줄기 반지름
                float[] trunks = data.treePrototypes.Select(kind => kind.prefab.GetComponent<CapsuleCollider>().radius).ToArray();
                foreach (TreeInstance tree in data.treeInstances)
                {
                    // 상자 한 변
                    float side = 2f * trunks[tree.prototypeIndex] * tree.widthScale;
                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.ModifierBox,
                        transform = Matrix4x4.Translate(terrain.transform.position + Vector3.Scale(tree.position, data.size)),
                        size = new Vector3(side, 4f, side),
                        area = NotWalkable,
                    });
                    count++;
                }
            }

            return count;
        }
        #endregion

        #region AddRocks - 바위마다 속을 채우는 못 걷는 상자 (바위 모양은 겉껍질뿐이라, 큰 바위는 속의 땅에 외딴 길이 생김)
        /// <param name="sources">넣을 목록</param>
        /// <param name="rocks">바위와 거목을 담은 뿌리</param>
        static void AddRocks(List<NavMeshBuildSource> sources, Transform rocks)
        {
            foreach (Transform rock in rocks)
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox,
                    transform = Matrix4x4.TRS(rock.position, rock.rotation, Vector3.one),
                    size = Vector3.one * (rock.localScale.x * RockCore),
                    area = NotWalkable,
                });
        }
        #endregion

        #region AddVolumes - 씬에 손으로 놓은 못 걷는 상자 (굴·절벽 위). 상자가 놓인 표면만 보는 유니티 표면 굽기와 달리 직접 넣어야 함
        /// <param name="sources">넣을 목록</param>
        /// <param name="scene">구울 씬</param>
        static void AddVolumes(List<NavMeshBuildSource> sources, Scene scene)
        {
            foreach (NavMeshModifierVolume volume in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<NavMeshModifierVolume>()))
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox,
                    transform = Matrix4x4.TRS(volume.transform.TransformPoint(volume.center), volume.transform.rotation, Vector3.one),
                    size = Vector3.Scale(volume.size, volume.transform.lossyScale),
                    area = volume.area,
                });
        }
        #endregion

        #region AddBlocked - 깊은 물과 용암 칸을 큰 네모로 묶어 못 걷는 상자로
        /// <param name="sources">넣을 목록</param>
        /// <param name="bounds">구울 네모</param>
        int AddBlocked(List<NavMeshBuildSource> sources, Bounds bounds)
        {
            // 땅 지도 (아래 네 비트 땅, 위 네 비트 바닥)
            byte[] cells = File.ReadAllBytes(Path.Combine(_folder, "ground.bytes"));
            // 가로 칸 수와 세로 칸 수
            int width = Plan.cols * Plan.paint, height = Plan.rows * Plan.paint;
            // 아직 이어지는 네모: 가로 범위 → 시작한 줄
            var open = new Dictionary<(int from, int to), int>();
            // 넣은 수
            int count = 0;
            for (int z = 0; z <= height; z++)
            {
                // 이 줄의 막힌 토막
                var runs = new HashSet<(int from, int to)>();
                for (int x = 0; z < height && x < width; x++)
                {
                    // 토막의 첫 칸
                    int from = x;
                    while (x < width && cells[z * width + x] >> 4 is DeepWater or Lava)
                        x++;
                    if (x > from)
                        runs.Add((from, x));
                }

                foreach ((int from, int to) run in open.Keys.Where(run => !runs.Contains(run)).ToArray())
                {
                    // 끝난 네모의 가운데와 크기 (높이는 섬 전체를 덮음)
                    Vector3 size = new((run.to - run.from) * GroundCell, Plan.rangeY + 40f, (z - open[run]) * GroundCell);
                    Vector3 center = new(Plan.originX + run.from * GroundCell + size.x / 2f, Plan.minY + Plan.rangeY / 2f, Plan.originZ + open[run] * GroundCell + size.z / 2f);
                    open.Remove(run);
                    if (!bounds.Intersects(new Bounds(center, size)))
                        continue;

                    sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, transform = Matrix4x4.Translate(center), size = size, area = NotWalkable });
                    count++;
                }

                foreach ((int from, int to) run in runs)
                    open.TryAdd(run, z);
            }

            return count;
        }
        #endregion

        #region BoundsOf - 장들을 덮는 네모
        /// <param name="tiles">장</param>
        Bounds BoundsOf(IReadOnlyList<TileEntry> tiles)
        {
            var bounds = new Bounds();
            for (int i = 0; i < tiles.Count; i++)
            {
                // 이 장의 가운데
                Vector3 center = new(Plan.originX + (tiles[i].x + 0.5f) * Plan.tile, Plan.minY + Plan.rangeY / 2f, Plan.originZ + (tiles[i].z + 0.5f) * Plan.tile);
                var tile = new Bounds(center, new Vector3(Plan.tile, Plan.rangeY + 40f, Plan.tile));
                if (i == 0)
                    bounds = tile;
                else
                    bounds.Encapsulate(tile);
            }

            return bounds;
        }
        #endregion
    }
}
