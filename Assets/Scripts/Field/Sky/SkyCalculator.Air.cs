using UnityEngine;

namespace Mage
{
    // 공기에 흩어지는 빛: 해·달빛이 공기를 지나며 줄어드는 정도와, 하늘 한 방향에서 오는 빛의 색. Sky.hlsl의 식과 같은 계산 (빛·주변광은 여기서, 화면에 보이는 하늘은 셰이더에서)
    public static partial class SkyCalculator
    {
        /// <summary>땅의 반지름 (km)</summary>
        const float GroundRadius = 6360f;

        /// <summary>공기가 끝나는 곳의 반지름 (km)</summary>
        const float AirRadius = 6440f;

        /// <summary>보는 눈의 높이 (km)</summary>
        const float EyeHeight = 0.1f;

        /// <summary>하늘색을 재는 가장 낮은 높이 (방향의 위 성분, 3도. Sky.hlsl의 SKY_LOWEST_VIEW와 같음. 이보다 낮으면 해 진 뒤 자줏빛이 돌아서 이 높이의 색을 씀)</summary>
        const float LowestView = 0.05f;

        /// <summary>지평선에서 밤하늘 빛이 짙어지는 배율 (Sky 셰이더의 1 + 1.2 × exp(-5 × 높이)를 LowestView에서 잰 값)</summary>
        const float HorizonGlow = 1.93f;

        /// <summary>공기 알갱이가 많은 높이 (km)</summary>
        const float AirDepth = 8f;

        /// <summary>먼지가 많은 높이 (km)</summary>
        const float DustDepth = 1.2f;

        /// <summary>먼지가 빛을 흩뿌리는 정도</summary>
        const float DustScatter = 4e-3f;

        /// <summary>먼지가 빛을 가리는 정도</summary>
        const float DustOut = 8.4e-3f;

        /// <summary>하늘 한 방향을 나눠 재는 칸 수 (Sky 셰이더의 AIR_STEPS와 같음)</summary>
        const int AirSteps = 10;

        /// <summary>공기 알갱이가 빛을 흩뿌리는 정도 (파란빛이 가장 많이 흩어짐)</summary>
        static readonly Color AirScatter = new(5.8e-3f, 13.5e-3f, 33.1e-3f);

        /// <summary>오존이 빛을 가리는 정도</summary>
        static readonly Color OzoneOut = new(0.65e-3f, 1.88e-3f, 0.085e-3f);

        #region Horizon - 지평선 하늘색을 빛이 있는 쪽(0번)부터 반대쪽(끝)까지 같은 각도로 나눠 담음 (사이는 셰이더가 이음)
        /// <param name="look">하늘과 빛</param>
        /// <param name="colors">담을 곳 (Sky.hlsl의 _SkyHorizonColors와 같은 칸 수)</param>
        public static void Horizon(in SkySpec look, Vector4[] colors)
        {
            // 빛이 있는 쪽 (땅 위 방향)과 그 옆
            Vector3 toward = Flat(look.LightFrom);
            var side = new Vector3(-toward.z, 0f, toward.x);
            for (int i = 0; i < colors.Length; i++)
            {
                // 빛에서 벌어진 각도
                float angle = Mathf.PI * i / (colors.Length - 1);
                colors[i] = Scattered(toward * Mathf.Cos(angle) + side * Mathf.Sin(angle), look) * look.Scatter + look.Glow * HorizonGlow;
            }
        }
        #endregion

        #region Through - 해·달빛이 공기를 지나 그 높이에 닿는 비율 (색마다)
        /// <param name="height">땅에서 높이 (km)</param>
        /// <param name="up">빛이 있는 쪽의 위 성분 (1 = 머리 위, 0 = 지평선)</param>
        static Color Through(float height, float up)
        {
            // 땅 한가운데에서 거리
            float radius = GroundRadius + height;
            // 지나온 공기·먼지·오존의 양
            float air = AirDepth * Mathf.Exp(-height / AirDepth) * Slant(radius / AirDepth, up);
            float dust = DustDepth * Mathf.Exp(-height / DustDepth) * Slant(radius / DustDepth, up);
            float shell = (GroundRadius + 25f) / radius;
            float ozone = 15f / Mathf.Sqrt(Mathf.Max(2e-3f, 1f - (1f - up * up) / (shell * shell))) * (1f - Smooth(10f, 40f, height));
            // 가려진 양 (색마다)
            Color lost = AirScatter * air + OzoneOut * ozone;
            return new Color(Left(lost.r), Left(lost.g), Left(lost.b));

            // 가려지고 남는 비율
            float Left(float amount) => Mathf.Exp(-Mathf.Min(60f, amount + DustOut * dust));
        }
        #endregion

