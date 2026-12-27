using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 자원 모양: 특수 재료 (만드라고라와 그 큰 나무, 거미 비단, 벼락 맞은 나무, 검은 진주, 별똥돌)</summary>
    public sealed partial class IslandWindow
    {
        #region MakeMandragora - 만드라고라: 넓은 잎이 땅에 둥글게 퍼지고, 가운데로 사람 머리 같은 뿌리 끝이 나옴
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeMandragora(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
        {
            // 뿌리 끝: 둥근 머리와 양쪽으로 벋은 어깨
            AddBall(draft, At(Vector3.up * 0.06f, Quaternion.identity, new Vector3(1f, 1.15f, 1f)), 0.13f, near ? 8 : 5, near ? 5 : 3, Tone.Wood);
            foreach (float side in new[] { -1f, 1f })
                AddStrand(draft, Matrix4x4.identity, near ? 6 : 4, t => Mathf.Lerp(0.065f, 0.02f, t), Tone.Wood, new Vector3(side * 0.06f, 0.05f, 0f), new Vector3(side * 0.2f, 0.07f, 0.03f), new Vector3(side * 0.34f, -0.06f, 0.05f));
            for (int i = 0; i < (near ? 15 : 8); i++)
            {
                // 잎 하나: 안쪽은 서고 바깥은 누움. 끝이 처짐
                float far = i / (near ? 15f : 8f);
                Matrix4x4 leaf = At(Around(i * 137.5f, 0.05f, 0.1f), Quaternion.Euler(Mathf.Lerp(-62f, -24f, far), i * 137.5f, 0f));
                AddLeaf(draft, leaf, Mathf.Lerp(0.42f, 0.72f, far), Mathf.Lerp(0.16f, 0.26f, far), i % 3 == 0 ? Tone.Leaf : Tone.DarkLeaf, 0.22f, Mathf.Lerp(0.02f, 0.16f, far));
            }

            for (int i = 0; i < (near ? 6 : 3); i++)
            {
                // 가운데에 모인 보라 꽃
                Matrix4x4 bloom = At(Around(i * 137.5f, 0.05f + i * 0.018f, 0.36f + i % 3 * 0.05f), Quaternion.Euler(0f, i * 137.5f, 0f) * Quaternion.Euler(20f, 0f, 0f));
                AddTube(draft, bloom, 3, -0.24f, 0f, _ => 0.009f, new[] { 0f, 1f }, Tone.PaleLeaf);
                AddBloom(draft, bloom, 5, near ? 0.09f : 0.13f, near ? 0.06f : 0.1f, 55f, Tone.PalePurple);
            }
        }));
        #endregion

        #region MakeMandragoraTree - 만드라고라가 밑에 나는 큰 나무: 숲의 큰 고목과 같은 나무 (그 프리팹이 진짜 나무로 바뀌면 같이 바뀜)
        static GameObject MakeMandragoraTree()
        {
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{IslandRoot}/Tree_Ancient.prefab"));
            return Block(tree, 0.7f, 4f);
        }
        #endregion

        #region MakeSpiderSilk - 거미 비단: 실로 칭칭 감긴 흰 뭉치 셋에서 실이 땅으로 뻗음
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeSpiderSilk(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
        {
            foreach ((Vector3 place, Vector3 half, float turn) in new[] { (new Vector3(0f, 0.42f, 0f), new Vector3(0.42f, 0.55f, 0.42f), 0f), (new Vector3(0.55f, 0.26f, 0.2f), new Vector3(0.46f, 0.32f, 0.33f), 40f), (new Vector3(-0.35f, 0.24f, 0.48f), new Vector3(0.34f, 0.3f, 0.42f), 115f) })
            {
                Matrix4x4 bundle = At(place, Quaternion.Euler(0f, turn, 0f), half);
                AddBall(draft, bundle, 1f, near ? 10 : 6, near ? 7 : 4, Tone.Silk);
                // 뭉치를 감은 굵은 실 (비스듬한 고리)
                for (int ring = 0; near && ring < 6; ring++)
                {
                    Quaternion tilt = Quaternion.Euler(ring * 31f - 70f, ring * 67f, 0f);
                    AddTube(draft, bundle * At(Vector3.zero, tilt), 12, -0.045f, 0.045f, t => t is <= 0f or >= 1f ? 0.96f : 1.05f, new[] { 0f, 0.5f, 1f }, Tone.DimSilk);
                }
            }

            // 뭉치 위에서 땅으로 처지며 뻗은 실과, 그 사이를 가로지른 실 (그물). 두 군데는 비움
            const int threads = 14;
            for (int i = 0; i < threads; i++)
            {
                AddStrand(draft, Matrix4x4.identity, 3, _ => near ? 0.011f : 0.02f, Tone.Silk, Enumerable.Range(0, 5).Select(k => Web(i, k / 4f)).ToArray());
                for (int rung = 1; near && i % 7 != 3 && rung < 6; rung++)
                {
                    Vector3 from = Web(i, rung / 6f), to = Web(i + 1, rung / 6f);
                    AddStrand(draft, Matrix4x4.identity, 3, _ => 0.006f, Tone.Silk, from, (from + to) / 2f + Vector3.down * 0.03f, to);
                }
            }

            // 실 하나의 한 점 (몇째 실, 뭉치 0에서 땅 1까지)
            static Vector3 Web(int thread, float t)
            {
                thread %= threads;
                Vector3 from = Around(thread * 360f / threads, 0.16f, 0.92f), to = Around(thread * 360f / threads + 5f, 1.45f + thread * 5 % 7 * 0.09f, -0.12f);
                return Vector3.Lerp(from, to, t) + Vector3.down * (0.22f * Mathf.Sin(Mathf.PI * t) * (1f - t * 0.6f));
            }
        }));
        #endregion

        #region MakeStruckTree - 벼락 맞은 나무: 가운데가 쪼개져 숯이 된 마른 나무. 밤에는 쪼개진 속이 벌겋고 불꽃이 튐
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeStruckTree(string name, string kind)
        {
            // 쪼개진 두 쪽이 뻗은 길 (한쪽은 더 높고 한쪽은 부러짐)
            Vector3[][] halves =
            {
                new Vector3[] { new(-0.03f, 0.7f, 0f), new(-0.3f, 2.7f, 0.04f), new(-0.8f, 4.6f, 0.12f), new(-1.1f, 6.3f, 0.05f), new(-1.5f, 7.9f, 0.15f) },
                new Vector3[] { new(0.03f, 0.7f, 0f), new(0.42f, 2.6f, -0.04f), new(1.02f, 4.1f, -0.12f), new(1.6f, 5.3f, -0.1f) },
            };
            Material ember = EnsureShine("ResourceShine_Ember", new Color(1f, 0.32f, 0.06f));
            GameObject tree = BlockBody(MakePiece(name, NearResourceTree, FarTree,
                new PartEntry(Matte, (draft, near) =>
                {
                    // 밑동 (위는 두 쪽 속으로 오므라들어 이음매가 안 보임)
                    AddTube(draft, Matrix4x4.identity, near ? 10 : 6, -RootDepth, 1.9f, t => Mathf.Min(0.52f + 0.32f * Mathf.Exp(-t * 5f), Mathf.Lerp(1.3f, 0.16f, t)), new[] { 0f, 0.22f, 0.4f, 0.68f, 1f }, Tone.DarkBark);
                    for (int i = 0; near && i < 5; i++)
                        AddStrand(draft, Matrix4x4.identity, 5, t => Mathf.Lerp(0.2f, 0.05f, t), Tone.DarkBark, Around(i * 72f, 0.25f, 0.55f), Around(i * 72f + 6f, 0.75f, 0.12f), Around(i * 72f + 14f, 1.25f, -0.65f));
                    for (int half = 0; half < 2; half++)
                    {
                        float inward = half == 0 ? 0.09f : -0.09f;
                        AddStrand(draft, Matrix4x4.identity, near ? 8 : 5, t => Mathf.Lerp(0.36f, half == 0 ? 0.05f : 0.2f, t), Tone.DarkBark, halves[half]);
                        // 안쪽으로 조금 나온 숯
                        AddStrand(draft, Matrix4x4.identity, near ? 8 : 5, t => Mathf.Lerp(0.34f, half == 0 ? 0.03f : 0.17f, t), Tone.Char, halves[half].Select(point => point + new Vector3(inward, 0.02f, 0f)).ToArray());
                        for (int i = 0; i < (near ? 6 : 3); i++)
                        {
                            // 마른 가지 (두 번 꺾임)
                            Vector3 foot = Vector3.Lerp(halves[half][1 + i % 2], halves[half][2 + i % 2], 0.25f + i * 0.13f), out_ = Around((half == 0 ? 270f : 90f) + (i % 2 == 0 ? 52f : -48f) + i * 9f, 1f, 0f);
                            AddStrand(draft, Matrix4x4.identity, near ? 5 : 3, t => Mathf.Lerp(0.085f, 0.012f, t), Tone.DarkBark, foot, foot + out_ * 0.6f + Vector3.up * 0.25f, foot + out_ * 1.05f + Vector3.up * (0.75f + i % 3 * 0.2f), foot + out_ * 1.6f + Vector3.up * (0.95f + i % 3 * 0.4f));
                        }
                    }

                    // 쪼개진 자리에 삐죽삐죽 선 나뭇결과, 부러진 끝
                    for (int i = 0; i < (near ? 11 : 4); i++)
                        AddLeaf(draft, At(new Vector3(Mathf.Lerp(-0.06f, 0.2f, i * 5 % 11 / 10f), 2f, Mathf.Lerp(-0.24f, 0.24f, i / 10f)), Quaternion.Euler(-90f + i * 137 % 26 - 13f, i * 137f, 0f)), 0.45f + i % 4 * 0.2f, 0.13f, i % 3 == 0 ? Tone.Char : Tone.Wood);
                    for (int i = 0; near && i < 5; i++)
                        AddLeaf(draft, At(halves[1][3] + Around(i * 72f, 0.1f, -0.1f), Quaternion.Euler(-78f, i * 72f, 0f)), 0.35f + i % 3 * 0.14f, 0.12f, Tone.Wood);
                }),
                new PartEntry(ember, (draft, near) =>
                {
                    // 숯 사이에 남은 불씨 줄
                    for (int half = 0; half < 2; half++)
                        for (int line = 0; line < (near ? 3 : 1); line++)
                            AddRibbon(draft, Matrix4x4.identity, Vector3.forward, t => (near ? 0.05f : 0.16f) * (1f - t * 0.7f), Tone.Orange,
                                halves[half].Take(4 - half).Select((point, i) => point + new Vector3((half == 0 ? 1f : -1f) * Mathf.Lerp(0.45f, 0.24f, i / 3f), 0.05f, (line - (near ? 1 : 0)) * 0.13f + Mathf.Sin(i * 2f + line) * 0.05f)).ToArray());
                }, "Ember", LookNight)), 0.5f);
            AddSparks(tree, ember);
            return tree;
        }
        #endregion

        #region AddSparks - 밤에 쪼개진 틈에서 튀는 불꽃 (다른 모양과 같은 거리에서 안 그림)
        /// <param name="tree">프리팹 원본</param>
        /// <param name="ember">빛나는 재질</param>
        static void AddSparks(GameObject tree, Material ember)
        {
            var sparks = new GameObject("Sparks").AddComponent<ParticleSystem>();
            sparks.transform.SetParent(Half(tree, LookNight), false);
            sparks.transform.localPosition = new Vector3(0.05f, 2.3f, 0f);
            ParticleSystem.MainModule main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.gravityModifier = 0.55f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;
            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.rateOverTime = 5f;
            // 가끔 한꺼번에 튐
            emission.SetBursts(new[] { new ParticleSystem.Burst(0.4f, 10, 18, 0, 1.7f) { probability = 0.6f } });
            ParticleSystem.ShapeModule shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.25f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            // 끝으로 갈수록 작아짐
            ParticleSystem.SizeOverLifetimeModule shrink = sparks.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1.5f;
            renderer.sharedMaterial = ember;
            var group = tree.GetComponent<LODGroup>();
            // 불꽃이 날리는 데까지 크기에 들어가면 바뀌는 거리가 틀어져서, 나무만의 크기로 되돌림
            (Vector3 middle, float size) = (group.localReferencePoint, group.size);
            group.SetLODs(group.GetLODs().Select(level => new LOD(level.screenRelativeTransitionHeight, level.renderers.Append(renderer).ToArray())).ToArray());
            (group.localReferencePoint, group.size) = (middle, size);
        }
        #endregion

        #region MakeBlackPearl - 검은 진주: 물 밑에서 입을 벌린 큰 조개 속의 검은 알
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeBlackPearl(string name, string kind) => BlockBody(MakePiece(name, NearResource, FarOf(kind), new PartEntry(Gem, (draft, near) =>
        {
            // 물려 있는 데 (뒤쪽)
            Vector3 hinge = new(0f, 0.27f, -0.48f);
            AddShell(draft, At(hinge, Quaternion.Euler(-2f, 0f, 0f)), near, false);
            AddShell(draft, At(hinge, Quaternion.Euler(-34f, 0f, 0f)), near, true);
            AddBall(draft, At(new Vector3(0f, 0.2f, 0.04f)), 0.15f, near ? 12 : 6, near ? 8 : 4, Tone.Pearl);
        })), 0.5f, 0.8f);
        #endregion

        #region AddShell - 부채꼴 조개껍데기 한 짝 (앞으로 퍼짐. 겉은 골이 지고 속은 자개)
        /// <param name="draft">넣을 면</param>
        /// <param name="at">물려 있는 데의 자리</param>
        /// <param name="near">가까운 모양인지</param>
        /// <param name="isLid">위로 볼록한 위짝인지 (아니면 아래짝)</param>
        static void AddShell(MeshEntry draft, Matrix4x4 at, bool near, bool isLid)
        {
            int ribs = near ? 18 : 8, rows = near ? 5 : 3;
            for (int rib = 0; rib < ribs; rib++)
            for (int row = 0; row < rows; row++)
            {
                Tone shell = rib % 2 == 0 ? Tone.Shell : Tone.DimShell;
                // 위를 보는 면과 아래를 보는 면 (위짝은 겉이 위, 아래짝은 속이 위)
                draft.Quad(Point(rib, row, isLid), Point(rib, row + 1, isLid), Point(rib + 1, row + 1, isLid), Point(rib + 1, row, isLid), UvOf(isLid ? shell : Tone.Nacre));
                draft.Quad(Point(rib + 1, row, !isLid), Point(rib + 1, row + 1, !isLid), Point(rib, row + 1, !isLid), Point(rib, row, !isLid), UvOf(isLid ? Tone.Nacre : shell));
            }

            // 껍데기의 한 점 (골, 물린 데에서 끝까지의 줄, 겉인지)
            Vector3 Point(int rib, int row, bool isOuter)
            {
                float t = row / (float)rows, turn = Mathf.Lerp(-82f, 82f, rib / (float)ribs), ridge = rib % 2 == 0 ? 1f : 0.93f;
                float reach = 1.05f * Mathf.Pow(t, 0.8f) * Mathf.Lerp(1f, 0.72f, Mathf.Abs(turn) / 82f) * ridge, swell = 0.25f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.75f)) * Mathf.Cos(turn * 0.6f * Mathf.Deg2Rad) * (isOuter ? 1.12f : 0.9f) * ridge;
                return at.MultiplyPoint3x4(Around(turn, reach, isLid ? swell : -swell));
            }
        }
        #endregion

        #region MakeStarStone - 별똥돌: 흙이 둥글게 솟은 구덩이 한가운데 박힌 검은 돌. 낮에는 구덩이에서 김이 남 (김은 방향과 크기를 바꾸면 틀어짐)
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeStarStone(string name, string kind)
        {
            // 구덩이 바닥과 테의 높이 (m. 땅을 못 파서 둘레를 올림)
            const float floor = 0.42f, rim = 1.15f;
            GameObject crater = MakePiece(name, NearResource * 1.5f, FarOf(kind),
                new PartEntry(Matte, (draft, near) =>
                {
                    int sides = near ? 26 : 12;
                    // 바깥 비탈, 안쪽 비탈, 바닥
                    AddTube(draft, Matrix4x4.identity, sides, -0.35f, rim, t => Mathf.Lerp(4.1f, 2.45f, Mathf.Pow(t, 0.7f)), near ? new[] { 0f, 0.35f, 0.7f, 1f } : new[] { 0f, 0.5f, 1f }, Tone.Soil);
                    AddTube(draft, Matrix4x4.identity, sides, rim, floor, t => Mathf.Lerp(2.45f, 1.25f, Mathf.Pow(t, 0.8f)), near ? new[] { 0f, 0.4f, 1f } : new[] { 0f, 1f }, Tone.DarkSoil);
                    AddTube(draft, Matrix4x4.identity, sides, floor, floor - 0.06f, t => 1.25f * (1f - t), new[] { 0f, 1f }, Tone.Char);
                    // 테를 울퉁불퉁하게 (둘레의 각마다 같은 만큼 밀어 틈이 안 생김)
                    for (int i = 0; i < draft.Points.Count; i++)
                    {
                        Vector3 point = draft.Points[i];
                        float turn = Mathf.Atan2(point.z, point.x), rough = 0.5f * Mathf.Sin(turn * 3f + 1f) + 0.3f * Mathf.Sin(turn * 7f) + 0.2f * Mathf.Sin(turn * 13f + 2f);
                        draft.Points[i] = new Vector3(point.x * (1f + rough * 0.07f), point.y + Mathf.Max(0f, point.y) * rough * 0.2f, point.z * (1f + rough * 0.07f));
                    }

                    // 튀어 나간 흙덩이
                    for (int i = 0; near && i < 14; i++)
                        AddRock(draft, At(Around(i * 137.5f, 2.2f + i * 5 % 7 * 0.3f, 0.95f - i * 5 % 7 * 0.17f), Quaternion.Euler(i * 40f, i * 70f, 0f), Vector3.one * (0.1f + i % 4 * 0.05f)), i % 4, 2, Tone.DarkSoil);
                }),
                new PartEntry(Gem, (draft, near) => AddRock(draft, At(new Vector3(0.05f, floor + 0.28f, 0f), Quaternion.Euler(18f, 40f, 12f), Vector3.one * 0.72f), 1, near ? 7 : 3, Tone.Meteor), "Stone"),
                new PartEntry(AssetDatabase.LoadAssetAtPath<Material>($"{IslandRoot}/Steam_Spring.mat"), (draft, near) =>
                {
                    var random = new System.Random(51);
                    foreach ((Vector3 foot, float width, float height) in new[] { (new Vector3(0f, floor, 0f), 2.6f, 5.5f), (new Vector3(0.7f, floor + 0.1f, 0.5f), 1.6f, 3.2f), (new Vector3(-0.6f, floor + 0.1f, -0.6f), 1.7f, 3.8f) })
                        AddSteam(draft, foot, width, height, Roll(random, 0f, 1f), 0.9f);
                }, "Steam", LookDay));
            var hit = crater.AddComponent<MeshCollider>();
            hit.sharedMesh = crater.transform.Find($"{name}_Far").GetComponent<MeshFilter>().sharedMesh;
            return Block(crater, 3.2f, 1.5f);
        }
        #endregion
    }
}
