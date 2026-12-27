using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 김: 분화구 연기, 온천 기슭의 웅덩이와 비탈에서 나는 김, 급류의 물안개. 줄기마다 네모 하나이고 셰이더(Mage/Steam)가 눈 쪽으로 돌려 피어오르게 함</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>김이 나는 땅 (도면 이름)</summary>
        const string SpringLand = "온천 기슭";

        /// <summary>물 파일에서 늪과 온천을 뜻하는 갈래</summary>
        const int SpringKind = 4;

        /// <summary>온천 하나에서 나는 김의 수 (물낯, 둘레 비탈)와 비탈의 김이 나는 거리 (m)</summary>
        const int PoolSteams = 5, SlopeSteams = 5;

        /// <summary>온천 가운데에서 비탈의 김까지의 거리 (m)</summary>
        const float SlopeNear = 35f, SlopeFar = 130f;

        /// <summary>물안개가 피는 강의 기울기와 물안개 사이의 거리 (m)</summary>
        const float RapidSlope = 0.28f, MistGap = 15f;

        #region LaySteam - 분화구, 온천, 급류에 김을 놓음 (늘 같은 자리)
        /// <param name="pools">고인 물</param>
        /// <param name="rivers">강마다의 마디</param>
        /// <param name="root">에셋을 둘 곳 (땅 지도도 여기 있음)</param>
        void LaySteam(PoolEntry[] pools, (Vector3 middle, Vector3 side)[][] rivers, string root)
        {
            var random = new System.Random(5);
            var map = AssetDatabase.LoadAssetAtPath<LandMapSO>(root + "/LandMap.asset");
            var land = new LandMapService(map);
            MeshEntry smoke = new(), steam = new(), mist = new();
            // 분화구: 큰 줄기 하나와 낮은 둘
            Vector2 crater = CraterMiddle();
            var mouth = new Vector3(crater.x, pools.First(p => p.Kind == CraterKind).Level, crater.y);
            Add(smoke, mouth, 440f, 950f, 1f);
            Add(smoke, mouth + new Vector3(-45f, 0f, 20f), 280f, 560f, 0.85f);
            Add(smoke, mouth + new Vector3(40f, 0f, -25f), 240f, 420f, 0.85f);

            // 온천: 웅덩이의 물낯과 그 둘레의 비탈
            foreach (PoolEntry pool in pools.Where(p => p.Kind == SpringKind && IsSpring(p.Parts[0].center)))
            {
                for (int i = 0; i < PoolSteams; i++)
                {
                    Rect part = pool.Parts[random.Next(pool.Parts.Length)];
                    Add(steam, new Vector3(Roll(part.xMin, part.xMax), pool.Level, Roll(part.yMin, part.yMax)), Roll(14f, 26f), Roll(11f, 20f), Roll(0.6f, 1f));
                }

                for (int i = 0; i < SlopeSteams; i++)
                {
                    // 온천 가운데에서 아무 쪽으로
                    Vector2 spot = pool.Parts[pool.Parts.Length / 2].center + Turn(Roll(0f, 360f)) * Roll(SlopeNear, SlopeFar);
                    if (IsSpring(spot))
                        Add(steam, new Vector3(spot.x, HeightAt(spot.x, spot.y) - 0.3f, spot.y), Roll(6f, 12f), Roll(8f, 17f), Roll(0.5f, 0.9f));
                }
            }

            // 급류: 가파른 데마다 간격을 두고
            foreach ((Vector3 middle, Vector3 side)[] nodes in rivers)
            {
                float since = MistGap;
                for (int i = 1; i < nodes.Length; i++)
                {
                    Vector3 step = nodes[i].middle - nodes[i - 1].middle;
                    float gap = new Vector2(step.x, step.z).magnitude;
                    since += gap;
                    if (since < MistGap || -step.y / gap < RapidSlope)
                        continue;

                    Add(mist, nodes[i].middle, Roll(20f, 28f), Roll(6f, 10f), Roll(0.5f, 0.9f));
                    since = 0f;
                }
            }

            Place(smoke, "CraterSmoke", Dress("Steam_Crater", new Color(0.5f, 0.47f, 0.46f, 0.92f), new Color(1.1f, 0.34f, 0.06f), 14f), root);
            Place(steam, "SpringSteam", Dress("Steam_Spring", new Color(0.96f, 0.98f, 1f, 0.7f), Color.black, 1.6f), root);
            Place(mist, "RiverMist", Dress("Steam_River", new Color(0.95f, 0.98f, 1f, 0.45f), Color.black, 1.2f), root);
            Note($"김 {steam.Points.Count / 4}줄기, 물안개 {mist.Points.Count / 4}줄기");

            bool IsSpring(Vector2 spot) => land.LandAt(new Vector3(spot.x, 0f, spot.y)) is var at && at < map.Names.Length && map.Names[at] == SpringLand;
            float Roll(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            static Vector2 Turn(float degrees) => new(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));
            Material Dress(string name, Color color, Color ember, float rise) => EnsureMaterial(root, name, "Mage/Steam", material =>
            {
                material.color = color;
                material.SetColor("_Ember", ember);
                material.SetFloat("_Rise", rise);
                material.SetTexture("_NoiseTex", EnsureNoise(root));
            });
            void Add(MeshEntry draft, Vector3 foot, float width, float height, float strength) => AddSteam(draft, foot, width, height, (float)random.NextDouble(), strength);
        }
        #endregion

        #region AddSteam - 김 한 줄기: 밑동에 세운 네모 하나 (점마다 줄기의 크기, 뽑기, 짙기를 넘김). 셰이더가 월드 방향으로 돌리므로 놓은 오브젝트를 돌리거나 키우면 안 됨
        /// <param name="draft">넣을 면</param>
        /// <param name="foot">밑동</param>
        /// <param name="width">너비 (m)</param>
        /// <param name="height">높이 (m)</param>
        /// <param name="pick">줄기마다 다른 값 (0~1, 피어오르는 때)</param>
        /// <param name="strength">짙기 (0~1)</param>
        static void AddSteam(MeshEntry draft, Vector3 foot, float width, float height, float pick, float strength)
        {
            int start = draft.Points.Count;
            foreach ((float x, float y) in new[] { (-1f, 0f), (-1f, 1f), (1f, 1f), (1f, 0f) })
            {
                draft.Points.Add(foot + new Vector3(x * width / 2f, y * height, 0f));
                draft.Uvs.Add(new Vector2(x, y));
                draft.Extras.Add(new Vector4(width, height, pick, strength));
            }

            foreach (int offset in new[] { 0, 1, 2, 0, 2, 3 })
                draft.Triangles.Add(start + offset);
        }
        #endregion
    }
}
