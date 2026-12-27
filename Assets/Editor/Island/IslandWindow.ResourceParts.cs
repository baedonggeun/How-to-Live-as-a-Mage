using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>섬 만들기 창 - 자원의 임시 모양이 같이 쓰는 것: 색과 재질, 잎·꽃·알·줄기를 면에 붙이기, 프리팹으로 묶기. 종류마다의 모양은 ResourceFlower·Mushroom·Tree·Berry·Vein·Crystal·Special</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>자원의 면과 재질을 두는 곳 (임시 모양)</summary>
        const string ResourceArt = "Assets/Art/Placeholder/Resource";

        /// <summary>가까운 모양을 쓰는 거리 (m)</summary>
        const float NearResource = 28f;

        /// <summary>눈에 들어와야 하는 거리(SightReach)보다 이만큼 더 멀리까지 그림 (배)</summary>
        const float ResourceMargin = 1.3f;

        /// <summary>풀 줄기가 땅속으로 뻗은 깊이 (m). 땅이 고르지 않아도 안 뜨게 함</summary>
        const float StemRoot = 0.25f;

        /// <summary>곧게 서는 나무와 바위가 땅속으로 뻗은 깊이 (m, 크기 1 기준). 비탈에서 아래쪽이 안 뜨게 함</summary>
        const float RootDepth = 0.5f;

        /// <summary>낮이나 밤에만 보이는 묶음의 이름</summary>
        const string LookDay = "Day", LookNight = "Night";

        /// <summary>자원 색 이름 (색 그림의 칸 번호)</summary>
        enum Tone
        {
            Stem, Leaf, DarkLeaf, PaleLeaf, Red, DarkRed, Orange, Yellow, Gold, Blue, DeepBlue, PaleBlue, Purple, PalePurple,
            White, Cream, Grey, Brown, DarkBrown, Ink, Bark, DarkBark, AppleLeaf, OakLeaf, DarkOak, WillowLeaf, PaleWillow, Wood, Char,
            Rust, PaleRust, Ruby, Sapphire, Topaz, Lilac, Crust, Violet, DarkViolet, RedEarth, Crack, Ice, Silk, DimSilk, Shell, DimShell, Nacre, Pearl, Soil, DarkSoil, Meteor,
        }

        /// <summary>자원 색 (모든 자원이 색 그림 하나를 같이 씀)</summary>
        static readonly (Tone tone, Color32 color)[] Tones =
        {
            (Tone.Stem, new(92, 118, 56, 255)), (Tone.Leaf, new(78, 114, 50, 255)), (Tone.DarkLeaf, new(50, 80, 42, 255)), (Tone.PaleLeaf, new(126, 146, 84, 255)),
            (Tone.Red, new(186, 26, 28, 255)), (Tone.DarkRed, new(128, 14, 24, 255)), (Tone.Orange, new(236, 98, 22, 255)), (Tone.Yellow, new(246, 214, 44, 255)), (Tone.Gold, new(214, 150, 20, 255)),
            (Tone.Blue, new(58, 82, 206, 255)), (Tone.DeepBlue, new(34, 44, 142, 255)), (Tone.PaleBlue, new(128, 150, 236, 255)), (Tone.Purple, new(104, 46, 160, 255)), (Tone.PalePurple, new(156, 104, 204, 255)),
            (Tone.White, new(232, 230, 220, 255)), (Tone.Cream, new(208, 198, 168, 255)), (Tone.Grey, new(122, 116, 112, 255)), (Tone.Brown, new(158, 112, 62, 255)), (Tone.DarkBrown, new(66, 42, 24, 255)), (Tone.Ink, new(16, 15, 19, 255)),
            (Tone.Bark, new(98, 74, 52, 255)), (Tone.DarkBark, new(66, 52, 42, 255)), (Tone.AppleLeaf, new(88, 122, 54, 255)), (Tone.OakLeaf, new(74, 96, 42, 255)), (Tone.DarkOak, new(54, 74, 34, 255)),
            (Tone.WillowLeaf, new(120, 142, 70, 255)), (Tone.PaleWillow, new(152, 168, 92, 255)), (Tone.Wood, new(186, 150, 104, 255)), (Tone.Char, new(26, 23, 22, 255)),
            (Tone.Rust, new(172, 78, 32, 255)), (Tone.PaleRust, new(206, 118, 56, 255)), (Tone.Ruby, new(206, 18, 40, 255)), (Tone.Sapphire, new(26, 72, 216, 255)), (Tone.Topaz, new(248, 184, 34, 255)),
            (Tone.Lilac, new(206, 186, 238, 255)), (Tone.Crust, new(176, 166, 190, 255)), (Tone.Violet, new(126, 48, 206, 255)), (Tone.DarkViolet, new(76, 26, 140, 255)), (Tone.RedEarth, new(136, 54, 34, 255)), (Tone.Crack, new(34, 16, 16, 255)),
            (Tone.Ice, new(168, 226, 244, 255)), (Tone.Silk, new(226, 226, 216, 255)), (Tone.DimSilk, new(206, 206, 198, 255)), (Tone.Shell, new(96, 92, 100, 255)), (Tone.DimShell, new(66, 62, 72, 255)), (Tone.Nacre, new(214, 206, 224, 255)), (Tone.Pearl, new(12, 11, 18, 255)),
            (Tone.Soil, new(98, 78, 58, 255)), (Tone.DarkSoil, new(48, 40, 36, 255)), (Tone.Meteor, new(44, 44, 56, 255)),
        };

        /// <summary>자원 모양의 한 부분 (재질 하나)</summary>
        readonly struct PartEntry
        {
            /// <summary>재질</summary>
            public readonly Material Material;

            /// <summary>면 그리기 (넣을 면, 가까운 모양인지)</summary>
            public readonly Action<MeshEntry, bool> Draw;

            /// <summary>면 이름 뒤에 붙는 글 (늘 보이는 부분이 하나면 빔)</summary>
            public readonly string Name;

            /// <summary>보이는 때 (LookDay 낮, LookNight 밤, 빔 = 늘)</summary>
            public readonly string Time;

            #region PartEntry - 한 부분
            public PartEntry(Material material, Action<MeshEntry, bool> draw, string name = "", string time = "")
            {
                Material = material;
                Draw = draw;
                Name = name;
                Time = time;
            }
            #endregion
        }

        #region EnsurePaint - 색 그림을 쓰는 재질 (있으면 그대로 씀)
        /// <param name="name">이름</param>
        /// <param name="smoothness">매끈한 정도 (0 풀잎, 1 거울)</param>
        static Material EnsurePaint(string name, float smoothness) => EnsureMaterial(ResourceArt, name, "Universal Render Pipeline/Lit", material =>
        {
            material.mainTexture = EnsureTones();
            material.SetFloat("_Smoothness", smoothness);
        });
        #endregion

        /// <summary>풀·나무·흙의 재질</summary>
        static Material Matte => EnsurePaint("Resource", 0f);

        /// <summary>보석·결정·조개의 재질 (매끈함)</summary>
        static Material Gem => EnsurePaint("ResourceGem", 0.8f);

        /// <summary>큰 바위의 재질 (자원보다 먼저 까는 LayRocks가 만들어 둠)</summary>
        static Material Stone => AssetDatabase.LoadAssetAtPath<Material>($"{IslandRoot}/Rock.mat");

        #region EnsureShine - 스스로 빛나는 재질 (뒤의 색에 더함. 있으면 그대로 씀)
        /// <param name="name">이름</param>
        /// <param name="color">더할 색</param>
        static Material EnsureShine(string name, Color color) => EnsureMaterial(ResourceArt, name, "Mage/Glow", material =>
        {
            material.color = color;
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
        });
        #endregion

        #region EnsureTones - 색 그림 (한 칸 = 한 색. 있으면 그대로 씀)
        static Texture2D EnsureTones()
        {
            // 색 그림 자리
            string path = $"{ResourceArt}/Resource_Color.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null)
                return texture;

            texture = new Texture2D(Tones.Length, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            foreach ((Tone tone, Color32 color) in Tones)
                texture.SetPixel((int)tone, 0, color);
            texture.Apply();
            return Replace(texture, path);
        }
        #endregion

        #region UvOf - 색 그림에서 이 색의 자리
        /// <param name="tone">색</param>
        static Vector2 UvOf(Tone tone) => new(((int)tone + 0.5f) / Tones.Length, 0.5f);
        #endregion

        #region MakePiece - 프리팹 원본: 부분마다 가까운 모양(그림자 있음)과 먼 모양을 붙이고, 더 멀면 안 그림. 낮이나 밤에만 보이는 부분이 있으면 ResourceLookView로 이음
        /// <param name="name">프리팹 이름</param>
        /// <param name="near">가까운 모양을 쓰는 거리 (m)</param>
        /// <param name="far">안 그리는 거리 (m)</param>
        /// <param name="parts">부분</param>
        static GameObject MakePiece(string name, float near, float far, params PartEntry[] parts)
        {
            var piece = new GameObject(name);
            var group = piece.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            // 두 모양의 크기를 재서 거리를 화면 비율로 바꿈
            Renderer[] close = Array.ConvertAll(parts, part => Level(part, true)), distant = Array.ConvertAll(parts, part => Level(part, false));
            group.SetLODs(new[] { new LOD(0.5f, close), new LOD(0.01f, distant) });
            group.RecalculateBounds();
            group.SetLODs(new[] { new LOD(ScreenShare(group.size, near), close), new LOD(ScreenShare(group.size, far), distant) });
            if (parts.All(part => part.Time.Length == 0))
                return piece;

            // 낮과 밤 묶음 (프리팹은 낮 모습)
            var look = new SerializedObject(piece.AddComponent<ResourceLookView>());
            foreach ((string field, string time) in new[] { ("_day", LookDay), ("_night", LookNight) })
                if (piece.transform.Find(time) is { } half)
                {
                    look.FindProperty(field).objectReferenceValue = half.gameObject;
                    half.gameObject.SetActive(time == LookDay);
                }

            look.ApplyModifiedPropertiesWithoutUndo();
            return piece;

            // 부분 하나의 모양 하나
            Renderer Level(PartEntry part, bool isNear)
            {
                var draft = new MeshEntry();
                part.Draw(draft, isNear);
                string title = $"{name}{part.Name}{part.Time}_{(isNear ? "Near" : "Far")}";
                var renderer = new GameObject(title, typeof(MeshFilter)).AddComponent<MeshRenderer>();
                renderer.transform.SetParent(part.Time.Length == 0 ? piece.transform : Half(piece, part.Time), false);
                renderer.GetComponent<MeshFilter>().sharedMesh = Replace(draft.Build(title), $"{ResourceArt}/{title}.asset");
                renderer.sharedMaterial = part.Material;
                renderer.shadowCastingMode = isNear && part.Material.renderQueue < (int)RenderQueue.GeometryLast ? ShadowCastingMode.On : ShadowCastingMode.Off;
                return renderer;
            }
        }
        #endregion

        #region Half - 낮이나 밤에만 보이는 묶음 (없으면 만듦)
        /// <param name="piece">프리팹 원본</param>
        /// <param name="time">LookDay나 LookNight</param>
        static Transform Half(GameObject piece, string time)
        {
            Transform half = piece.transform.Find(time);
            if (half != null)
                return half;

            half = new GameObject(time).transform;
            half.SetParent(piece.transform, false);
            return half;
        }
        #endregion

        #region FarOf - 그 종류를 안 그리는 거리 (눈에 들어와야 하는 거리보다 조금 더 멀리, m)
        /// <param name="kind">종류 이름 (도면)</param>
        static float FarOf(string kind) => Reach(new SiteEntry { t = kind }) * ResourceMargin;
        #endregion

        #region Block - 길찾기를 막음 (나무 밑동과 바위. 길찾기를 다시 안 구워도 사람과 적이 돌아감)
        /// <param name="piece">프리팹 원본</param>
        /// <param name="radius">반지름 (m)</param>
        /// <param name="height">높이 (m)</param>
        static GameObject Block(GameObject piece, float radius, float height)
        {
            var obstacle = piece.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.radius = radius;
            obstacle.height = height;
            obstacle.center = Vector3.up * (height / 2f);
            obstacle.carving = true;
            return piece;
        }
        #endregion

        #region BlockBody - 둥근 기둥처럼 부딪히게 하고 길찾기를 막음 (나무 밑동, 결정, 조개)
        /// <param name="piece">프리팹 원본</param>
        /// <param name="radius">반지름 (m)</param>
        /// <param name="height">높이 (m)</param>
        static GameObject BlockBody(GameObject piece, float radius, float height = 4f)
        {
            var body = piece.AddComponent<CapsuleCollider>();
            body.radius = radius;
            body.height = height;
            body.center = Vector3.up * (height / 2f);
            return Block(piece, radius, height);
        }
        #endregion

        #region BlockRock - 바위 모양대로 부딪히게 하고 길찾기를 막음 (먼 모양의 바위 면을 씀)
        /// <param name="piece">프리팹 원본 ('Rock' 부분이 있는 것)</param>
        /// <param name="radius">길찾기를 막는 반지름 (m)</param>
        /// <param name="height">길찾기를 막는 높이 (m)</param>
        static GameObject BlockRock(GameObject piece, float radius, float height)
        {
            var hit = piece.AddComponent<MeshCollider>();
            hit.convex = true;
            hit.sharedMesh = piece.transform.Find($"{piece.name}Rock_Far").GetComponent<MeshFilter>().sharedMesh;
            return Block(piece, radius, height);
        }
        #endregion

        #region Roll - 두 값 사이에서 아무 값
        /// <param name="random">뽑기</param>
        /// <param name="from">가장 작은 값</param>
        /// <param name="to">가장 큰 값</param>
        static float Roll(System.Random random, float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
        #endregion

        #region At - 자리·방향·크기 한 벌
        /// <param name="place">자리</param>
        /// <param name="turn">방향 (없으면 그대로)</param>
        /// <param name="size">크기 (없으면 1)</param>
        static Matrix4x4 At(Vector3 place, Quaternion? turn = null, Vector3? size = null) => Matrix4x4.TRS(place, turn ?? Quaternion.identity, size ?? Vector3.one);
        #endregion

        #region Around - 둘레의 한 점 (북쪽에서 시계 방향으로 돈 각, 가운데에서의 거리, 높이)
        /// <param name="turn">각 (도)</param>
        /// <param name="gap">가운데에서의 거리 (m)</param>
        /// <param name="height">높이 (m)</param>
        static Vector3 Around(float turn, float gap, float height) => new(Mathf.Sin(turn * Mathf.Deg2Rad) * gap, height, Mathf.Cos(turn * Mathf.Deg2Rad) * gap);
        #endregion

        #region Scatter - 둥근 자리에 고르게 흩은 포기 (저마다 조금씩 기울고 크기가 다름. 가까운 모양과 먼 모양이 같은 자리에 섬)
        /// <param name="seed">뽑기 번호</param>
        /// <param name="count">포기 수</param>
        /// <param name="reach">반지름 (m)</param>
        /// <param name="lean">가장 많이 기운 각 (도)</param>
        static IEnumerable<Matrix4x4> Scatter(int seed, int count, float reach, float lean)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < count; i++)
                yield return At(Around(i * 137.5f + Roll(random, -22f, 22f), reach * Mathf.Sqrt((i + 0.5f) / count), 0f),
                    Quaternion.Euler(0f, Roll(random, 0f, 360f), 0f) * Quaternion.Euler(Roll(random, 0f, lean), 0f, 0f), Vector3.one * Roll(random, 0.82f, 1.15f));
        }
        #endregion

        #region AddTube - 자원 색 통을 자리를 옮겨 붙임
        /// <param name="draft">넣을 면</param>
        /// <param name="at">자리</param>
        /// <param name="sides">몇 모</param>
        /// <param name="from">아래 높이 (위보다 높으면 안쪽을 봄)</param>
        /// <param name="to">위 높이</param>
        /// <param name="width">높이(0~1)마다의 반지름</param>
        /// <param name="rings">층 높이 (0~1, 아래부터)</param>
        /// <param name="tone">색</param>
        static void AddTube(MeshEntry draft, Matrix4x4 at, int sides, float from, float to, Func<float, float> width, float[] rings, Tone tone)
        {
            // 새로 붙는 첫 점
            int first = draft.Points.Count;
            AddTube(draft, sides, from, to, width, rings, 0);
            for (int i = first; i < draft.Points.Count; i++)
            {
                draft.Points[i] = at.MultiplyPoint3x4(draft.Points[i]);
                draft.Uvs[i] = UvOf(tone);
            }
        }
        #endregion

        #region AddBall - 알 하나 (열매, 꽃술, 잎 덩어리)
        /// <param name="draft">넣을 면</param>
        /// <param name="at">자리 (크기로 납작하게도 함)</param>
        /// <param name="radius">반지름 (m)</param>
        /// <param name="sides">몇 모</param>
        /// <param name="layers">층 수</param>
        /// <param name="tone">색</param>
        static void AddBall(MeshEntry draft, Matrix4x4 at, float radius, int sides, int layers, Tone tone) =>
            AddTube(draft, at, sides, -radius, radius, t => radius * 2f * Mathf.Sqrt(Mathf.Max(0f, t * (1f - t))), Enumerable.Range(0, layers + 1).Select(i => (1f - Mathf.Cos(i * Mathf.PI / layers)) / 2f).ToArray(), tone);
        #endregion

        #region AddLeaf - 앞(+Z)으로 뻗은 잎 하나 (앞뒤 다 보임)
        /// <param name="draft">넣을 면</param>
        /// <param name="at">잎 뿌리의 자리</param>
        /// <param name="length">길이 (m)</param>
        /// <param name="width">너비 (m)</param>
        /// <param name="tone">색</param>
        /// <param name="fold">두 가장자리가 들린 정도 (너비의 배)</param>
        /// <param name="droop">끝이 처진 정도 (m)</param>
        static void AddLeaf(MeshEntry draft, Matrix4x4 at, float length, float width, Tone tone, float fold = 0.15f, float droop = 0f)
        {
            // 뿌리, 왼쪽, 끝, 오른쪽
            Vector3 root = at.MultiplyPoint3x4(Vector3.zero), left = at.MultiplyPoint3x4(new Vector3(-width / 2f, width * fold, length * 0.45f));
            Vector3 tip = at.MultiplyPoint3x4(new Vector3(0f, -droop, length)), right = at.MultiplyPoint3x4(new Vector3(width / 2f, width * fold, length * 0.45f));
            draft.Quad(root, left, tip, right, UvOf(tone));
            draft.Quad(root, right, tip, left, UvOf(tone));
        }
        #endregion

        #region AddBloom - 위(+Y)를 보는 꽃 (꽃잎을 둘레로 붙임)
        /// <param name="draft">넣을 면</param>
        /// <param name="at">꽃 가운데의 자리</param>
        /// <param name="petals">꽃잎 수</param>
        /// <param name="length">꽃잎 길이 (m)</param>
        /// <param name="width">꽃잎 너비 (m)</param>
        /// <param name="open">벌어진 각 (도. 0 오므림, 90 납작)</param>
        /// <param name="tone">색</param>
        /// <param name="turn">돌린 각 (도)</param>
        static void AddBloom(MeshEntry draft, Matrix4x4 at, int petals, float length, float width, float open, Tone tone, float turn = 0f)
        {
            for (int i = 0; i < petals; i++)
                AddLeaf(draft, at * At(Vector3.zero, Quaternion.Euler(open - 90f, turn + i * 360f / petals, 0f)), length, width, tone);
        }
        #endregion

        #region AddStrand - 점을 차례로 잇는 굽은 줄기 (가지, 뿌리, 실)
        /// <param name="draft">넣을 면</param>
        /// <param name="at">자리</param>
        /// <param name="sides">몇 모</param>
        /// <param name="width">뿌리(0)에서 끝(1)까지의 반지름</param>
        /// <param name="tone">색</param>
        /// <param name="path">지나는 점 (뿌리부터. 똑바로 아래로는 못 감)</param>
        static void AddStrand(MeshEntry draft, Matrix4x4 at, int sides, Func<float, float> width, Tone tone, params Vector3[] path)
        {
            for (int i = 1; i < path.Length; i++)
            for (int side = 0; side < sides; side++)
                draft.Quad(Point(i - 1, side), Point(i, side), Point(i, side + 1), Point(i - 1, side + 1), UvOf(tone));

            // 마디 하나의 둘레 점 (앞뒤 마디를 잇는 방향에 수직)
            Vector3 Point(int i, int side)
            {
                Vector3 along = path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)];
                float angle = side * Mathf.PI * 2f / sides, reach = width(i / (path.Length - 1f));
                return at.MultiplyPoint3x4(path[i] + Quaternion.FromToRotation(Vector3.up, along) * new Vector3(Mathf.Cos(angle) * reach, 0f, Mathf.Sin(angle) * reach));
            }
        }
        #endregion

        #region AddRibbon - 점을 차례로 잇는 납작한 띠 (앞뒤 다 보임. 늘어진 잎, 거미줄)
        /// <param name="draft">넣을 면</param>
        /// <param name="at">자리</param>
        /// <param name="across">띠의 너비 쪽</param>
        /// <param name="width">처음(0)에서 끝(1)까지의 너비 (m)</param>
        /// <param name="tone">색</param>
        /// <param name="path">지나는 점</param>
        static void AddRibbon(MeshEntry draft, Matrix4x4 at, Vector3 across, Func<float, float> width, Tone tone, params Vector3[] path)
        {
            for (int i = 1; i < path.Length; i++)
            {
                // 이 토막의 네 귀퉁이
                Vector3 a = Point(i - 1, -1f), b = Point(i, -1f), c = Point(i, 1f), d = Point(i - 1, 1f);
                draft.Quad(a, b, c, d, UvOf(tone));
                draft.Quad(d, c, b, a, UvOf(tone));
            }

            Vector3 Point(int i, float side) => at.MultiplyPoint3x4(path[i] + across * (side * width(i / (path.Length - 1f)) / 2f));
        }
        #endregion

        #region AddRock - 모난 바위 하나를 자원 색으로
        /// <param name="draft">넣을 면</param>
        /// <param name="at">바위 가운데의 자리</param>
        /// <param name="shape">바위 모양 번호</param>
        /// <param name="parts">자세한 정도 (Carve 참고)</param>
        /// <param name="tone">색 (없으면 무늬 자리를 비움: 바위 재질을 쓸 때)</param>
        static void AddRock(MeshEntry draft, Matrix4x4 at, int shape, int parts, Tone? tone = null)
        {
            int first = draft.Points.Count;
            MeshEntry rock = Carve(BoulderSurface(shape), parts);
            foreach (Vector3 point in rock.Points)
            {
                draft.Points.Add(at.MultiplyPoint3x4(point));
                draft.Uvs.Add(tone is { } painted ? UvOf(painted) : Vector2.zero);
            }

            draft.Triangles.AddRange(rock.Triangles.Select(i => first + i));
        }
        #endregion

        #region Spots - 둥근 덩어리들의 겉에서 고른 자리 (다른 덩어리에 묻힌 데는 뺌)
        /// <param name="seed">뽑기 번호</param>
        /// <param name="lumps">덩어리 (가운데와 세 축의 반지름)</param>
        /// <param name="count">고를 수</param>
        /// <param name="low">가장 아래를 보는 데 (-1 맨 밑, 0 옆, 1 맨 위)</param>
        /// <param name="high">가장 위를 보는 데</param>
        static IEnumerable<(Vector3 place, Vector3 side)> Spots(int seed, (Vector3 middle, Vector3 half)[] lumps, int count, float low, float high)
        {
            var random = new System.Random(seed);
            // 덩어리마다의 겉넓이 (큰 덩어리에서 더 많이 고름)
            float[] sizes = Array.ConvertAll(lumps, lump => lump.half.x * lump.half.y);
            for (int left = count; left > 0;)
            {
                int lump = 0;
                for (float pick = Roll(random, 0f, sizes.Sum()); lump < lumps.Length - 1 && pick >= sizes[lump]; lump++)
                    pick -= sizes[lump];
                (Vector3 middle, Vector3 half) = lumps[lump];
                // 겉을 보는 쪽
                float up = Roll(random, low, high);
                Vector3 side = Around(Roll(random, 0f, 360f), Mathf.Sqrt(1f - up * up), up), place = middle + Vector3.Scale(side, half);
                if (lumps.Any(other => other.middle != middle && new Vector3((place.x - other.middle.x) / other.half.x, (place.y - other.middle.y) / other.half.y, (place.z - other.middle.z) / other.half.z).magnitude < 0.97f))
                    continue;

                left--;
                yield return (place, side);
            }
        }
        #endregion

        #region AddFoliage - 둥근 덩어리들의 겉에 잎을 비늘처럼 겹쳐 붙임 (끝이 들려서 둥근 윤곽이 깨짐)
        /// <param name="draft">넣을 면</param>
        /// <param name="seed">뽑기 번호</param>
        /// <param name="lumps">덩어리 (가운데와 세 축의 반지름)</param>
        /// <param name="count">잎 수</param>
        /// <param name="length">잎 길이 (m)</param>
        /// <param name="tones">번갈아 칠할 색</param>
        static void AddFoliage(MeshEntry draft, int seed, (Vector3 middle, Vector3 half)[] lumps, int count, float length, params Tone[] tones)
        {
            int i = 0;
            foreach ((Vector3 place, Vector3 side) in Spots(seed, lumps, count, -0.75f, 1f))
            {
                // 겉을 따라 아래와 옆으로 눕고, 바깥으로 조금 들림
                Vector3 along = Vector3.ProjectOnPlane(Vector3.down * 0.8f + Around(i * 137.5f, 0.7f, 0f), side).normalized;
                AddLeaf(draft, At(place - side * (length * 0.08f), Quaternion.LookRotation(along + side * 0.55f, side)), length, length * 0.62f, tones[i++ % tones.Length]);
            }
        }
        #endregion

        #region AddLumps - 둥근 덩어리 여럿 (나무의 잎, 덤불. 색을 번갈아 칠함)
        /// <param name="draft">넣을 면</param>
        /// <param name="lumps">덩어리 (가운데와 세 축의 반지름)</param>
        /// <param name="sides">몇 모</param>
        /// <param name="layers">층 수</param>
        /// <param name="tones">색</param>
        static void AddLumps(MeshEntry draft, (Vector3 middle, Vector3 half)[] lumps, int sides, int layers, params Tone[] tones)
        {
            for (int i = 0; i < lumps.Length; i++)
                AddBall(draft, At(lumps[i].middle, Quaternion.identity, lumps[i].half) * At(Vector3.zero, Quaternion.Euler(0f, i * 47f, 0f)), 1f, sides, layers, tones[i % tones.Length]);
        }
        #endregion
    }
}
