using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 자원 모양: 열매 덤불 (산딸기·황금딸기는 휜 가지, 블루베리는 낮고 둥근 덤불). 프리팹 하나 = 덤불 하나</summary>
    public sealed partial class IslandWindow
    {
        #region MakeRaspberry - 산딸기: 빨간 열매 덤불
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeRaspberry(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) => DrawCanes(draft, near, 31, Tone.Red, Tone.DarkRed)));
        #endregion

        #region MakeGoldenRaspberry - 황금딸기: 노란 열매 덤불
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeGoldenRaspberry(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) => DrawCanes(draft, near, 33, Tone.Yellow, Tone.Gold)));
        #endregion

        #region MakeBlueberry - 블루베리: 낮고 둥근 덤불에 파란 열매
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeBlueberry(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
            DrawBush(draft, near, 35, Bush(0.48f, 0.4f), 0.15f, Tone.PaleBlue, Tone.Blue)));
        #endregion

        #region DrawCanes - 딸기 덤불: 잎 덤불에서 휜 가지가 나와 끝에 열매가 매달림
        /// <param name="draft">넣을 면</param>
        /// <param name="near">가까운 모양인지</param>
        /// <param name="seed">뽑기 번호</param>
        /// <param name="berry">열매 색</param>
        /// <param name="shade">번갈아 칠할 열매 색</param>
        static void DrawCanes(MeshEntry draft, bool near, int seed, Tone berry, Tone shade)
        {
            DrawBush(draft, near, seed, Bush(0.5f, 0.5f), 0.19f, berry, shade);
            for (int i = 0; i < 7; i++)
            {
                // 휜 가지 하나
                float turn = i * 51f + 12f, reach = 0.95f + i % 3 * 0.12f;
                Vector3[] cane = { Around(turn, 0.1f, 0.3f), Around(turn, 0.35f, 1.05f), Around(turn, 0.72f, 1.22f + i % 2 * 0.12f), Around(turn, reach, 0.92f) };
                AddStrand(draft, Matrix4x4.identity, 3, _ => 0.012f, Tone.DarkBrown, cane);
                for (int leaf = 0; near && leaf < 6; leaf++)
                    AddLeaf(draft, At(Vector3.Lerp(cane[1 + leaf / 3], cane[2 + leaf / 3], leaf % 3 / 3f), Quaternion.Euler(-10f + leaf * 8f, turn + (leaf % 2 == 0 ? 75f : -75f), 0f)), 0.2f, 0.12f, Tone.Leaf);
                for (int fruit = 0; fruit < (near ? 4 : 1); fruit++)
                    AddBall(draft, At(Vector3.Lerp(cane[3], cane[2], fruit * 0.16f) + Vector3.down * 0.05f), near ? 0.055f : 0.1f, near ? 6 : 4, near ? 4 : 2, fruit % 2 == 0 ? berry : shade);
            }
        }
        #endregion

        #region DrawBush - 잎으로 덮은 둥근 덤불에 열매를 붙임
        /// <param name="draft">넣을 면</param>
        /// <param name="near">가까운 모양인지</param>
        /// <param name="seed">뽑기 번호</param>
        /// <param name="lumps">잎 덩어리</param>
        /// <param name="leaf">잎 길이 (m)</param>
        /// <param name="berry">열매 색</param>
        /// <param name="shade">번갈아 칠할 열매 색</param>
        static void DrawBush(MeshEntry draft, bool near, int seed, (Vector3 middle, Vector3 half)[] lumps, float leaf, Tone berry, Tone shade)
        {
            AddLumps(draft, lumps, near ? 8 : 5, near ? 5 : 3, Tone.DarkLeaf);
            AddFoliage(draft, seed, lumps, near ? 440 : 48, near ? leaf : leaf * 2.2f, Tone.Leaf, Tone.DarkLeaf, Tone.Leaf, Tone.PaleLeaf);
            // 번갈아 두 색
            int count = 0;
            foreach ((Vector3 place, Vector3 side) in Spots(seed + 1, lumps, near ? 64 : 24, -0.1f, 0.95f))
                AddBall(draft, At(place + side * 0.065f), near ? 0.048f : 0.085f, near ? 6 : 4, near ? 3 : 2, count++ % 3 == 0 ? shade : berry);
        }
        #endregion

        #region Bush - 덤불의 잎 덩어리: 가운데 큰 것 하나와 둘레의 작은 것 일곱
        /// <param name="wide">가운데 덩어리의 반지름 (m)</param>
        /// <param name="tall">가운데 덩어리의 반 높이 (m)</param>
        static (Vector3 middle, Vector3 half)[] Bush(float wide, float tall) => Enumerable.Range(0, 7).Select(i => (Around(i * 51.4f + 20f, wide * (0.92f + i % 2 * 0.2f), tall * (0.4f + i * 3 % 7 * 0.09f)), new Vector3(wide, tall, wide) * (0.72f - i % 3 * 0.07f)))
            .Prepend((new Vector3(0f, tall * 0.95f, 0f), new Vector3(wide, tall, wide))).ToArray();
        #endregion
    }
}
