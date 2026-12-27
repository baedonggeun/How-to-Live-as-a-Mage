using UnityEngine;

namespace Mage
{
    /// <summary>섬 만들기 창 - 자원 모양: 버섯 (곰보버섯·먹물버섯. 빛버섯은 밤 불빛 GlowMushroom.prefab이 이미 있음). 프리팹 하나 = 여러 송이</summary>
    public sealed partial class IslandWindow
    {
        #region MakeMorel - 곰보버섯: 벌집처럼 움푹움푹 파인 갈색 갓
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeMorel(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
        {
            foreach (Matrix4x4 mushroom in Scatter(11, 7, 0.75f, 9f))
            {
                AddTube(draft, mushroom, near ? 7 : 5, -StemRoot, 0.24f, t => 0.075f - 0.018f * t, new[] { 0f, 1f }, Tone.Cream);
                if (!near)
                {
                    AddTube(draft, mushroom, 6, 0.18f, 0.62f, t => 0.13f * Swell(t, 0.32f), Rings(0.32f, 1), Tone.Brown);
                    continue;
                }

                // 갓을 도는 마름모 칸 (줄마다 반 칸씩 어긋남)
                const int cells = 8, rows = 7;
                for (int row = 0; row < rows; row++)
                for (int cell = 0; cell < cells; cell++)
                    AddPit(mushroom, cell + row % 2 * 0.5f, row);
            }

            // 마름모 칸 하나: 도드라진 테와 움푹한 속
            void AddPit(Matrix4x4 at, float turn, float row)
            {
                const float deep = 0.68f;
                // 칸 가운데에서 본 네 귀퉁이 (아래, 왼쪽, 위, 오른쪽)
                Vector2[] corners = { new(0f, -1f), new(-0.5f, 0f), new(0f, 1f), new(0.5f, 0f) };
                Vector3 pit = Cap(turn, row, deep);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 from = corners[i], to = corners[(i + 1) % 4];
                    // 테의 바깥과 안
                    Vector3 a = Cap(turn + from.x, row + from.y, 1f), b = Cap(turn + to.x, row + to.y, 1f), c = Cap(turn + to.x * 0.7f, row + to.y * 0.7f, 0.98f), d = Cap(turn + from.x * 0.7f, row + from.y * 0.7f, 0.98f);
                    draft.Quad(a, b, c, d, UvOf(Tone.Brown));
                    draft.Quad(d, c, pit, pit, UvOf(Tone.DarkBrown));
                }

                // 갓 겉의 한 점 (둘레의 칸, 줄, 가운데에서의 깊이)
                Vector3 Cap(float cell, float line, float depth)
                {
                    float t = Mathf.Clamp01((line + 1f) / 8f), angle = cell * Mathf.PI / 4f, wide = 0.13f * Swell(t, 0.32f) * depth;
                    return at.MultiplyPoint3x4(new Vector3(Mathf.Cos(angle) * wide, Mathf.Lerp(0.18f, 0.62f, t), Mathf.Sin(angle) * wide));
                }
            }
        }));
        #endregion

        #region MakeInkCap - 먹물버섯: 끝이 검게 녹아 먹물이 뚝뚝 떨어지는 종 모양 갓
        /// <param name="name">프리팹 이름</param>
        /// <param name="kind">종류 이름 (도면)</param>
        static GameObject MakeInkCap(string name, string kind) => MakePiece(name, NearResource, FarOf(kind), new PartEntry(Matte, (draft, near) =>
        {
            int sides = near ? 8 : 5;
            foreach (Matrix4x4 mushroom in Scatter(12, 7, 0.8f, 7f))
            {
                AddTube(draft, mushroom, near ? 6 : 4, -StemRoot, 0.42f, t => 0.036f - 0.01f * t, new[] { 0f, 1f }, Tone.White);
                // 갓: 아래부터 검은 띠, 잿빛 띠, 흰 머리
                AddTube(draft, mushroom, sides, 0.34f, 0.42f, t => Mathf.Lerp(0.135f, 0.13f, t), new[] { 0f, 1f }, Tone.Ink);
                AddTube(draft, mushroom, sides, 0.42f, 0.5f, t => Mathf.Lerp(0.13f, 0.112f, t), new[] { 0f, 1f }, Tone.Grey);
                AddTube(draft, mushroom, sides, 0.5f, 0.68f, t => 0.112f * Mathf.Sqrt(1f - t * t), near ? new[] { 0f, 0.4f, 0.75f, 1f } : new[] { 0f, 0.6f, 1f }, Tone.White);
                // 갓 밑
                AddTube(draft, mushroom, sides, 0.34f, 0.36f, t => 0.135f * (1f - t), new[] { 1f, 0f }, Tone.Ink);
                if (!near)
                    continue;

                for (int i = 0; i < 9; i++)
                    AddLeaf(draft, mushroom * At(Around(i * 137f, 0.105f - i * 0.004f, 0.48f + i * 0.012f), Quaternion.Euler(0f, i * 137f, 0f) * Quaternion.Euler(35f, 0f, 0f)), 0.06f, 0.05f, Tone.Cream);
                for (int i = 0; i < 9; i++)
                {
                    // 갓 끝에서 늘어진 먹물: 위는 가늘고 끝에 방울이 맺힘
                    float drip = 0.05f + i * 5 % 9 * 0.012f;
                    AddTube(draft, mushroom * At(Around(i * 40f, 0.128f, 0.345f)), 4, -drip - 0.03f, 0f, t => t <= 0f ? 0f : t < 0.4f ? 0.016f : t < 1f ? 0.006f : 0.014f, new[] { 0f, 0.25f, 0.6f, 1f }, Tone.Ink);
                }

                // 밑에 고인 먹물
                AddTube(draft, mushroom, 7, -0.08f, 0.035f, t => t <= 0f ? 0.26f : t < 1f ? 0.2f : 0f, new[] { 0f, 0.92f, 1f }, Tone.Ink);
            }
        }));
        #endregion
    }
}