        #region Slant - 빛이 비스듬히 들어올 때 지나는 공기가 곧게 들어올 때의 몇 배인지 (둥근 땅 기준)
        /// <param name="x">반지름 ÷ 공기 두께</param>
        /// <param name="up">빛이 있는 쪽의 위 성분</param>
        static float Slant(float x, float up)
        {
            // 지평선에서 오는 빛의 배율
            float level = Mathf.Sqrt(1.5708f * x);
            if (up >= 0f) return level / ((level - 1f) * up + 1f);
            // 지평선 밑에서 오는 빛
            float s = Mathf.Sqrt(Mathf.Max(0f, 1f - up * up));
            return level / ((level - 1f) * up - 1f) + 2f * level * Mathf.Exp(Mathf.Min(70f, x - x * s)) * Mathf.Sqrt(s);
        }
        #endregion

        #region Scattered - 하늘 한 방향에서 눈으로 오는 빛 (빛의 세기 1일 때)
        /// <param name="direction">보는 쪽 (LowestView보다 낮으면 그 높이)</param>
        /// <param name="look">빛이 있는 쪽과 먼지 배율이 든 하늘</param>
        static Color Scattered(Vector3 direction, in SkySpec look)
        {
            direction.y = Mathf.Max(direction.y, LowestView);
            direction.Normalize();
            // 빛 쪽과 이루는 각에 따라 흩어지는 비율 (공기, 먼지)
            float mu = Vector3.Dot(direction, look.LightFrom);
            float airPhase = 0.0596831f * (1f + mu * mu);
            float dustPhase = 0.0286479f / Mathf.Pow(Mathf.Max(1e-3f, 1.64f - 1.6f * mu), 1.5f);
            // 눈에서 공기 끝까지의 거리
            float start = GroundRadius + EyeHeight;
            float b = start * direction.y;
            float end = -b + Mathf.Sqrt(b * b + AirRadius * AirRadius - start * start);
            // 모은 빛, 남은 비율, 지나온 거리
            Color sum = Color.clear;
            Color left = Color.white;
            float passed = 0f;
            for (int i = 1; i <= AirSteps; i++)
            {
                // 이 칸의 끝·길이·가운데 (가까운 곳을 더 촘촘히)
                float u = i / (float)AirSteps;
                float next = end * u * u;
                float length = next - passed;
                float at = 0.5f * (next + passed);
                passed = next;
                // 그 자리의 높이와 거기서 본 빛의 높이
                float radius = Mathf.Sqrt(start * start + at * at + 2f * start * at * direction.y);
                float height = radius - GroundRadius;
                Color light = Through(height, (start * look.LightFrom.y + at * mu) / radius);
                // 그 높이의 공기·먼지·오존
                float air = Mathf.Exp(-height / AirDepth);
                float dust = Mathf.Exp(-height / DustDepth) * look.Dust;
                float ozone = Mathf.Max(0f, 1f - Mathf.Abs(height - 25f) / 15f);
                for (int channel = 0; channel < 3; channel++)
                {
                    float lost = AirScatter[channel] * air + DustOut * dust + OzoneOut[channel] * ozone + 1e-7f;
                    float scatter = AirScatter[channel] * air;
                    // 바로 흩어진 빛과 여러 번 흩어진 빛
                    float gained = (scatter * airPhase + DustScatter * dust * dustPhase) * light[channel] + (scatter + DustScatter * dust) * 0.034f * Mathf.Pow(light[channel], 0.35f);
                    float kept = Mathf.Exp(-lost * length);
                    sum[channel] += left[channel] * gained * (1f - kept) / lost;
                    left[channel] *= kept;
                }
            }
            return sum;
        }
        #endregion
    }
}
