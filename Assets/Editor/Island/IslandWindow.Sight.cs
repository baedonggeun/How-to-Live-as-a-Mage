using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 볼거리 재기 (노트 '지형 만들기'의 검사 가운데 보이는 것): 아무 데서나 걸을 때 새 볼거리가 보이기까지의 시간, 높은 데서 보이는 볼거리 수, 땅과 땅 사이가 바뀌는 폭</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>플레이어가 걷는 빠르기 (m/초)와 눈높이, 볼거리가 땅에서 솟은 높이 (m)</summary>
        const float WalkSpeed = 5.6f, WalkEye = 1.7f, SightTop = 2.5f;

        /// <summary>새 볼거리가 나와야 하는 시간 (초)과, 이보다 오래 안 나오면 그만 걷는 시간</summary>
        const float SightWait = 60f, SightGiveUp = 120f;

        /// <summary>걷기 시작하는 자리 수 (자리마다 여덟 쪽으로 걸음)</summary>
        const int WalkStarts = 800;

        /// <summary>높은 데로 치는 높이 차 (m)와, 높은 데서는 볼거리가 이 배만큼 먼 데까지 눈에 들어옴 (사이를 가리는 것이 적음)</summary>
        const float HighDrop = 9f, HighReach = 3f;

        /// <summary>화산 김 기둥에서 멀리서도 뚜렷한 데까지의 높이 (m)</summary>
        const float PlumeSeen = 400f;

        /// <summary>땅과 땅 사이를 재는 폭 (m)과, 한 걸음(16m)에 이만큼 넘게 바뀌면 갑자기 바뀐 것</summary>
        const float BorderWidth = 256f, BorderJump = 0.6f;

        /// <summary>볼거리마다 눈에 들어오는 거리 (m, 도면을 만들 때와 같은 값)</summary>
        static readonly Dictionary<string, float> SightReach = new (float reach, string names)[]
        {
            (50f, "멧돼지, 늑대, 표범, 슬라임, 토끼, 검은 진주, 거미 비단, 먹물버섯, 곰보버섯, 빛버섯"), (60f, "드라이어드"), (70f, "물웅덩이"), (110f, "큰 바위"),
            (135f, "불씨꽃, 벼락 맞은 나무, 별똥돌, 사과나무, 바람꽃, 버드나무, 참나무, 초롱꽃, 외톨이 나무, 마른 나무"), (140f, "쉴 자리"), (150f, "작은 호수"),
            (200f, "수정 동굴, 화산, 하늘섬, 가라앉은 신전"), (300f, "하피, 독수리, 오크, 야영지"),
        }.SelectMany(group => group.names.Split(", ").Select(name => (name, group.reach))).ToDictionary(pair => pair.name, pair => pair.reach, StringComparer.Ordinal);

        /// <summary>위 표에 없는 볼거리가 눈에 들어오는 거리 (m)</summary>
        const float SightReachElse = 90f;

        /// <summary>검사 칸마다의 땅 높이 (재는 동안만 씀. 시야를 수백만 번 재므로 지형에 매번 묻지 않음)</summary>
        float[,] _ground;

        #region CheckSights - 세 가지를 재서 적음 (어긋난 자리는 가장 나쁜 것부터)
        void CheckSights()
        {
            // 길목(여울·건널목) 말고는 다 볼거리
            SiteEntry[] sights = Plan.sites.Where(s => s.k != "ford" && s.k != "crust").ToArray();
            Dictionary<Vector2Int, Vector3> reached = Walk(Terrain.activeTerrains.ToDictionary(t => TileOf(t.transform.position.x + 1f, t.transform.position.z + 1f)));
            _ground = ReadGround();
            CheckWalks(sights, reached);
            CheckHeights(sights, reached);
            CheckBorders(reached);
            _ground = null;
        }
        #endregion

        #region ReadGround - 섬 전체의 땅 높이를 검사 칸마다 떠 놓음 ([동쪽, 북쪽]. 바다는 0)
        float[,] ReadGround()
        {
            // 지형 한 장의 칸 수
            int cells = Mathf.RoundToInt(Plan.tile / CheckStep);
            var ground = new float[Plan.cols * cells, Plan.rows * cells];
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                Vector3 corner = terrain.transform.position;
                Vector2Int first = CellOf(corner.x + 1f, corner.z + 1f);
                for (int z = 0; z < cells; z++)
                for (int x = 0; x < cells; x++)
                    ground[first.x + x, first.y + z] = corner.y + terrain.SampleHeight(corner + new Vector3(x + 0.5f, 0f, z + 0.5f) * CheckStep);
            }

            return ground;
        }
        #endregion

        #region GroundAt - 떠 놓은 땅 높이 (섬 밖은 0)
        /// <param name="x">동쪽 (m)</param>
        /// <param name="z">북쪽 (m)</param>
        float GroundAt(float x, float z)
        {
            Vector2Int cell = CellOf(x, z);
            return cell.x >= 0 && cell.y >= 0 && cell.x < _ground.GetLength(0) && cell.y < _ground.GetLength(1) ? _ground[cell.x, cell.y] : 0f;
        }
        #endregion

        #region CheckWalks - 아무 데서나 여덟 쪽으로 곧게 걸으며 처음엔 안 보이던 볼거리가 보이기까지의 시간
        /// <param name="sights">볼거리</param>
        /// <param name="reached">걸어서 닿는 칸 → 설 데</param>
        void CheckWalks(SiteEntry[] sights, Dictionary<Vector2Int, Vector3> reached)
        {
            // 늘 같은 자리에서 걷기 시작함
            var random = new System.Random(7);
            Vector3[] spots = reached.Values.ToArray();
            Vector3[] starts = Enumerable.Range(0, WalkStarts).Select(_ => spots[random.Next(spots.Length)]).ToArray();
            // 걸린 시간과 걷기 시작한 자리 (땅 높이를 떠 놓아서 여러 스레드로 나눠 잼)
            (float seconds, Vector3 from)[] waits = starts.AsParallel().AsOrdered().SelectMany(from =>
            {
                // 걷는 동안 볼 수 있는 볼거리와 저마다 보이는 거리
                (SiteEntry site, float reach)[] near = sights.Select(s => (site: s, reach: Reach(s)))
                    .Where(s => new Vector2(s.site.x - from.x, s.site.z - from.z).magnitude < SightGiveUp * WalkSpeed + s.reach).ToArray();
                return Enumerable.Range(0, 8).Select(turn => WaitFor(from, Quaternion.Euler(0f, turn * 45f, 0f) * Vector3.forward * CheckStep, near)).Where(s => s != null).Select(s => (s.Value, from));
            }).ToArray();
            float[] sorted = waits.Select(w => w.seconds).OrderBy(s => s).ToArray();
            Note($"새 볼거리까지 (걸음 {sorted.Length}번): 가운데 {sorted[sorted.Length / 2]:0}초, 열에 아홉은 {sorted[sorted.Length * 9 / 10]:0}초 안, {SightWait:0}초 넘는 것 {100f * sorted.Count(s => s > SightWait) / sorted.Length:0.0}%");
            // 자리마다 여덟 쪽 평균이 가장 긴 데
            Note("가장 허전한 데: " + string.Join(", ", waits.GroupBy(w => w.from).Where(g => g.Count() >= 4).Select(g => (from: g.Key, mean: g.Average(w => w.seconds)))
                .OrderByDescending(g => g.mean).Take(12).Select(g => $"({g.from.x:0}, {g.from.z:0}) {g.mean:0}초")));

            // 새 볼거리가 보이기까지의 시간 (그 전에 벼랑이나 물에 막히면 없음)
            float? WaitFor(Vector3 from, Vector3 step, (SiteEntry site, float reach)[] near)
            {
                // 시작할 때 이미 보이는 것을 뺀 나머지
                (SiteEntry site, float reach)[] fresh = near.Where(s => !Sees(from, s.site, s.reach)).ToArray();
                for (int n = 1; n * CheckStep / WalkSpeed < SightGiveUp; n++)
                {
                    Vector3 at = from + step * n;
                    if (!reached.TryGetValue(CellOf(at.x, at.z), out Vector3 stand))
                        return null;
                    if (fresh.Any(s => Sees(stand, s.site, s.reach)))
                        return n * CheckStep / WalkSpeed;
                }

                return SightGiveUp;
            }
        }
        #endregion

        #region Reach - 걷는 동안 볼거리가 눈에 들어오는 거리 (m)
        /// <param name="site">볼거리</param>
        static float Reach(SiteEntry site) => SightReach.TryGetValue(site.t, out float reach) ? reach : SightReachElse;
        #endregion

        #region CheckHeights - 언덕 꼭대기와 벼랑 끝마다 보이는 볼거리 수
        /// <param name="sights">볼거리</param>
        /// <param name="reached">걸어서 닿는 칸 → 설 데</param>
        void CheckHeights(SiteEntry[] sights, Dictionary<Vector2Int, Vector3> reached)
        {
            // 섬 어디서나 방향을 잡아 주는 큰 것 둘: 하늘섬 산의 가장 높은 데와 화산 김 기둥
            Vector2Int peak = CellOf(0f, 0f);
            for (int z = 0; z < _ground.GetLength(1); z++)
            for (int x = 0; x < _ground.GetLength(0); x++)
                if (_ground[x, z] > _ground[peak.x, peak.y])
                    peak = new Vector2Int(x, z);
            Vector2 crater = CraterMiddle();
            Vector3[] marks =
            {
                new(Plan.originX + (peak.x + 0.5f) * CheckStep, _ground[peak.x, peak.y] + SightTop, Plan.originZ + (peak.y + 0.5f) * CheckStep),
                new(crater.x, GroundAt(crater.x, crater.y) + PlumeSeen, crater.y),
            };

            // 높은 데마다 보이는 볼거리 수와 큰 것 수 (32m마다 봄)
            (int count, int marks, Vector3 at)[] seen = reached.Where(r => (r.Key.x & 3) == 0 && (r.Key.y & 3) == 0).Select(r => r.Value).ToArray().AsParallel().AsOrdered()
                .Where(IsHigh).Select(at => (sights.Count(s => Sees(at, s, Reach(s) * HighReach)), marks.Count(m => Clear(at, m)), at)).ToArray();
            (int count, int marks, Vector3 at)[] poor = seen.Where(s => s.count + s.marks < 2).ToArray();
            Note($"언덕과 벼랑 위 {seen.Length}곳: 볼거리가 둘 이상 보이는 데 {100f * (seen.Length - poor.Length) / seen.Length:0.0}% (하늘섬 산과 화산 김 기둥을 빼면 {100f * seen.Count(s => s.count >= 2) / seen.Length:0.0}%), 평균 {seen.Average(s => s.count):0.0}개");
            if (poor.Length > 0)
                Note("덜 보이는 데: " + string.Join(", ", poor.GroupBy(p => new Vector2Int(Mathf.RoundToInt(p.at.x / 200f), Mathf.RoundToInt(p.at.z / 200f))).OrderByDescending(g => g.Count()).Take(12)
                    .Select(g => $"({g.Average(p => p.at.x):0}, {g.Average(p => p.at.z):0}) {g.Count()}곳")));

            // 바로 곁이 뚝 떨어지거나, 멀리까지 다 낮은 데
            bool IsHigh(Vector3 at)
            {
                float[] near = Around(at, 16f), far = Around(at, 90f);
                return near.Min() < at.y - HighDrop || far.Max() < at.y && far.Average() < at.y - HighDrop;
            }

            // 둘레 여덟 쪽의 높이
            float[] Around(Vector3 at, float away) => Enumerable.Range(0, 8).Select(i => i * Mathf.PI / 4f).Select(a => GroundAt(at.x + Mathf.Cos(a) * away, at.z + Mathf.Sin(a) * away)).ToArray();
        }
        #endregion

        #region CheckBorders - 땅 이름이 바뀌는 데를 가로질러, 바닥(풀·숲 바닥·눈·화산재)이 갑자기 바뀌는 데가 있는지
        /// <param name="reached">걸어서 닿는 칸 → 설 데</param>
        void CheckBorders(Dictionary<Vector2Int, Vector3> reached)
        {
            var land = new LandMapService(AssetDatabase.LoadAssetAtPath<LandMapSO>(IslandRoot + "/LandMap.asset"));
            TerrainLayer[] kinds = new[] { 0, 1, 5, 6 }.Select(i => EnsureLayers(IslandRoot)[i]).ToArray();
            Dictionary<Vector2Int, Terrain> tiles = Terrain.activeTerrains.ToDictionary(t => TileOf(t.transform.position.x + 1f, t.transform.position.z + 1f));
            // 지형마다 한 번만 읽는 바닥 칠
            var paints = new Dictionary<Terrain, float[,,]>();
            int crossed = 0;
            var sudden = new List<Vector3>();
            foreach (Vector3 from in reached.Where(r => r.Key.x % 12 == 0 && r.Key.y % 12 == 0).Select(r => r.Value))
                foreach (Vector3 way in new[] { Vector3.right, Vector3.forward })
                {
                    // 땅 이름이 다른 두 자리
                    Vector3 to = from + way * BorderWidth;
                    if (land.LandAt(from) == land.LandAt(to) || !reached.ContainsKey(CellOf(to.x, to.z)))
                        continue;

                    crossed++;
                    float[] last = Mix(from);
                    for (float d = 16f; d <= BorderWidth; d += 16f)
                    {
                        float[] next = Mix(from + way * d);
                        if (last != null && next != null && last.Zip(next, (a, b) => Mathf.Abs(a - b)).Sum() / 2f > BorderJump)
                            sudden.Add(from + way * d);
                        last = next;
                    }
                }

            Note($"땅과 땅 사이 {crossed}줄: 바닥이 한 걸음(16m)에 {BorderJump * 100f:0}% 넘게 바뀌는 데 {sudden.Count}곳" + (sudden.Count == 0 ? "" : ": " + string.Join(", ", sudden.Take(10).Select(s => $"({s.x:0}, {s.z:0})"))));

            // 그 자리 바닥의 비율 (바위·모래·진흙은 물가와 벼랑이라 뺌. 거의 그것뿐이면 없음)
            float[] Mix(Vector3 at)
            {
                Terrain terrain = tiles[TileOf(at.x, at.z)];
                TerrainData data = terrain.terrainData;
                Vector3 local = (at - terrain.transform.position) / data.size.x * data.alphamapResolution;
                int x = Mathf.Clamp((int)local.x, 0, data.alphamapResolution - 1), z = Mathf.Clamp((int)local.z, 0, data.alphamapResolution - 1);
                if (!paints.TryGetValue(terrain, out float[,,] paint))
                    paints.Add(terrain, paint = data.GetAlphamaps(0, 0, data.alphamapResolution, data.alphamapResolution));
                TerrainLayer[] layers = data.terrainLayers;
                float[] mix = kinds.Select(k => Array.IndexOf(layers, k)).Select(i => i < 0 ? 0f : paint[z, x, i]).ToArray();
                return mix.Sum() < 0.35f ? null : mix.Select(m => m / mix.Sum()).ToArray();
            }
        }
        #endregion

        #region Sees - 눈높이에서 볼거리까지 땅에 안 가리는지
        /// <param name="from">선 자리</param>
        /// <param name="site">볼거리</param>
        /// <param name="reach">보이는 거리 (m)</param>
        bool Sees(Vector3 from, SiteEntry site, float reach)
        {
            float dx = site.x - from.x, dz = site.z - from.z;
            return dx * dx + dz * dz <= reach * reach && Clear(from, new Vector3(site.x, GroundAt(site.x, site.z) + SightTop, site.z));
        }
        #endregion

        #region Clear - 눈높이에서 한 점까지 땅에 안 가리는지
        /// <param name="from">선 자리</param>
        /// <param name="to">볼 점</param>
        bool Clear(Vector3 from, Vector3 to)
        {
            Vector3 eye = from + Vector3.up * WalkEye;
            float away = new Vector2(to.x - from.x, to.z - from.z).magnitude;
            for (float d = CheckStep; d < away - CheckStep; d += CheckStep)
            {
                Vector3 line = Vector3.Lerp(eye, to, d / away);
                if (GroundAt(line.x, line.z) > line.y + 0.3f)
                    return false;
            }

            return true;
        }
        #endregion
    }
}
