using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    // 분위기 연출 (기획 '분위기 연출'): 때와 날씨마다 얼마나 나오는지와 그 색. 값은 기획의 '낮밤 연출 모형'에서 옴. 연출마다의 세기(디버그 패널)는 SkyController가 곱하고, 거리·높이에 따른 식은 셰이더(Sky.hlsl)에 있음
    public static partial class SkyCalculator
    {
        /// <summary>보조광의 색 (햇빛에 곱함. 옅은 살구색, 해의 5분의 1 세기)</summary>
        static readonly Color BounceTint = new(0.25f, 0.18f, 0.115f);

        /// <summary>보조광이 비출 때 그늘의 빛에 곱하는 색 (되비친 따뜻한 빛과 갈리게 푸르게)</summary>
        static readonly Color BounceCool = new(0.76f, 0.9f, 1.14f);

        /// <summary>보조광이 어느 면에나 닿는 몫과, 해 반대쪽을 보는 면일수록 더 닿는 몫 (모형의 0.16 + 0.84 × 마주 보는 정도를, 주변광에 담기는 고른 빛과 한쪽 빛으로 나눔)</summary>
        const float BounceEven = 0.37f, BounceSide = 0.42f;

        /// <summary>먼 곳 안개가 가장 짙을 때 덮는 비율과, 밤에 옅어지는 비율</summary>
        const float HazeMost = 0.82f, HazeNight = 0.85f;

        /// <summary>낮은 안개가 가장 짙을 때 덮는 비율 (해 뜰 때)</summary>
        const float MistMost = 0.9f;

        /// <summary>해 뜰 때를 1로 볼 때 해 질 때와 밤의 낮은 안개</summary>
        const float MistEvening = 0.75f, MistNight = 1f / 3f;

        /// <summary>낮은 안개가 걷히기 시작하는 해 높이와 다 걷히는 해 높이 (도)</summary>
        const float MistThins = 9f, MistGone = 30f;

        /// <summary>낮은 안개가 받는 빛의 몫: 그늘의 빛, 해·달빛, 해 쪽을 볼 때 더 받는 해·달빛 (모형에서 안개 속 빛줄기가 차지하던 몫은 중간 값으로 넣음)</summary>
        const float MistShade = 0.2475f, MistEven = 0.035f, MistToward = 0.238f;

        /// <summary>낮은 안개가 밤에 어두워지는 비율 (Sky.hlsl의 하늘색 몫과 같음)</summary>
        const float MistDim = 0.4f;

        /// <summary>비·안개 날 색 보정과 화면 가장자리의 어둠이 줄어드는 비율</summary>
        const float GradeDull = 0.5f;

        /// <summary>색 보정 표의 때 (그날 시각, 초)</summary>
        static readonly float[] GradeTimes = { 0f, 70f, 150f, 265f, 308f, 335f, 365f, 540f, 568f, 600f };

        /// <summary>그때 어두운 데에 곱하는 색 (rgb)과 색의 짙기 (w, 1 = 그대로)</summary>
        static readonly Vector4[] GradeLows =
        {
            new(0.93f, 0.97f, 1.1f, 1.1f), new(0.94f, 0.99f, 1.08f, 1.12f), new(0.94f, 1f, 1.08f, 1.12f), new(0.94f, 0.97f, 1.1f, 1.12f), new(0.95f, 0.92f, 1.14f, 1.1f),
            new(0.92f, 0.92f, 1.18f, 1.1f), new(0.84f, 0.97f, 1.18f, 1.08f), new(0.84f, 0.97f, 1.18f, 1.08f), new(0.93f, 0.94f, 1.16f, 1.1f), new(0.93f, 0.97f, 1.1f, 1.1f),
        };

        /// <summary>그때 밝은 데에 곱하는 색 (rgb)과 또렷함 (w, 0 = 그대로)</summary>
        static readonly Vector4[] GradeHighs =
        {
            new(1.07f, 1.01f, 0.92f, 0.16f), new(1.04f, 1.02f, 0.95f, 0.2f), new(1.04f, 1.02f, 0.94f, 0.22f), new(1.06f, 1.01f, 0.92f, 0.2f), new(1.1f, 0.99f, 0.86f, 0.17f),
            new(1.07f, 0.96f, 0.97f, 0.14f), new(1.02f, 1f, 1.02f, 0.1f), new(1.02f, 1f, 1.02f, 0.1f), new(1.08f, 0.97f, 0.94f, 0.14f), new(1.07f, 1.01f, 0.92f, 0.16f),
        };

        /// <summary>색 보정을 안 할 때의 값 (어두운 데, 밝은 데)</summary>
        public static readonly Vector4 PlainLow = Vector4.one, PlainHigh = new(1f, 1f, 1f, 0f);

        #region AddMood - 때와 날씨마다 연출이 얼마나 나오는지 셈함. 비·안개 날에는 구름 그림자·낮은 안개·꽃가루가 없고(반딧불이는 비 오는 날만), 색 보정은 절반
        /// <param name="look">빛과 주변광까지 셈한 하늘 (연출 값을 채움)</param>
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        static void AddMood(ref SkySpec look, float timeOfDay)
        {
            // 낮인 정도, 갠 정도
            float day = 1f - look.Night;
            float clear = Clear(look);
            look.Cloudy = look.Pollen = day * clear;
            look.Fireflies = look.Night * (1f - look.Rain);
            look.Haze = HazeMost * (1f - look.Night * HazeNight) * (1f - Dull(look));
            // 낮은 안개의 짙기: 해가 동쪽이면 아침, 서쪽이면 저녁이고, 밤으로 서서히 이음
            float mist = Mathf.Lerp(look.Sun.x > 0f ? 1f : MistEvening, MistNight, look.Night);
            look.Mist = MistMost * mist * (1f - Smooth(MistThins, MistGone, look.SunHeight)) * clear;
            look.MistLight = look.Above * (MistShade * (1f - look.Night * MistDim)) + look.LampLight * MistEven;
            look.MistGlow = look.LampLight * MistToward;
            // 색 보정: 바로 앞뒤 때 사이를 고르게 이음
            int next = 1;
            while (next < GradeTimes.Length - 1 && timeOfDay > GradeTimes[next]) next++;
            float part = Mathf.InverseLerp(GradeTimes[next - 1], GradeTimes[next], timeOfDay);
            look.Edge = 1f - GradeDull * Mathf.Max(look.Rain, look.Fog);
            look.GradeLow = Vector4.Lerp(PlainLow, Vector4.Lerp(GradeLows[next - 1], GradeLows[next], part), look.Edge);
            look.GradeHigh = Vector4.Lerp(PlainHigh, Vector4.Lerp(GradeHighs[next - 1], GradeHighs[next], part), look.Edge);
        }
        #endregion

        #region Bounced - 보조광: 해 반대쪽 옆에서 되비친 옅은 살구빛을 주변광에 더하고, 원래 그늘빛은 푸르게. 햇빛이 드는 만큼만이라 밤과 비 오는 날에는 거의 없음
        /// <param name="probe">주변광</param>
        /// <param name="look">하늘과 빛</param>
        /// <param name="strength">세기 (0 = 없음, 1 = 그대로)</param>
        public static SphericalHarmonicsL2 Bounced(SphericalHarmonicsL2 probe, in SkySpec look, float strength)
        {
            float amount = strength * (1f - look.Night) * look.Direct;
            // 되비친 빛이 오는 쪽 (해 반대쪽, 땅 위 방향)
            Vector3 from = -Flat(look.LampFrom);
            for (int channel = 0; channel < 3; channel++)
            {
                // 되비친 빛, 원래 빛에 남길 비율
                float light = look.LampLight[channel] * BounceTint[channel] * amount;
                float keep = 1f + (BounceCool[channel] - 1f) * amount;
                probe[channel, 0] = probe[channel, 0] * keep + light * BounceEven;
                probe[channel, 1] *= keep;
                probe[channel, 2] += light * BounceSide * from.z;
                probe[channel, 3] += light * BounceSide * from.x;
            }
            return probe;
        }
        #endregion
    }
}
