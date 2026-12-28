using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>섬 만들기 창 - 섬 검사 (노트 '지형 만들기'의 검사 가운데 자리와 길). 어긋난 것만 기록에 적음</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>정문에서 퍼져 나가며 보는 칸 (m)</summary>
        const float CheckStep = 8f;

        /// <summary>자리에서 이만큼 안에 설 데가 있어야 함 (m)</summary>
        const float SiteReach = 12f;

        /// <summary>한가운데가 깊은 물인 자리의 종류 (물가에 닿으면 됨)</summary>
        const string LakeSite = "작은 호수";

        /// <summary>호수 한가운데에서 물가의 설 데를 찾는 거리 (m)</summary>
        const float ShoreReach = 60f;

        /// <summary>자리의 설 데에서 닿은 칸을 찾는 둘레 (칸 수)</summary>
        const int CheckReach = 8;

        /// <summary>차원문마다 있어야 하는 땅</summary>
        static readonly Dictionary<string, string> PortalLands = new(StringComparer.Ordinal)
        {
            ["수정 동굴"] = "골짜기", ["화산"] = "화산", ["하늘섬"] = "하늘섬 산", ["가라앉은 신전"] = "큰 늪",
        };

        #region CheckIsland - 자리가 제 땅에 있는지와 정문에서 걸어서 닿는지, 변이한 지역이 겹치거나 닿으면 안 되는 데에 닿는지를 봄
        void CheckIsland()
        {
            // 어긋난 것
            var wrong = new List<string>();
            foreach (KeyValuePair<string, string> portal in PortalLands)
            {
                // 이 차원문의 후보 자리
                SiteEntry[] spots = Plan.sites.Where(s => s.k == "portal" && s.t == portal.Key).ToArray();
                if (spots.Length != 3)
                    wrong.Add($"{portal.Key} 후보가 {spots.Length}곳");
                wrong.AddRange(spots.Where(s => Plan.lands[s.land].name != portal.Value).Select(s => $"{s.id} {s.t}: {Plan.lands[s.land].name}에 있음"));
            }

            foreach (string need in new[] { "톱풀", "고블린" })
                if (!Plan.sites.Any(s => s.t == need && Plan.lands[s.land].region == 1))
                    wrong.Add($"1지역에 {need} 자리가 없음");

            // 장 번호 → 지형
            Dictionary<Vector2Int, Terrain> tiles = Terrain.activeTerrains.ToDictionary(t => TileOf(t.transform.position.x + 1f, t.transform.position.z + 1f));
            // 정문에서 걸어서 닿는 칸 → 그 칸의 설 데
            Dictionary<Vector2Int, Vector3> reached = Walk(tiles);
            wrong.AddRange(Plan.sites.Where(s => !Reaches(s, tiles, reached)).Select(s => $"{s.id} {s.t}: 못 닿음"));
            wrong.AddRange(WrongPacks());
            wrong.AddRange(WrongAreas());
            Note($"자리 {Plan.sites.Length}곳, 걸어서 닿는 넓이 {reached.Count * CheckStep * CheckStep / 1e6f:0.0}km²");
            Note(wrong.Count == 0 ? "어긋난 곳 없음" : $"어긋난 곳 {wrong.Count}: {string.Join(", ", wrong)}");
        }
        #endregion

        #region Reaches - 자리의 설 데에서 가장 가까운 닿은 칸까지 길이 이어지는지 (굽은 길로만 이어진 자리는 칸으로 퍼져서는 모름)
        /// <param name="site">자리</param>
        /// <param name="tiles">장 번호 → 지형</param>
        /// <param name="reached">정문에서 닿은 칸 → 그 칸의 설 데</param>
        bool Reaches(SiteEntry site, Dictionary<Vector2Int, Terrain> tiles, Dictionary<Vector2Int, Vector3> reached)
        {
            if (!Stand(tiles, site.x, site.z, site.t == LakeSite ? ShoreReach : SiteReach, out Vector3 spot))
                return false;

            // 설 데가 든 칸
            Vector2Int cell = CellOf(spot.x, spot.z);
            // 가장 가까운 닿은 칸의 설 데
            Vector3? near = null;
            for (int z = -CheckReach; z <= CheckReach; z++)
            for (int x = -CheckReach; x <= CheckReach; x++)
                if (reached.TryGetValue(cell + new Vector2Int(x, z), out Vector3 point) && (near == null || Vector3.Distance(point, spot) < Vector3.Distance(near.Value, spot)))
                    near = point;

            // 둘을 잇는 길
            var path = new NavMeshPath();
            return near != null && NavMesh.CalculatePath(spot, near.Value, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }
        #endregion

        #region Walk - 정문에서 길찾기 위로 이웃 칸에 곧게 갈 수 있는 데까지 퍼져 나감 (닿은 칸 → 그 칸의 설 데)
        /// <param name="tiles">장 번호 → 지형</param>
        Dictionary<Vector2Int, Vector3> Walk(Dictionary<Vector2Int, Terrain> tiles)
        {
            // 정문 바로 앞
            Vector2Int gate = CellOf(Plan.gate.x, Plan.gate.z + 12f);
            if (!StandIn(gate, out Vector3 start))
                throw new InvalidOperationException("정문 앞이 길찾기 위에 없음 (길찾기부터 굽기)");

            // 닿은 칸과 더 퍼질 칸
            var reached = new Dictionary<Vector2Int, Vector3> { [gate] = start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(gate);
            while (queue.Count > 0)
            {
                // 퍼지기 시작할 칸
                Vector2Int cell = queue.Dequeue();
                for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                {
                    // 이웃 칸
                    Vector2Int next = cell + new Vector2Int(x, z);
                    if (reached.ContainsKey(next) || !StandIn(next, out Vector3 there) || NavMesh.Raycast(reached[cell], there, out _, NavMesh.AllAreas))
                        continue;

                    reached.Add(next, there);
                    queue.Enqueue(next);
                }
            }

            return reached;

            // 칸 가운데 둘레의 설 데
            bool StandIn(Vector2Int cell, out Vector3 point) =>
                Stand(tiles, Plan.originX + (cell.x + 0.5f) * CheckStep, Plan.originZ + (cell.y + 0.5f) * CheckStep, CheckStep / 2f, out point);
        }
        #endregion

        #region Stand - 땅 위의 점에서 가장 가까운 설 데 (길찾기 위의 점)
        /// <param name="tiles">장 번호 → 지형</param>
        /// <param name="x">동쪽 (m)</param>
        /// <param name="z">북쪽 (m)</param>
        /// <param name="reach">찾는 거리 (m)</param>
        /// <param name="point">설 데</param>
        bool Stand(Dictionary<Vector2Int, Terrain> tiles, float x, float z, float reach, out Vector3 point)
        {
            point = default;
            if (!tiles.TryGetValue(TileOf(x, z), out Terrain terrain))
                return false;

            // 땅 위의 점
            var ground = new Vector3(x, 0f, z);
            ground.y = terrain.SampleHeight(ground) + terrain.transform.position.y;
            if (!NavMesh.SamplePosition(ground, out NavMeshHit hit, reach, NavMesh.AllAreas))
                return false;

            point = hit.position;
            return true;
        }
        #endregion

        #region CellOf - 자리가 든 검사 칸
        /// <param name="x">동쪽 (m)</param>
        /// <param name="z">북쪽 (m)</param>
        Vector2Int CellOf(float x, float z) => new(Mathf.FloorToInt((x - Plan.originX) / CheckStep), Mathf.FloorToInt((z - Plan.originZ) / CheckStep));
        #endregion

        #region TileOf - 자리가 든 지형 장
        /// <param name="x">동쪽 (m)</param>
        /// <param name="z">북쪽 (m)</param>
        Vector2Int TileOf(float x, float z) => new(Mathf.FloorToInt((x - Plan.originX) / Plan.tile), Mathf.FloorToInt((z - Plan.originZ) / Plan.tile));
        #endregion
    }
}
