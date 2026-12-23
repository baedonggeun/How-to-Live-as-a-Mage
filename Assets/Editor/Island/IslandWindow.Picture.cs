using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 그림: 바닥 여덟 가지의 색·높이·결과, 물과 땅이 같이 쓰는 무늬를 코드로 그려 PNG로 저장 (이어 붙여도 금이 안 보임)</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>그림 한 변의 점 수</summary>
        const int PictureSize = 512;

        /// <summary>바닥마다 결의 세기 (LayerColors 차례)</summary>
        static readonly float[] LayerBumps = { 2.2f, 2.6f, 5f, 1.6f, 2.4f, 1.2f, 3f, 4f };

        /// <summary>그리는 중인 그림 (점마다 색과 높이 0~1)</summary>
        sealed class PictureEntry
        {
            /// <summary>점 색 (투명도 = 높이)</summary>
            public readonly Color[] Colors = new Color[PictureSize * PictureSize];

            #region Fill - 모든 점을 칠함
            /// <param name="paint">점 번호로 색과 높이를 정하는 함수</param>
            public void Fill(Func<int, (Color color, float height)> paint)
            {
                for (int i = 0; i < Colors.Length; i++)
                {
                    // 이 점의 색과 높이
                    (Color color, float height) = paint(i);
                    Colors[i] = new Color(color.r, color.g, color.b, Mathf.Clamp01(height));
                }
            }
            #endregion

            #region Stroke - 끝으로 갈수록 가늘고 밝아지는 줄 (풀잎, 잔가지). 더 높은 것은 안 덮음
            /// <param name="at">시작한 점</param>
            /// <param name="angle">방향 (라디안)</param>
            /// <param name="length">길이 (점)</param>
            /// <param name="width">굵기 (점)</param>
            /// <param name="color">색</param>
            /// <param name="low">시작 높이</param>
            /// <param name="high">끝 높이</param>
            public void Stroke(Vector2 at, float angle, float length, float width, Color color, float low, float high)
            {
                // 한 점씩 나아가는 방향
                var step = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                for (int s = 0; s <= length; s++)
                {
                    // 지나온 몫
                    float t = s / length;
                    Dot(at + step * s, width * (1f - 0.7f * t) / 2f, color * Mathf.Lerp(0.6f, 1.1f, t), Mathf.Lerp(low, high, t));
                }
            }
            #endregion

            #region Dot - 둥근 점 하나 (그림 밖으로 나가면 반대쪽에 이어 그림)
            /// <param name="at">가운데</param>
            /// <param name="radius">반지름 (점)</param>
            /// <param name="color">색</param>
            /// <param name="height">높이</param>
            /// <param name="round">가장자리로 갈수록 낮아지고 어두워지는 정도 (0 = 납작)</param>
            public void Dot(Vector2 at, float radius, Color color, float height, float round = 0f)
            {
                // 덮는 점 수
                int reach = Mathf.CeilToInt(radius);
                for (int y = -reach; y <= reach; y++)
                for (int x = -reach; x <= reach; x++)
                {
                    // 가운데에서 떨어진 몫, 이 점의 번호와 높이
                    float away = Mathf.Sqrt(x * x + y * y) / Mathf.Max(radius, 0.5f);
                    int i = (((int)at.y + y) & (PictureSize - 1)) * PictureSize + (((int)at.x + x) & (PictureSize - 1));
                    float tall = height * (1f - round * away * away);
                    if (away > 1f || Colors[i].a > tall)
                        continue;

                    Colors[i] = new Color(color.r, color.g, color.b) * (1f - 0.5f * round * away * away);
                    Colors[i].a = tall;
                }
            }
            #endregion

            #region Bumps - 높이에서 뽑은 결 그림의 색
            /// <param name="power">결의 세기</param>
            public Color[] Bumps(float power)
            {
                var bumps = new Color[Colors.Length];
                for (int y = 0; y < PictureSize; y++)
                for (int x = 0; x < PictureSize; x++)
                {
                    // 기울기로 정한 방향
                    Vector3 normal = new Vector3((At(x - 1, y) - At(x + 1, y)) * power, (At(x, y - 1) - At(x, y + 1)) * power, 1f).normalized;
                    bumps[y * PictureSize + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
                }

                return bumps;

                // 그 점의 높이 (끝은 반대쪽과 이어짐)
                float At(int x, int y) => Colors[(y & (PictureSize - 1)) * PictureSize + (x & (PictureSize - 1))].a;
            }
            #endregion
        }

        #region DrawGround - 바닥 하나를 그림
        /// <param name="layer">바닥 번호 (LayerColors 차례)</param>
        static PictureEntry DrawGround(int layer)
        {
            var picture = new PictureEntry();
            var random = new System.Random(layer + 1);
            // 바탕색, 큰 얼룩, 잔 얼룩, 갈라진 금까지의 거리 (0 = 금)
            Color color = LayerColors[layer];
            float[] broad = Cloud(5, 4, layer * 10 + 1), fine = Cloud(64, 3, layer * 10 + 2), crack = Cells(layer == 7 ? 7 : 9, layer * 10 + 3);
            switch (layer)
            {
                case 0:
                    picture.Fill(i => (color * (0.42f + 0.25f * broad[i]), 0.2f * fine[i]));
                    Blades(15000, 9f, 24f, 2.4f, new Color32(78, 98, 50, 255), new Color32(142, 156, 92, 255), 0.35f, 1f);
                    Blades(900, 8f, 18f, 2f, new Color32(150, 138, 84, 255), new Color32(186, 172, 112, 255), 0.4f, 0.9f);
                    break;
                case 1:
                    picture.Fill(i => (Color.Lerp(new Color32(84, 74, 50, 255), new Color32(92, 100, 58, 255), broad[i]) * (0.75f + 0.5f * fine[i]), 0.25f * fine[i]));
                    Leaves(2600);
                    Blades(130, 30f, 80f, 3.4f, new Color32(70, 54, 38, 255), new Color32(104, 84, 60, 255), 0.6f, 0.85f);
                    Blades(5200, 7f, 18f, 2f, new Color32(76, 94, 48, 255), new Color32(130, 146, 82, 255), 0.4f, 0.95f);
                    break;
                case 2:
                    // 가로로 떨어져 나간 결과, 군데군데만 갈라진 금 (금은 얼룩만큼 구불구불하게)
                    float[] ridge = Cloud(6, 6, 24);
                    picture.Fill(i => (Color.Lerp(color * 0.8f, new Color32(152, 147, 130, 255), broad[i]) * (0.55f + 0.32f * Rugged(i) + 0.22f * fine[i]) * Mathf.Lerp(0.55f, 1f, Split(i)), (0.62f * Rugged(i) + 0.2f * fine[i] + 0.18f) * Mathf.Lerp(0.35f, 1f, Split(i))));
                    float Rugged(int i) => 1f - Mathf.Abs(ridge[i] * 2f - 1f);
                    float Split(int i) => Mathf.Clamp01(crack[(i + (int)(broad[i] * 46f) + (int)(ridge[i] * 38f) * PictureSize) % crack.Length] * 7f + Mathf.Clamp01(ridge[i] * 3f - 1.1f));
                    break;
                case 3:
                    // 바람에 밀린 물결무늬
                    picture.Fill(i => (color * (0.88f + 0.08f * Ripple(i) + 0.12f * fine[i]), 0.35f + 0.3f * Ripple(i) + 0.25f * fine[i]));
                    Stones(150, 1.5f, 4.5f, new Color32(150, 140, 122, 255), new Color32(214, 204, 184, 255));
                    break;
                case 4:
                    picture.Fill(i => (color * (0.62f + 0.62f * broad[i] + 0.1f * fine[i]), 0.15f + 0.6f * broad[i] + 0.15f * fine[i]));
                    Blades(420, 14f, 44f, 2.4f, new Color32(70, 66, 40, 255), new Color32(128, 118, 74, 255), 0.6f, 0.85f);
                    Leaves(260);
                    break;
                case 5:
                    picture.Fill(i => (Color.Lerp(color * new Color(0.9f, 0.94f, 1f), color, broad[i]) * (0.97f + 0.04f * fine[i]), 0.3f + 0.5f * broad[i] + 0.12f * fine[i]));
                    break;
                case 6:
                    picture.Fill(i => (Color.Lerp(color * 0.72f, new Color32(98, 80, 72, 255), broad[i] * 0.55f) * (0.65f + 0.6f * fine[i]), 0.2f + 0.3f * broad[i] + 0.2f * fine[i]));
                    Stones(1500, 1.6f, 7f, new Color32(46, 42, 42, 255), new Color32(112, 100, 94, 255));
                    break;
                default:
                    // 식은 껍질과 그 틈의 벌건 용암
                    picture.Fill(i => (Color.Lerp(Color.Lerp(new Color(1f, 0.72f, 0.2f), new Color(0.95f, 0.3f, 0.06f), crack[i] * 16f), (Color)new Color32(50, 43, 41, 255) * (0.65f + 0.7f * fine[i]), Mathf.Clamp01(crack[i] * 13f - 0.45f)),
                        Mathf.Clamp01(crack[i] * 6f) * (0.55f + 0.3f * broad[i] + 0.15f * fine[i])));
                    break;
            }

            return picture;

            // 사이의 아무 값, 그림 속 아무 자리
            float Roll(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            Vector2 Spot() => new(Roll(0f, PictureSize), Roll(0f, PictureSize));

            // 모래 물결 (0~1)
            float Ripple(int i) => 0.5f + 0.5f * Mathf.Sin((i / PictureSize * 11f / PictureSize + broad[i] * 0.9f) * Mathf.PI * 2f);

            // 아무 데나 뿌린 줄 (풀잎, 잔가지)
            void Blades(int count, float shortest, float longest, float width, Color dark, Color light, float low, float high)
            {
                for (int i = 0; i < count; i++)
                {
                    // 높은 잎이 밝음
                    float t = Roll(0f, 1f);
                    picture.Stroke(Spot(), Roll(0f, Mathf.PI * 2f), Roll(shortest, longest), width, Color.Lerp(dark, light, t), 0.15f, Mathf.Lerp(low, high, t));
                }
            }

            // 떨어진 잎 (길쭉하게 이어 찍은 점)
            void Leaves(int count)
            {
                // 잎 색
                Color[] tones = { new Color32(124, 98, 62, 255), new Color32(146, 118, 74, 255), new Color32(102, 84, 56, 255), new Color32(106, 110, 66, 255), new Color32(82, 68, 48, 255) };
                for (int i = 0; i < count; i++)
                    picture.Stroke(Spot(), Roll(0f, Mathf.PI * 2f), Roll(5f, 10f), Roll(4f, 7f), tones[random.Next(tones.Length)] * Roll(0.8f, 1.15f), Roll(0.3f, 0.6f), Roll(0.45f, 0.8f));
            }

            // 잔돌
            void Stones(int count, float smallest, float largest, Color dark, Color light)
            {
                for (int i = 0; i < count; i++)
                    picture.Dot(Spot(), Roll(smallest, largest), Color.Lerp(dark, light, Roll(0f, 1f)), Roll(0.6f, 1f), 0.6f);
            }
        }
        #endregion

        #region EnsureNoise - 물과 땅이 같이 쓰는 무늬 (빨강·초록 = 물결 기울기, 파랑 = 거품, 투명도 = 넓은 얼룩). 있으면 그대로 씀
        /// <param name="root">에셋을 둘 곳</param>
        static Texture2D EnsureNoise(string root)
        {
            // 그림 자리
            string path = $"{root}/Noise.png";
            var made = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (made != null)
                return made;

            // 물결 (높이로 그려 기울기만 씀), 거품 칸, 얼룩
            var wave = new PictureEntry();
            float[] height = Cloud(7, 4, 91), foam = Cells(14, 92), thin = Cloud(20, 3, 93), blot = Cloud(4, 6, 94);
            wave.Fill(i => (Color.black, height[i]));
            Color[] colors = wave.Bumps(26f);
            for (int i = 0; i < colors.Length; i++)
                colors[i] = new Color(colors[i].r, colors[i].g, Mathf.Clamp01(1f - foam[i] * 3.2f) * Mathf.Lerp(0.5f, 1f, thin[i]) + 0.25f * thin[i], blot[i]);
            return SavePicture(colors, path, TextureImporterType.Default, false);
        }
        #endregion

        #region SavePicture - 그림을 PNG로 저장하고 이어 붙이는 무늬로 들여옴
        /// <param name="colors">점 색</param>
        /// <param name="path">저장할 자리</param>
        /// <param name="type">색 그림인지 결 그림인지</param>
        /// <param name="colored">눈으로 보는 색인지 (아니면 값 그대로)</param>
        static Texture2D SavePicture(Color[] colors, string path, TextureImporterType type, bool colored)
        {
            // PNG로 바꿀 그림 (저장하고 버림)
            var texture = new Texture2D(PictureSize, PictureSize, TextureFormat.RGBA32, false);
            texture.SetPixels(colors);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            // 들여오는 방식
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = type;
            importer.sRGBTexture = colored;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        #endregion

        #region Cloud - 크고 작은 얼룩을 겹친 무늬 (0~1. 아주 어둡고 밝은 3%는 잘라 고르게 펼침)
        /// <param name="cells">가장 큰 얼룩의 칸 수</param>
        /// <param name="octaves">겹치는 수 (겹칠 때마다 칸이 두 배로 잘아짐)</param>
        /// <param name="seed">얼룩 씨앗</param>
        static float[] Cloud(int cells, int octaves, int seed)
        {
            var random = new System.Random(seed);
            var sum = new float[PictureSize * PictureSize];
            // 이번 겹의 세기
            float weight = 1f;
            for (int octave = 0; octave < octaves; octave++, cells *= 2, weight *= 0.5f)
            {
                // 칸 모서리마다의 밝기
                float[] tone = Enumerable.Range(0, cells * cells).Select(_ => (float)random.NextDouble()).ToArray();
                for (int y = 0; y < PictureSize; y++)
                for (int x = 0; x < PictureSize; x++)
                {
                    // 칸 번호와 그 안에서의 자리
                    float u = (float)x / PictureSize * cells, v = (float)y / PictureSize * cells;
                    int i = (int)u, j = (int)v, right = (i + 1) % cells, up = (j + 1) % cells * cells;
                    u = (u - i) * (u - i) * (3f - 2f * (u - i));
                    v = (v - j) * (v - j) * (3f - 2f * (v - j));
                    j *= cells;
                    sum[y * PictureSize + x] += weight * Mathf.Lerp(Mathf.Lerp(tone[j + i], tone[j + right], u), Mathf.Lerp(tone[up + i], tone[up + right], u), v);
                }
            }

            // 어두운 쪽과 밝은 쪽 끝
            float[] sorted = sum.OrderBy(value => value).ToArray();
            float low = sorted[(int)(sorted.Length * 0.03f)], high = sorted[(int)(sorted.Length * 0.97f)];
            return Array.ConvertAll(sum, value => Mathf.InverseLerp(low, high, value));
        }
        #endregion

        #region Cells - 조각난 무늬: 가장 가까운 금까지의 거리 (0 = 금, 조각 하나의 너비가 1쯤)
        /// <param name="cells">한 줄의 조각 수</param>
        /// <param name="seed">조각 씨앗</param>
        static float[] Cells(int cells, int seed)
        {
            var random = new System.Random(seed);
            // 조각마다의 가운데 (칸 안에서의 자리)
            Vector2[] middle = Enumerable.Range(0, cells * cells).Select(_ => new Vector2((float)random.NextDouble(), (float)random.NextDouble())).ToArray();
            var edge = new float[PictureSize * PictureSize];
            for (int y = 0; y < PictureSize; y++)
            for (int x = 0; x < PictureSize; x++)
            {
                // 이 점, 가장 가까운 가운데와 그다음까지의 거리
                var at = new Vector2((float)x / PictureSize * cells, (float)y / PictureSize * cells);
                float first = 9f, second = 9f;
                for (int j = (int)at.y - 1; j <= (int)at.y + 1; j++)
                for (int i = (int)at.x - 1; i <= (int)at.x + 1; i++)
                {
                    // 둘레 조각의 가운데까지
                    float away = (new Vector2(i, j) + middle[(j + cells) % cells * cells + (i + cells) % cells] - at).magnitude;
                    if (away < first)
                        (first, second) = (away, first);
                    else if (away < second)
                        second = away;
                }

                edge[y * PictureSize + x] = second - first;
            }

            return edge;
        }
        #endregion
    }
}
