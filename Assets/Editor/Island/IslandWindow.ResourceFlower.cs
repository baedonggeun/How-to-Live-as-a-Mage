using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 자원 모양: 약초의 꽃밭(톱풀·마편초·달맞이꽃·투구꽃)과 절벽 꽃(불씨꽃·초롱꽃·바람꽃). 프리팹 하나 = 여러 포기</summary>
    public sealed partial class IslandWindow
    {
        #region MakeYarrow - 톱풀: 납작한 빨간 꽃송이를 인 풀
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeYarrow(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
        {
            foreach (Matrix4x4 plant in Scatter(1, 12, 1f, 8f))
            {
                AddTube(draft, plant, 3, -StemRoot, 0.75f, _ => 0.011f, new[] { 0f, 1f }, Tone.Stem);
                for (int i = 0; i < (near ? 7 : 2); i++)
                    AddLeaf(draft, plant * At(Vector3.up * (0.08f + i * 0.08f), Quaternion.Euler(-45f, i * 137f, 0f)), 0.21f - i * 0.014f, 0.05f, Tone.PaleLeaf);
                for (int i = 0; i < 3; i++)
                {
                    // 가운데 송이 하나와 곁가지 둘: 작은 꽃이 납작하게 모임
                    Vector3 head = i == 0 ? Vector3.up * 0.76f : Around(i * 160f, 0.15f, 0.67f);
                    float wide = i == 0 ? 0.14f : 0.095f;
                    if (i > 0)
                        AddStrand(draft, plant, 3, _ => 0.007f, Tone.Stem, Vector3.up * 0.45f, head);
                    if (!near)
                    {
                        AddTube(draft, plant * At(head), 5, -0.015f, 0.035f, t => wide * Button(t), new[] { 0f, 0.4f, 1f }, i == 1 ? Tone.DarkRed : Tone.Red);
                        continue;
                    }

                    int buds = i == 0 ? 7 : 5;
                    for (int bud = 0; bud < buds; bud++)
                        AddTube(draft, plant * At(head + (bud == 0 ? Vector3.up * 0.012f : Around(bud * 360f / (buds - 1), wide * 0.66f, 0f))), 5, -0.012f, 0.024f, t => wide * 0.42f * Button(t), new[] { 0f, 0.4f, 1f }, bud % 3 == 1 ? Tone.DarkRed : Tone.Red);
                }
            }

            // 납작한 단추 모양 (아래는 조금 오므리고 위는 볼록하게)
            static float Button(float t) => t <= 0f ? 0.5f : t < 1f ? 1f : 0f;
        }));
        #endregion

        #region MakeVerbena - 마편초: 가는 가지 끝마다 파란 꽃이삭
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeVerbena(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
        {
            foreach (Matrix4x4 plant in Scatter(2, 12, 1f, 7f))
            {
                AddTube(draft, plant, 3, -StemRoot, 0.7f, _ => 0.012f, new[] { 0f, 1f }, Tone.DarkLeaf);
                for (int i = 0; i < (near ? 8 : 2); i++)
                    AddLeaf(draft, plant * At(Vector3.up * (0.07f + i / 2 * 0.09f), Quaternion.Euler(-35f, i * 180f + i / 2 * 90f, 0f)), 0.17f, 0.055f, Tone.Leaf);
                for (int i = 0; i < 5; i++)
                {
                    // 가지의 뿌리와 끝
                    Vector3 foot = Vector3.up * (i == 0 ? 0.66f : 0.3f + i * 0.07f), tip = i == 0 ? Vector3.up * 1.02f : Around(i * 137f, 0.13f + i * 0.02f, 0.72f + i * 0.045f);
                    AddStrand(draft, plant, 3, _ => 0.008f, Tone.DarkLeaf, foot, tip);
                    // 가지 끝에서 아래로 내려온 이삭
                    Matrix4x4 spike = plant * At(tip, Quaternion.FromToRotation(Vector3.up, tip - foot));
                    AddTube(draft, spike, near ? 5 : 3, -0.24f, 0.03f, t => 0.034f * (t <= 0f ? 0.3f : t < 0.5f ? 1f : t < 1f ? 0.75f : 0f), near ? new[] { 0f, 0.2f, 0.65f, 1f } : new[] { 0f, 0.3f, 1f }, i % 2 == 0 ? Tone.Blue : Tone.DeepBlue);
                    for (int petal = 0; near && petal < 8; petal++)
                        AddLeaf(draft, spike * At(Vector3.up * (-0.21f + petal * 0.026f), Quaternion.Euler(-20f, petal * 137f, 0f)), 0.06f, 0.045f, Tone.PaleBlue);
                }
            }
        }));
        #endregion

        #region MakeEveningPrimrose - 달맞이꽃: 낮에는 오므린 노란 봉오리, 밤에는 꽃잎 넷이 활짝
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeEveningPrimrose(string name, string kind)
        {
            return MakePiece(name, NearResource, FarOf(kind),
                new PartEntry(Matte, (draft, near) =>
                {
                    foreach (Matrix4x4 plant in Plants())
                    {
                        AddTube(draft, plant, 3, -StemRoot, 0.78f, _ => 0.014f, new[] { 0f, 1f }, Tone.Stem);
                        for (int i = 0; i < (near ? 10 : 3); i++)
                            AddLeaf(draft, plant * At(Vector3.up * (0.06f + i * 0.06f), Quaternion.Euler(-32f, i * 137f, 0f)), 0.23f - i * 0.012f, 0.055f, Tone.Leaf);
                    }
                }),
                new PartEntry(Matte, (draft, near) =>
                {
                    foreach (Matrix4x4 bud in Tops())
                    {
                        AddTube(draft, bud, near ? 5 : 3, -0.03f, 0.045f, t => t < 1f ? 0.014f + 0.016f * t : 0.03f, new[] { 0f, 1f }, Tone.PaleLeaf);
                        AddTube(draft, bud, near ? 5 : 3, 0.045f, 0.155f, t => t < 1f ? 0.033f * (1f - t * 0.35f) : 0f, new[] { 0f, 0.6f, 1f }, Tone.Yellow);
                    }
                }, time: LookDay),
                new PartEntry(Matte, (draft, near) =>
                {
                    foreach (Matrix4x4 bloom in Tops())
                    {
                        AddBloom(draft, bloom * At(Vector3.up * 0.04f), 4, 0.125f, 0.13f, 68f, Tone.Yellow);
                        if (!near)
                            continue;

                        AddTube(draft, bloom, 5, -0.03f, 0.05f, t => 0.01f + 0.012f * t, new[] { 0f, 1f }, Tone.PaleLeaf);
                        AddBall(draft, bloom * At(Vector3.up * 0.07f), 0.022f, 5, 2, Tone.Gold);
                    }
                }, time: LookNight));

            // 포기의 자리
            static IEnumerable<Matrix4x4> Plants() => Scatter(3, 11, 1f, 6f);

            // 포기마다 꽃 여섯의 자리와 보는 쪽 (바깥 위쪽)
            static IEnumerable<Matrix4x4> Tops() => Plants().SelectMany(plant => Enumerable.Range(0, 6).Select(i => plant * At(Around(i * 137f, 0.1f - i * 0.012f, 0.66f + i * 0.036f), Quaternion.Euler(0f, i * 137f, 0f) * Quaternion.Euler(42f - i * 6f, 0f, 0f))));
        }
        #endregion

        #region MakeAconite - 투구꽃: 곧은 대에 보라색 투구가 조롱조롱
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeAconite(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
        {
            foreach (Matrix4x4 plant in Scatter(4, 11, 1f, 5f))
            {
                AddTube(draft, plant, 3, -StemRoot, 1.02f, _ => 0.014f, new[] { 0f, 1f }, Tone.DarkLeaf);
                // 손바닥처럼 갈라진 잎
                for (int i = 0; i < (near ? 6 : 2); i++)
                    AddBloom(draft, plant * At(Around(i * 137f, 0.09f, 0.12f + i * 0.07f), Quaternion.Euler(0f, i * 137f, 0f) * Quaternion.Euler(20f, 0f, 0f)), near ? 5 : 3, 0.14f, 0.055f, 82f, i % 2 == 0 ? Tone.DarkLeaf : Tone.Leaf);
                if (!near)
                {
                    AddTube(draft, plant, 5, 0.55f, 1.08f, t => 0.075f * (t <= 0f ? 0.5f : 1f - t), new[] { 0f, 0.15f, 1f }, Tone.Purple);
                    continue;
                }

                for (int i = 0; i < 12; i++)
                {
                    // 아래일수록 크고 바깥으로 나온 투구: 뒤가 둥글고 앞으로 숙임
                    float t = i / 11f;
                    AddTube(draft, plant * At(Around(i * 137f, Mathf.Lerp(0.055f, 0.012f, t), 0.55f + t * 0.46f), Quaternion.Euler(0f, i * 137f, 0f) * Quaternion.Euler(38f, 0f, 0f), Vector3.one * Mathf.Lerp(1.15f, 0.6f, t)),
                        5, -0.02f, 0.085f, h => 0.037f * (h <= 0f ? 0.7f : h < 0.5f ? 1f : h < 1f ? 0.75f : 0f), new[] { 0f, 0.3f, 0.75f, 1f }, i % 3 == 1 ? Tone.PalePurple : Tone.Purple);
                }
            }
        }));
        #endregion

        #region MakeEmberFlower - 불씨꽃: 바깥은 빨갛고 속은 주황인, 불꽃처럼 오므린 꽃
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeEmberFlower(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
        {
            foreach (Matrix4x4 plant in Scatter(5, 7, 0.65f, 10f))
            {
                for (int i = 0; i < (near ? 6 : 3); i++)
                    AddLeaf(draft, plant * At(Vector3.zero, Quaternion.Euler(-28f, i * 61f, 0f)), 0.24f, 0.06f, i % 2 == 0 ? Tone.DarkLeaf : Tone.DarkBrown);
                for (int i = 0; i < 3; i++)
                {
                    // 꽃 하나: 바깥 꽃잎 여섯과 속 꽃잎 다섯
                    Vector3 tip = Around(i * 125f + 20f, 0.09f + i * 0.02f, 0.27f + i * 0.075f);
                    AddStrand(draft, plant, 3, _ => 0.013f, Tone.DarkBrown, Vector3.down * StemRoot, Vector3.up * 0.06f, tip);
                    Matrix4x4 head = plant * At(tip, Quaternion.Euler(0f, i * 125f + 20f, 0f) * Quaternion.Euler(16f, 0f, 0f));
                    AddBloom(draft, head, near ? 6 : 4, 0.18f, near ? 0.095f : 0.12f, 50f, Tone.Red);
                    AddBloom(draft, head, near ? 5 : 3, 0.14f, 0.07f, 22f, Tone.Orange, 30f);
                    if (near)
                        AddBall(draft, head * At(Vector3.up * 0.04f), 0.028f, 5, 2, Tone.Yellow);
                }
            }
        }));
        #endregion

        #region MakeBellflower - 초롱꽃: 휜 대에 파란 초롱이 매달림
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeBellflower(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
        {
            foreach (Matrix4x4 plant in Scatter(6, 7, 0.65f, 8f))
            {
                for (int i = 0; i < (near ? 7 : 3); i++)
                    AddLeaf(draft, plant * At(Vector3.zero, Quaternion.Euler(-24f, i * 51f, 0f)), 0.22f, 0.09f, i % 2 == 0 ? Tone.Leaf : Tone.DarkLeaf);
                for (int i = 0; i < 3; i++)
                {
                    // 휜 대와 거기 매달린 초롱 넷
                    float turn = i * 120f + 15f;
                    Vector3[] stem = { Vector3.down * StemRoot, Around(turn, 0.05f, 0.28f), Around(turn, 0.15f, 0.46f), Around(turn, 0.28f, 0.52f), Around(turn, 0.4f, 0.47f) };
                    AddStrand(draft, plant, 3, _ => 0.01f, Tone.Stem, stem);
                    for (int bell = 0; bell < 4; bell++)
                    {
                        Vector3 hook = bell == 0 ? stem[4] : Vector3.Lerp(stem[2], stem[4], bell / 4f + 0.05f);
                        Matrix4x4 at = plant * At(hook + Vector3.down * 0.015f, Quaternion.Euler(0f, turn + bell * 70f, 0f) * Quaternion.Euler(12f, 0f, 0f), Vector3.one * (bell == 0 ? 0.85f : 1.1f));
                        AddTube(draft, at, near ? 6 : 4, -0.13f, 0f, t => t <= 0f ? 0.07f : t < 0.3f ? 0.052f : t < 1f ? 0.044f : 0f, near ? new[] { 0f, 0.22f, 0.75f, 1f } : new[] { 0f, 0.75f, 1f }, bell % 2 == 0 ? Tone.Blue : Tone.PaleBlue);
                        // 초롱의 어두운 속
                        if (near)
                            AddTube(draft, at, 6, -0.115f, -0.05f, t => 0.058f * (1f - t), new[] { 1f, 0f }, Tone.DeepBlue);
                    }
                }
            }
        }));
        #endregion

        #region MakeWindflower - 바람꽃: 가는 대 끝에 넓은 노란 꽃잎 여섯
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeWindflower(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
        {
            foreach (Matrix4x4 plant in Scatter(7, 16, 0.75f, 14f))
            {
                AddTube(draft, plant, 3, -StemRoot, 0.64f, _ => 0.011f, new[] { 0f, 1f }, Tone.Stem);
                // 대 가운데를 두른 갈라진 잎 셋
                for (int i = 0; near && i < 3; i++)
                    AddBloom(draft, plant * At(Around(i * 120f, 0.05f, 0.4f), Quaternion.Euler(0f, i * 120f, 0f) * Quaternion.Euler(30f, 0f, 0f)), 3, 0.12f, 0.04f, 78f, Tone.Leaf);
                // 옆에서도 꽃잎이 보이게 기울임
                Matrix4x4 head = plant * At(Vector3.up * 0.64f, Quaternion.Euler(36f, 0f, 0f));
                AddBloom(draft, head, near ? 6 : 4, 0.18f, near ? 0.14f : 0.22f, 64f, Tone.Yellow);
                if (near)
                    AddBall(draft, head * At(Vector3.up * 0.02f), 0.032f, 6, 3, Tone.Gold);
            }
        }));
        #endregion
    }
}
