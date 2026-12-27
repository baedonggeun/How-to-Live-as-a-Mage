using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 자원 모양: 나무 (사과나무·참나무·버드나무). 프리팹 하나 = 한 그루. 밑동은 부딪히고 길찾기를 막음</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>자원 나무의 가까운 모양을 쓰는 거리 (m)</summary>
        const float NearResourceTree = 70f;

        #region MakeAppleTree - 사과나무: 낮고 둥근 잎에 빨간 사과가 주렁주렁
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeAppleTree(string name, string kind)
        {
            // 잎 덩어리: 둘레 일곱, 그 위 넷, 가운데 하나
            (Vector3 middle, Vector3 half)[] crown = Enumerable.Range(0, 7).Select(i => (Around(i * 51.4f, 1.6f + i % 2 * 0.15f, 2.95f + i * 3 % 7 * 0.11f), new Vector3(1f, 0.85f, 1f) * (1f - i % 3 * 0.08f)))
                .Concat(Enumerable.Range(0, 4).Select(i => (Around(i * 90f + 30f, 0.8f, 4.25f + i % 2 * 0.3f), new Vector3(1f, 0.85f, 1f)))).Append((new Vector3(0f, 3.6f, 0f), new Vector3(1.5f, 1.2f, 1.5f))).ToArray();
            return BlockBody(MakePiece(name, NearResourceTree, FarTree, new PartEntry(Matte, (draft, near) =>
            {
                AddStrand(draft, Matrix4x4.identity, near ? 8 : 5, t => Mathf.Lerp(0.3f, 0.17f, t), Tone.Bark, new Vector3(0f, -RootDepth, 0f), new Vector3(0.03f, 0.5f, 0.02f), new Vector3(0.12f, 1.3f, 0.04f), new Vector3(0.05f, 2.2f, 0f));
                foreach ((Vector3 middle, Vector3 half) in crown.Take(near ? 7 : 0))
                    AddStrand(draft, Matrix4x4.identity, 5, t => Mathf.Lerp(0.12f, 0.05f, t), Tone.Bark, new Vector3(0.07f, 1.7f, 0f), Vector3.Lerp(new Vector3(0.07f, 1.7f, 0f), middle, 0.55f) + Vector3.down * 0.12f, middle);
                AddLumps(draft, crown, near ? 8 : 5, near ? 5 : 3, Tone.Leaf);
                AddFoliage(draft, 21, crown, near ? 560 : 70, near ? 0.38f : 0.85f, Tone.AppleLeaf, Tone.Leaf, Tone.AppleLeaf, Tone.PaleLeaf);
                foreach ((Vector3 place, Vector3 side) in Spots(22, crown, near ? 60 : 34, -0.9f, 0.6f))
                    AddBall(draft, At(place + side * 0.12f), near ? 0.13f : 0.18f, near ? 7 : 4, near ? 5 : 3, Tone.Red);
            })), 0.34f);
        }
        #endregion

        #region MakeOak - 참나무: 굵은 밑동과 옆으로 넓게 퍼진 울퉁불퉁한 잎
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeOak(string name, string kind)
        {
            // 잎 덩어리: 둘레 아홉, 그 위 다섯, 가운데 큰 것
            (Vector3 middle, Vector3 half)[] crown = Enumerable.Range(0, 9).Select(i => (Around(i * 40f, 4.1f + i % 2 * 0.6f, 6.2f + i * 4 % 9 * 0.2f), new Vector3(2f, 1.5f, 2f) * (1f - i % 3 * 0.08f)))
                .Concat(Enumerable.Range(0, 5).Select(i => (Around(i * 72f + 25f, 2.1f, 9f + i % 2 * 0.6f), new Vector3(2.1f, 1.6f, 2.1f)))).Append((new Vector3(0f, 7.9f, 0f), new Vector3(3.7f, 2.4f, 3.7f))).ToArray();
            return BlockBody(MakePiece(name, NearResourceTree, FarTree, new PartEntry(Matte, (draft, near) =>
            {
                AddStrand(draft, Matrix4x4.identity, near ? 10 : 6, t => t < 0.3f ? 1.05f - t : 0.72f - t * 0.12f, Tone.DarkBark, new Vector3(0f, -1.2f * RootDepth, 0f), new Vector3(0f, 0.7f, 0f), new Vector3(0.1f, 2.1f, 0.05f), new Vector3(0f, 3.9f, 0f));
                // 땅으로 벋은 굵은 뿌리
                for (int i = 0; near && i < 6; i++)
                    AddStrand(draft, Matrix4x4.identity, 5, t => Mathf.Lerp(0.34f, 0.08f, t), Tone.DarkBark, Around(i * 60f + 10f, 0.35f, 0.95f), Around(i * 60f + 14f, 1.05f, 0.28f), Around(i * 60f + 22f, 1.9f, -0.35f));
                foreach ((Vector3 middle, Vector3 half) in crown.Take(near ? 9 : 5))
                    AddStrand(draft, Matrix4x4.identity, near ? 6 : 4, t => Mathf.Lerp(0.4f, 0.12f, t), Tone.DarkBark, new Vector3(0f, 3.4f, 0f), Vector3.Lerp(new Vector3(0f, 3.4f, 0f), middle, 0.5f) + Vector3.down * 0.45f, middle);
                AddLumps(draft, crown, near ? 9 : 6, near ? 5 : 3, Tone.DarkOak);
                AddFoliage(draft, 23, crown, near ? 850 : 100, near ? 0.82f : 1.8f, Tone.OakLeaf, Tone.DarkOak, Tone.OakLeaf, Tone.AppleLeaf);
            })), 0.8f);
        }
        #endregion

        #region MakeWillow - 버드나무: 낮은 우듬지에서 가는 가지가 발처럼 늘어짐
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeWillow(string name, string kind)
        {
            (Vector3 middle, Vector3 half)[] crown = Enumerable.Range(0, 6).Select(i => (Around(i * 60f, 1.7f, 5.1f + i % 2 * 0.4f), new Vector3(1.35f, 0.75f, 1.35f)))
                .Append((new Vector3(0.1f, 5.9f, 0f), new Vector3(2f, 1.05f, 2f))).ToArray();
            return BlockBody(MakePiece(name, NearResourceTree, FarTree, new PartEntry(Matte, (draft, near) =>
            {
                AddStrand(draft, Matrix4x4.identity, near ? 9 : 5, t => Mathf.Lerp(0.55f, 0.32f, t), Tone.Bark, new Vector3(0f, -RootDepth, 0f), new Vector3(0.05f, 0.6f, 0f), new Vector3(0.3f, 1.9f, 0.08f), new Vector3(0.15f, 3.4f, 0f));
                foreach ((Vector3 middle, Vector3 half) in crown.Take(near ? 6 : 3))
                    AddStrand(draft, Matrix4x4.identity, near ? 5 : 3, t => Mathf.Lerp(0.2f, 0.06f, t), Tone.Bark, new Vector3(0.2f, 2.9f, 0f), Vector3.Lerp(new Vector3(0.2f, 2.9f, 0f), middle, 0.6f) + Vector3.up * 0.2f, middle);
                AddLumps(draft, crown, near ? 9 : 6, near ? 5 : 3, Tone.WillowLeaf);
                var random = new System.Random(24);
                int strands = near ? 150 : 44;
                for (int i = 0; i < strands; i++)
                {
                    // 늘어진 가지: 우듬지 위에서 나와 둘레로 휘어 넘고, 조금 벌어지며 땅 가까이까지
                    float turn = i * 137.5f, gap = Mathf.Lerp(1.4f, 3.15f, Mathf.Sqrt((i % 24 + 0.5f) / 24f)), top = 6.1f - gap * 0.3f, end = Roll(random, 0.35f, 2.2f);
                    AddRibbon(draft, Matrix4x4.identity, Around(turn + 90f + Roll(random, -40f, 40f), 1f, 0f), t => (near ? 0.2f : 0.5f) * (t < 1f ? 0.75f + t * 0.5f : 0.15f), i % 3 == 0 ? Tone.PaleWillow : Tone.WillowLeaf,
                        Around(turn, gap * 0.45f, 6.95f - gap * 0.12f), Around(turn, gap * 0.8f, 6.75f - gap * 0.2f), Around(turn, gap, top), Around(turn + 2f, gap + 0.2f, Mathf.Lerp(top, end, 0.4f)), Around(turn - 2f, gap + 0.28f, Mathf.Lerp(top, end, 0.78f)), Around(turn, gap + 0.26f, end));
                }
            })), 0.5f);
        }
        #endregion
    }
}
