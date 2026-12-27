using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 자원 모양: 광맥 (철·홍옥·청옥·황옥). 프리팹 하나 = 색 줄이 간 바위 하나. 바위는 부딪히고 길찾기를 막음</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>바위를 안 그리는 거리 (m)</summary>
        const float FarVein = 240f;

        /// <summary>바위 가운데의 높이 (m, 크기 1 기준. 나머지는 땅에 묻힘)</summary>
        const float VeinRise = 0.38f;

        #region MakeIronVein - 철광맥: 녹슨 줄이 간 바위
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeIronVein(string name, string kind) => MakeVein(name, 0, Matte, Tone.Rust, Tone.PaleRust);
        #endregion

        #region MakeRubyVein - 홍옥 광맥: 빨간 줄이 간 바위
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeRubyVein(string name, string kind) => MakeVein(name, 1, Gem, Tone.Ruby, Tone.Ruby);
        #endregion

        #region MakeSapphireVein - 청옥 광맥: 파란 줄이 간 바위
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeSapphireVein(string name, string kind) => MakeVein(name, 2, Gem, Tone.Sapphire, Tone.Sapphire);
        #endregion

        #region MakeTopazVein - 황옥 광맥: 노란 줄이 간 바위
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeTopazVein(string name, string kind) => MakeVein(name, 3, Gem, Tone.Topaz, Tone.Topaz);
        #endregion

        #region MakeVein - 큰 바위와 같은 모양의 바위에, 겉을 따라 삐뚤빼뚤 뻗은 색 줄 여럿. 보석이면 줄에서 모난 알이 돋음
        /// <param name="name">프리팹 이름</param>
        /// <param name="shape">바위 모양 번호</param>
        /// <param name="ore">줄의 재질</param>
        /// <param name="tone">줄의 색</param>
        /// <param name="shade">번갈아 칠할 색</param>
        static GameObject MakeVein(string name, int shape, Material ore, Tone tone, Tone shade)
        {
            Func<Vector3, Vector3> surface = BoulderSurface(shape);
            Matrix4x4 rise = At(Vector3.up * VeinRise);
            return BlockRock(MakePiece(name, NearResource * 1.5f, FarVein,
                new PartEntry(Stone, (draft, near) => AddRock(draft, rise, shape, near ? 11 : 4), "Rock"),
                new PartEntry(ore, (draft, near) =>
                {
                    var random = new System.Random(shape * 13 + 5);
                    for (int i = 0; i < 5; i++)
                    {
                        // 밑동 둘레에서 위로 올라가는 줄
                        Vector3 side = Around(i * 72f + Roll(random, -16f, 16f), 1f, -0.3f).normalized;
                        AddSeam(draft, rise, surface, random, side, Quaternion.AngleAxis(Roll(random, -30f, 30f), side) * Vector3.ProjectOnPlane(Vector3.up, side).normalized, Roll(random, 0.13f, 0.2f), 14, near, i % 2 == 0 ? tone : shade, 2, ore == Gem);
                    }
                }, "Ore")), 0.95f, 1.3f);
        }
        #endregion

        #region AddSeam - 바위 겉을 따라 삐뚤빼뚤 뻗은 색 줄 하나: 굵기가 들쭉날쭉하고 끝이 가늘어지며, 가는 줄이 갈라져 나옴 (두 가장자리는 바위 속에 묻혀 틈이 안 보임)
        /// <param name="draft">넣을 면</param>
        /// <param name="at">바위 가운데의 자리</param>
        /// <param name="surface">바위의 겉</param>
        /// <param name="random">뽑기</param>
        /// <param name="side">시작하는 데 (바위 가운데에서 본 쪽)</param>
        /// <param name="ahead">뻗는 쪽 (겉을 따라)</param>
        /// <param name="width">처음의 반 너비 (바위 반지름의 배)</param>
        /// <param name="steps">토막 수</param>
        /// <param name="near">가까운 모양인지 (먼 모양은 토막 둘을 하나로 이음)</param>
        /// <param name="tone">색</param>
        /// <param name="forks">갈라져 나오는 줄 수</param>
        /// <param name="isGem">줄에서 모난 알이 돋는지</param>
        static void AddSeam(MeshEntry draft, Matrix4x4 at, Func<Vector3, Vector3> surface, System.Random random, Vector3 side, Vector3 ahead, float width, int steps, bool near, Tone tone, int forks, bool isGem)
        {
            // 마디마다의 단면: 가운데는 겉보다 조금 나오고 두 끝은 들어감
            var cuts = new List<(Vector3 left, Vector3 top, Vector3 right)>();
            for (int i = 0; i <= steps; i++)
            {
                float half = width * Mathf.Pow(1f - i / (steps + 0.5f), 0.55f) * Roll(random, 0.55f, 1.4f);
                Vector3 across = Vector3.Cross(side, ahead);
                cuts.Add((Skin(side - across * half, 0.96f), Skin(side, 1.035f), Skin(side + across * half, 0.96f)));
                if (forks > 0 && i > 0 && i % (steps / (forks + 1)) == 0 && i < steps)
                    AddSeam(draft, at, surface, random, side, Quaternion.AngleAxis(Roll(random, 38f, 70f) * (i / (steps / (forks + 1)) % 2 == 0 ? 1f : -1f), side) * ahead, half * 0.75f, steps / 2, near, tone, 0, false);
                if (isGem && i % 3 == 1 && Vector3.Dot(side, Vector3.up) > -0.2f)
                {
                    // 줄에서 돋은 알 (뽑기는 먼 모양에서도 같이 해서 줄 모양이 안 바뀜)
                    float size = Roll(random, 0.05f, 0.1f);
                    Quaternion lean = Quaternion.FromToRotation(Vector3.up, side) * Quaternion.Euler(Roll(random, -35f, 35f), Roll(random, 0f, 90f), 0f);
                    if (near)
                        AddCrystal(draft, At(Skin(side, 0.98f), lean), size, size * 2.6f, 5, tone);
                }

                // 겉을 따라 한 걸음
                ahead = Quaternion.AngleAxis(Roll(random, -36f, 36f), side) * ahead;
                Quaternion step = Quaternion.AngleAxis(9f, Vector3.Cross(side, ahead));
                (side, ahead) = (step * side, step * ahead);
            }

            int stride = near ? 1 : 2;
            for (int i = 0; i + stride < cuts.Count; i += stride)
            {
                (Vector3 left, Vector3 top, Vector3 right) low = cuts[i], high = cuts[i + stride];
                draft.Quad(low.left, high.left, high.top, low.top, UvOf(tone));
                draft.Quad(low.top, high.top, high.right, low.right, UvOf(tone));
            }

            Vector3 Skin(Vector3 toward, float depth) => at.MultiplyPoint3x4(surface(toward.normalized) * depth);
        }
        #endregion
    }
}
