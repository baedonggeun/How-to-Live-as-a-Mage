using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 차원문 둘레의 변이한 지역: 후보 열두 곳마다 문에서 땅 표면을 따라 잰 거리를 칸마다 적어, 땅 색과 안팎이 읽는 모양과 생태계가 읽는 넓이·안에 드는 자리를 한 번에 새로 적음. 섬의 땅을 고친 다음에 누름. 섬 검사는 지금 땅에서 다시 재어 봄</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>생태계 데이터</summary>
        const string EcosystemPath = "Assets/Data/Ecosystem.asset";

        /// <summary>높낮이를 이만큼 곱해서 침 (비탈 쪽은 덜 뻗게)</summary>
        const float ClimbCost = 2.5f;

        /// <summary>칸에서 칸으로 이어 갈 때 내다보는 칸 수 (이만큼 안에서 서로 다른 마흔여덟 쪽)</summary>
        const int WalkReach = 4;

        /// <summary>이보다 멀면 더 안 이어 감 (m. 모양 네모의 구석까지는 닿게)</summary>
        const float WalkLimit = 700f;

        /// <summary>땅 높이를 보는 간격 (m)과 그 높이가 한 줄에 몇 개인지</summary>
        const int HeightStep = 2, HeightSide = MutatedAreaCalculator.HalfCells * 2 * MutatedAreaCalculator.CellSize / HeightStep + 1;

        /// <summary>다시 잰 것과 이만큼 넘게 다르면 땅이 바뀐 것으로 봄 (m)</summary>
        const float AreaTolerance = 1f;

        /// <summary>문에서 이어 갈 때 보는 쪽 (칸 수. 같은 쪽으로 더 먼 칸은 뺌)</summary>
        static readonly Vector2Int[] Strides = Enumerable.Range(-WalkReach, WalkReach * 2 + 1).SelectMany(x => Enumerable.Range(-WalkReach, WalkReach * 2 + 1).Select(z => new Vector2Int(x, z)))
            .Where(stride => Divisor(Mathf.Abs(stride.x), Mathf.Abs(stride.y)) == 1).ToArray();

        /// <summary>후보 한 곳에서 잰 변이한 지역</summary>
        sealed class AreaEntry
        {
            /// <summary>생태계의 후보 자리</summary>
            public HabitatSiteEntry Site;

            /// <summary>차원문 둘레의 변이한 지역 (씬. 크기를 읽음)</summary>
            public MutatedAreaView View;

            /// <summary>문 자리</summary>
            public Vector3 Door;

            /// <summary>칸마다 문에서 땅 표면을 따라 잰 거리</summary>
            public ushort[] Cells;

            #region Covers - 그 자리가 안인지
            /// <param name="spot">볼 자리</param>
            public bool Covers(Vector3 spot) => MutatedAreaCalculator.DistanceAt(Cells, spot.x - Door.x, spot.z - Door.z) <= View.Size;
            #endregion

            #region Covers - 생태계의 자리가 안인지 (씬에 놓인 데로 봄. 씬에 없는 차원문 후보와 수만 세는 자리는 적힌 좌표로)
            /// <param name="site">볼 자리</param>
            /// <param name="points">씬의 바깥 적 자리</param>
            public bool Covers(HabitatSiteEntry site, SpawnPointView[] points)
            {
                // 씬에 놓인 자리 (없으면 null)
                SpawnPointView point = Array.Find(points, p => p.Id == site.Id);
                return Covers(point != null ? point.transform.position : Door + new Vector3((float)(site.East - Site.East), 0f, (float)(site.North - Site.North)) * 1000f);
            }
            #endregion

            #region SizeOn - 안의 넓이 (km², 소수 셋째 자리까지. 바다는 뺌)
            /// <param name="land">땅 지도</param>
            public double SizeOn(LandMapService land) => Math.Round(Spots(land).Count() * MutatedAreaCalculator.CellSize * MutatedAreaCalculator.CellSize / 1e6, 3);
            #endregion

            #region Spots - 안에 든 칸의 자리 (바다는 뺌)
            /// <param name="land">땅 지도</param>
            public IEnumerable<Vector3> Spots(LandMapService land) => Enumerable.Range(0, Cells.Length).Where(cell => Cells[cell] * MutatedAreaCalculator.Unit <= View.Size)
                .Select(cell => Door + new Vector3(cell % MutatedAreaCalculator.Side - MutatedAreaCalculator.HalfCells, 0f, cell / MutatedAreaCalculator.Side - MutatedAreaCalculator.HalfCells) * MutatedAreaCalculator.CellSize).Where(land.IsLand);
            #endregion
        }

        #region SaveAreas - 후보마다 다시 재어 모양 에셋(땅 색·안팎)과 생태계 데이터(넓이, 안에 드는 자리)에 적음
        void SaveAreas()
        {
            // 생태계 데이터, 씬의 현장 참조, 잰 것
            var ecosystem = AssetDatabase.LoadAssetAtPath<EcosystemSO>(EcosystemPath);
            var field = FindFirstObjectByType<FieldView>();
            AreaEntry[] areas = MeasureAreas(field, ecosystem);
            // 네 차원문이 같이 쓰는 모양, 새로 잰 모양 (칸 수를 바꿨어도 되게 새로 만들어 에셋에 덮음)
            Texture2DArray shapes = areas[0].View.Shapes;
            var fresh = new Texture2DArray(MutatedAreaCalculator.Side, MutatedAreaCalculator.Side, areas.Length, TextureFormat.R16, false, true) { name = shapes.name, wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < areas.Length; i++)
                fresh.SetPixelData(areas[i].Cells, 0, i);
            fresh.Apply();
            EditorUtility.CopySerialized(fresh, shapes);
            DestroyImmediate(fresh);
            // 후보마다의 넓이 (km²)
            var land = new LandMapService(field.LandMap);
            double[] sizes = Array.ConvertAll(areas, area => area.SizeOn(land));
            ecosystem.SetAreas(sizes, (candidate, site) => areas[candidate].Covers(site, field.SpawnPoints));
            foreach (UnityEngine.Object asset in new UnityEngine.Object[] { shapes, ecosystem })
            {
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
            }

            for (int i = 0; i < areas.Length; i += EcosystemSO.CandidatesPerPortal)
                Note($"{areas[i].View.transform.parent.name} {areas[i].View.Size:0}m: {string.Join(", ", sizes.Skip(i).Take(EcosystemSO.CandidatesPerPortal).Select(size => $"{size:0.000}"))}km²");
        }
        #endregion

        #region WrongAreas - 변이한 지역에서 어긋난 것 (지금 땅에서 다시 잼): 땅이나 크기를 고치고 안 잰 것, 다른 차원문의 것과 겹치는 것, 정문 앞이나 고블린·오크 자리에 닿는 것
        IEnumerable<string> WrongAreas()
        {
            // 생태계 데이터, 씬의 현장 참조, 잰 것, 땅 지도
            var ecosystem = AssetDatabase.LoadAssetAtPath<EcosystemSO>(EcosystemPath);
            var field = FindFirstObjectByType<FieldView>();
            AreaEntry[] areas = MeasureAreas(field, ecosystem);
            var land = new LandMapService(field.LandMap);
            for (int i = 0; i < areas.Length; i++)
            {
                // 이 후보, 적어 둔 모양
                AreaEntry area = areas[i];
                ushort[] saved = area.View.Shapes.GetPixelData<ushort>(0, i).ToArray();
                if (area.SizeOn(land) != ecosystem.AreaOf(i) || area.Cells.Where((cell, at) => Mathf.Abs(cell - saved[at]) * MutatedAreaCalculator.Unit > AreaTolerance).Any())
                    yield return $"{area.Site.Id}: 변이한 지역을 다시 재야 함";
                if (area.Covers(field.Entry.position))
                    yield return $"{area.Site.Id}: 변이한 지역이 정문 앞에 닿음";
                foreach (HabitatSiteEntry site in ecosystem.Sites.Where(s => s.Kind is HerdKind.Goblin or HerdKind.GoblinPost or HerdKind.Orc && area.Covers(s, field.SpawnPoints)))
                    yield return $"{area.Site.Id}: 변이한 지역이 {site.Id}에 닿음";
                foreach (AreaEntry other in areas.Skip(i + 1).Where(o => o.View != area.View && area.Spots(land).Any(o.Covers)))
                    yield return $"{area.Site.Id}·{other.Site.Id}: 변이한 지역이 겹침";
            }
        }
        #endregion

        #region MeasureAreas - 생태계의 후보 차례로, 씬의 지형에서 문마다 땅 표면을 따라 잰 거리. 칸으로 이어 가서 생기는 오차는 평지에서 똑같이 잰 값으로 나눠 없앰
        /// <param name="field">씬의 현장 참조 (차원문 후보 자리의 이름 = 생태계의 자리 id)</param>
        /// <param name="ecosystem">생태계 데이터</param>
        static AreaEntry[] MeasureAreas(FieldView field, EcosystemSO ecosystem)
        {
            AreaEntry[] areas = ecosystem.Candidates.Select(site =>
            {
                // 이 후보가 딸린 차원문
                PortalView portal = field.Portals.First(p => p.Sites.Any(s => s.name == site.Id));
                return new AreaEntry { Site = site, View = portal.Area, Door = portal.Sites.First(s => s.name == site.Id).position };
            }).ToArray();
            // 문마다 둘레의 땅 높이 (맨 뒤는 견줄 평지), 거기서 잰 거리
            float[][] heights = areas.Select(area => HeightsAround(area.Door)).Append(new float[HeightSide * HeightSide]).ToArray();
            var walks = new float[heights.Length][];
            Parallel.For(0, heights.Length, i => walks[i] = WalkFrom(heights[i]));
            // 칸마다 평지에서 잰 값을 곧은 거리로 고치는 배수 (문이 선 칸은 0)
            float[] fixes = walks[^1].Select((walk, cell) => Straight(cell) / Mathf.Max(walk, 1f)).ToArray();
            for (int i = 0; i < areas.Length; i++)
                areas[i].Cells = walks[i].Select((walk, cell) => (ushort)Mathf.Min(ushort.MaxValue, Mathf.RoundToInt(walk * fixes[cell] / MutatedAreaCalculator.Unit))).ToArray();
            return areas;
        }
        #endregion

        #region Straight - 문에서 칸까지 곧은 거리 (m)
        /// <param name="cell">칸 번호</param>
        static float Straight(int cell) => new Vector2(cell % MutatedAreaCalculator.Side - MutatedAreaCalculator.HalfCells, cell / MutatedAreaCalculator.Side - MutatedAreaCalculator.HalfCells).magnitude * MutatedAreaCalculator.CellSize;
        #endregion

        #region HeightsAround - 문 둘레의 땅 높이 (2m마다. 바다는 물낯을 평평한 땅으로 봄)
        /// <param name="door">문 자리</param>
        static float[] HeightsAround(Vector3 door)
        {
            // 높이 (줄은 남→북, 칸은 서→동)
            var heights = new float[HeightSide * HeightSide];
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                // 지형 장의 남서쪽 구석과 크기, 문 둘레의 남서쪽 구석에서 본 자리
                Vector3 corner = terrain.transform.position, size = terrain.terrainData.size;
                float west = corner.x - door.x + HeightSide / 2 * HeightStep, south = corner.z - door.z + HeightSide / 2 * HeightStep;
                for (int z = Mathf.Max(0, Mathf.CeilToInt(south / HeightStep)); z < HeightSide && z * HeightStep < south + size.z; z++)
                for (int x = Mathf.Max(0, Mathf.CeilToInt(west / HeightStep)); x < HeightSide && x * HeightStep < west + size.x; x++)
                    heights[z * HeightSide + x] = Mathf.Max(0f, corner.y + terrain.terrainData.GetInterpolatedHeight((x * HeightStep - west) / size.x, (z * HeightStep - south) / size.z));
            }

            return heights;
        }
        #endregion

        #region WalkFrom - 가운데(문)에서 칸마다 땅 표면을 따라간 가장 짧은 거리
        /// <param name="heights">문 둘레의 땅 높이</param>
        static float[] WalkFrom(float[] heights)
        {
            // 칸마다 지금까지 가장 짧은 거리
            var walks = new float[MutatedAreaCalculator.Side * MutatedAreaCalculator.Side];
            Array.Fill(walks, WalkLimit);
            // 거리로 묶은 칸 (한 번에 적어도 칸 한 변은 가니, 가까운 묶음부터 보면 한 묶음 안의 차례는 상관없음)
            var waves = new List<int>[(int)WalkLimit / MutatedAreaCalculator.CellSize];
            for (int i = 0; i < waves.Length; i++) waves[i] = new List<int>();
            walks[walks.Length / 2] = 0f;
            waves[0].Add(walks.Length / 2);
            for (int wave = 0; wave < waves.Length; wave++)
            foreach (int cell in waves[wave])
            {
                if (walks[cell] < wave * MutatedAreaCalculator.CellSize) continue;
                foreach (Vector2Int stride in Strides)
                {
                    // 이어 갈 칸
                    int x = cell % MutatedAreaCalculator.Side + stride.x, z = cell / MutatedAreaCalculator.Side + stride.y, next = z * MutatedAreaCalculator.Side + x;
                    if (x < 0 || z < 0 || x >= MutatedAreaCalculator.Side || z >= MutatedAreaCalculator.Side || walks[next] <= walks[cell] + stride.magnitude * MutatedAreaCalculator.CellSize) continue;
                    // 거기까지 간 거리
                    float walk = walks[cell] + Length(heights, cell, stride);
                    if (walk >= walks[next]) continue;
                    walks[next] = walk;
                    waves[(int)walk / MutatedAreaCalculator.CellSize].Add(next);
                }
            }

            return walks;
        }
        #endregion

        #region Length - 칸에서 그쪽 칸까지 땅 표면을 따라 잰 길이 (2m마다 높이를 보고, 높낮이는 2.5배로 침)
        /// <param name="heights">문 둘레의 땅 높이</param>
        /// <param name="cell">떠나는 칸</param>
        /// <param name="stride">갈 쪽 (칸 수)</param>
        static float Length(float[] heights, int cell, Vector2Int stride)
        {
            // 높이 칸으로 본 떠나는 자리, 높이를 보는 수, 한 번에 가는 평면 거리
            const int scale = MutatedAreaCalculator.CellSize / HeightStep;
            Vector2 from = new Vector2(cell % MutatedAreaCalculator.Side, cell / MutatedAreaCalculator.Side) * scale;
            int steps = Mathf.Max(Mathf.Abs(stride.x), Mathf.Abs(stride.y)) * scale;
            float flat = stride.magnitude * MutatedAreaCalculator.CellSize / steps, length = 0f, last = HeightIn(heights, from);
            for (int i = 1; i <= steps; i++)
            {
                // 다음 자리의 높이
                float height = HeightIn(heights, from + (Vector2)stride * (scale * i / (float)steps));
                length += new Vector2(flat, (height - last) * ClimbCost).magnitude;
                last = height;
            }

            return length;
        }
        #endregion

        #region HeightIn - 높이 칸 사이의 땅 높이 (곧게 이음)
        /// <param name="heights">문 둘레의 땅 높이</param>
        /// <param name="at">높이 칸으로 본 자리</param>
        static float HeightIn(float[] heights, Vector2 at)
        {
            // 남서쪽 칸과 거기서 간 만큼
            int x = Mathf.Min((int)at.x, HeightSide - 2), z = Mathf.Min((int)at.y, HeightSide - 2), low = z * HeightSide + x;
            return Mathf.Lerp(Mathf.Lerp(heights[low], heights[low + 1], at.x - x), Mathf.Lerp(heights[low + HeightSide], heights[low + HeightSide + 1], at.x - x), at.y - z);
        }
        #endregion

        #region Divisor - 가장 큰 공약수
        /// <param name="a">0 이상</param>
        /// <param name="b">0 이상</param>
        static int Divisor(int a, int b) => b == 0 ? a : Divisor(b, a % b);
        #endregion
    }
}
