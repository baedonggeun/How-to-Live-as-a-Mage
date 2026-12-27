using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>섬 만들기 창 - 자원 모양: 마력 결정 (옅은 = 낮은 바위에 손가락만 하게, 짙은 = 붉은 땅 틈에서, 맑은 = 스스로 빛남). 프리팹 하나 = 돋은 한 무더기</summary>
    public sealed partial class IslandWindow
    {
        #region MakePaleManaCrystal - 옅은 마력 결정: 낮은 바위에 허옇게 낀 껍질마다 손가락만 한 결정이 촘촘히
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakePaleManaCrystal(string name, string kind)
        {
            const int shape = 2;
            Func<Vector3, Vector3> surface = BoulderSurface(shape);
            // 납작하게 눌러 반쯤 묻은 바위
            Matrix4x4 slab = At(Vector3.up * 0.12f, Quaternion.identity, new Vector3(0.95f, 0.62f, 0.95f));
            // 껍질이 앉은 데 (바위 가운데에서 본 쪽)와 너비
            (Vector3 side, float wide)[] crusts = { (new(0.1f, 1f, 0.05f), 0.42f), (new(0.75f, 0.75f, 0.2f), 0.32f), (new(-0.65f, 0.8f, 0.35f), 0.34f), (new(-0.2f, 0.75f, -0.75f), 0.33f), (new(0.35f, 0.6f, 0.9f), 0.27f) };
            return BlockRock(MakePiece(name, NearResource, FarOf(kind),
                new PartEntry(Stone, (draft, near) => AddRock(draft, slab, shape, near ? 9 : 4), "Rock"),
                new PartEntry(Gem, (draft, near) =>
                {
                    var random = new System.Random(41);
                    foreach ((Vector3 side, float wide) in crusts)
                    {
                        Quaternion turn = Quaternion.LookRotation(side.normalized);
                        // 바위 겉에 붙은 껍질: 가운데에서 둘레로 (이웃한 두 점씩)
                        int edges = near ? 9 : 5;
                        for (int i = 0; i < edges; i++)
                        {
                            Vector3 middle = Skin(0, 0f, 1.05f);
                            draft.Quad(middle, Skin(i, Rough(i), 0.98f), Skin(i + 1, Rough(i + 1), 0.98f), middle, UvOf(Tone.Crust));
                        }

                        // 껍질에서 돋은 결정
                        for (int i = 0; i < (near ? 16 : 5); i++)
                        {
                            float angle = i * 137.5f, gap = wide * 0.85f * Mathf.Sqrt((i + 0.4f) / (near ? 16f : 5f));
                            Vector3 lean = turn * new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * gap, Mathf.Cos(angle * Mathf.Deg2Rad) * gap, 1f);
                            Vector3 foot = slab.MultiplyPoint3x4(surface(lean.normalized) * 0.99f);
                            AddCrystal(draft, At(foot, Quaternion.FromToRotation(Vector3.up, lean + Vector3.up * 0.8f) * Quaternion.Euler(Roll(random, -14f, 14f), angle, Roll(random, -14f, 14f))), near ? 0.02f : 0.05f, near ? Roll(random, 0.1f, 0.2f) : 0.2f, near ? 5 : 3, i % 4 == 0 ? Tone.PalePurple : Tone.Lilac);
                        }

                        // 껍질 둘레의 한 점 (몇째, 가운데에서 벌어진 정도, 겉에서의 깊이)
                        Vector3 Skin(int i, float open, float depth)
                        {
                            float angle = i * Mathf.PI * 2f / edges;
                            return slab.MultiplyPoint3x4(surface((turn * new Vector3(Mathf.Cos(angle) * open, Mathf.Sin(angle) * open, 1f)).normalized) * depth);
                        }

                        float Rough(int i) => wide * (1.35f + 0.3f * Mathf.Sin(i % edges * 2.4f + wide * 30f));
                    }
                }, "Crystal")), 0.85f, 0.8f);
        }
        #endregion

        #region MakeDeepManaCrystal - 짙은 마력 결정: 갈라진 붉은 땅 틈에서 줄지어 돋은 보라 결정
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeDeepManaCrystal(string name, string kind)
        {
            GameObject crack = MakePiece(name, NearResource, FarOf(kind),
                new PartEntry(Matte, (draft, near) =>
                {
                    // 틈 양쪽으로 솟은 붉은 흙 (앞뒤로 긴 두둑 둘)과 어두운 틈
                    int steps = near ? 10 : 5;
                    foreach (float side in new[] { -1f, 1f })
                        for (int i = 0; i < steps; i++)
                        {
                            float low = i / (float)steps, high = (i + 1f) / steps;
                            // 바깥 비탈과 안쪽 벽 (왼쪽 두둑은 거꾸로 감아야 바깥을 봄)
                            foreach ((int from, int to, Tone tone) in new[] { (0, 1, Tone.RedEarth), (1, 2, Tone.RedEarth), (2, 3, Tone.Crack) })
                                if (side > 0f)
                                    draft.Quad(Lip(low, from), Lip(low, to), Lip(high, to), Lip(high, from), UvOf(tone));
                                else
                                    draft.Quad(Lip(high, from), Lip(high, to), Lip(low, to), Lip(low, from), UvOf(tone));

                            // 두둑의 단면 네 점: 바깥 밑, 어깨, 등, 틈 속
                            Vector3 Lip(float t, int point)
                            {
                                float fade = Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.02f, 0.98f))), rough = 1f + 0.22f * Mathf.Sin(t * 19f + side * 2f + point);
                                (float x, float y) = point switch { 0 => (0.78f * fade * rough, -0.2f), 1 => (0.5f * fade * rough, 0.13f * fade), 2 => (0.2f * fade * rough, 0.27f * fade * rough), _ => (0.02f, -0.12f) };
                                return new Vector3(side * x + 0.1f * Mathf.Sin(t * 7f), y, Mathf.Lerp(-1.3f, 1.3f, t));
                            }
                        }
                }, "Earth"),
                new PartEntry(Gem, (draft, near) =>
                {
                    foreach ((Matrix4x4 at, float width, float length) in Shards())
                        AddCrystal(draft, at, width, length, near ? 6 : 4, length > 0.75f ? Tone.Violet : Tone.DarkViolet);
                }, "Crystal"));
            // 줄지어 선 결정에 부딪힘
            var hit = crack.AddComponent<BoxCollider>();
            hit.center = Vector3.up * 0.4f;
            hit.size = new Vector3(0.6f, 0.9f, 2.1f);
            var obstacle = crack.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = hit.center;
            obstacle.size = hit.size;
            obstacle.carving = true;
            return crack;

            // 틈을 따라 선 결정 (자리, 굵기, 길이)
            static IEnumerable<(Matrix4x4 at, float width, float length)> Shards()
            {
                var random = new System.Random(42);
                for (int i = 0; i < 13; i++)
                {
                    float t = (i + 0.5f) / 13f, length = Mathf.Lerp(0.45f, 1.15f, Mathf.Sin(Mathf.PI * t)) * Roll(random, 0.6f, 1.1f);
                    yield return (At(new Vector3(0.1f * Mathf.Sin(t * 7f) + Roll(random, -0.06f, 0.06f), 0f, Mathf.Lerp(-1.1f, 1.1f, t)), Quaternion.Euler(Roll(random, -24f, 24f), Roll(random, 0f, 360f), Roll(random, -30f, 30f))), length * 0.115f, length);
                }
            }
        }
        #endregion

        #region MakeClearManaCrystal - 맑은 마력 결정: 맑은 하늘빛 결정이 부챗살처럼 돋고 스스로 빛남 (둘레를 비추지는 않음)
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeClearManaCrystal(string name, string kind)
        {
            return BlockBody(MakePiece(name, NearResource, FarOf(kind),
                new PartEntry(Gem, (draft, near) =>
                {
                    foreach ((Matrix4x4 at, float width, float length) in Shards())
                        AddCrystal(draft, at, width, length, 6, Tone.Ice);
                }),
                new PartEntry(EnsureShine("ResourceShine_Clear", new Color(0.1f, 0.26f, 0.32f)), (draft, near) =>
                {
                    foreach ((Matrix4x4 at, float width, float length) in Shards())
                    {
                        // 결정을 감싼 빛: 결정에 붙은 것과 한 겹 더 큰 것
                        AddCrystal(draft, at, width * 1.04f, length * 1.01f, 6, Tone.Ice);
                        if (near)
                            AddCrystal(draft, at, width * 1.3f, length * 1.05f, 6, Tone.Ice);
                    }
                }, "Shine")), 0.55f, 1.4f);

            // 가운데가 가장 크고 바깥으로 갈수록 작고 누운 결정 (자리, 굵기, 길이)
            static IEnumerable<(Matrix4x4 at, float width, float length)> Shards()
            {
                var random = new System.Random(43);
                for (int i = 0; i < 11; i++)
                {
                    float turn = i * 137.5f, far = Mathf.Sqrt(i / 11f), length = Mathf.Lerp(1.5f, 0.5f, far) * Roll(random, 0.85f, 1.15f);
                    yield return (At(Around(turn, far * 0.42f, 0f), Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(far * 48f + Roll(random, -5f, 5f), 0f, 0f) * Quaternion.Euler(0f, Roll(random, 0f, 60f), 0f)), length * 0.1f + 0.02f, length);
                }
            }
        }
        #endregion

        #region AddCrystal - 끝이 뾰족한 모난 결정 하나 (위로 자람, 밑은 땅속)
        /// <param name="draft">넣을 면</param>
        /// <param name="at">자리와 자라는 쪽</param>
        /// <param name="width">굵기 (반지름, m)</param>
        /// <param name="length">길이 (m)</param>
        /// <param name="sides">몇 모</param>
        /// <param name="tone">색</param>
        static void AddCrystal(MeshEntry draft, Matrix4x4 at, float width, float length, int sides, Tone tone) =>
            AddTube(draft, at, sides, -length * 0.2f, length, t => t < 0.5f ? width * 0.85f : t < 1f ? width : 0f, new[] { 0f, 0.76f, 1f }, tone);
        #endregion
    }
}
