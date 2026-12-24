using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>하늘과 빛 계산 (순수 함수): 그날 시각과 날씨 → 해·달 자리, 빛과 주변광, 화면 밝기, 밤이 된 정도, 빛줄기. 시작값은 기획의 '낮밤 모형'과 '낮밤 연출 모형'에서 옴. 빛이 공기에 흩어지는 계산은 SkyCalculator.Air.cs, 땅을 비추는 조명과 낮 그늘은 SkyCalculator.Lamp.cs, 분위기 연출은 SkyCalculator.Mood.cs</summary>
    public static partial class SkyCalculator
    {
        /// <summary>해가 도는 길이 머리 위에서 남쪽으로 기운 각도 (라디안. 35도)</summary>
        const float Tilt = 35f * Mathf.Deg2Rad;

        /// <summary>해 높이가 이보다 낮으면 달이 땅을 비춤 (도). 바뀌는 순간에는 해와 달 모두 꺼져 있음</summary>
        const float SwapHeight = -10f;

        /// <summary>햇빛의 세기</summary>
        const float SunPower = 20f;

        /// <summary>달빛의 세기 (달이 높이 떴을 때)</summary>
        const float MoonPower = 0.2f;

        /// <summary>비가 다 올 때 화면 밝기에 더 곱하는 배율 (구름에 해가 가려서)</summary>
        const float RainExposure = 1.45f;

        /// <summary>밤에 보이는 거리에서 남는 정도가 6%가 되는 값: exp(-1.677²) = 0.06</summary>
        const float SightReach = 1.677f;

        /// <summary>밤에 땅과 나무가 어둑하게라도 보이게 더하는 달밤 빛 (화면 밝기를 안 곱함)</summary>
        static readonly Color NightLift = new(0.063f, 0.082f, 0.105f);

        /// <summary>해·달이 없어도 남는 밤하늘 빛</summary>
        static readonly Color NightGlow = new(0.0032f, 0.0052f, 0.0118f);

        /// <summary>땅이 빛을 튕기는 색</summary>
        static readonly Color GroundBounce = new(0.1f, 0.13f, 0.07f);

        /// <summary>흐린 하늘과 안개의 색 (밝기 1일 때)</summary>
        static readonly Color Overcast = new(0.93f, 0.98f, 1.06f);

        /// <summary>그날 시각(초) → 해가 하늘을 돈 각도(도). 180에서 지고 360에서 뜸</summary>
        static readonly Vector2[] Orbit = { new(0f, 12f), new(300f, 168f), new(330f, 180f), new(360f, 194f), new(540f, 346f), new(570f, 360f), new(600f, 372f) };

        /// <summary>해 높이(도) → 화면 밝기 배율</summary>
        static readonly Vector2[] Exposures = { new(-90f, 3.2f), new(-20f, 3.2f), new(-13f, 5f), new(-9f, 7.5f), new(-6f, 6f), new(-3f, 2.6f), new(0f, 1f), new(8f, 0.5f), new(25f, 0.36f), new(90f, 0.34f) };

        #region At - 그날 시각과 날씨의 하늘과 빛
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        /// <param name="rain">비가 겹친 정도 (0~1)</param>
        /// <param name="fog">안개가 겹친 정도 (0~1)</param>
        /// <param name="nightPower">밤의 밝기에 곱하는 배율 (1 = 그대로)</param>
        public static SkySpec At(float timeOfDay, float rain, float fog, float nightPower = 1f)
        {
            var look = new SkySpec { Rain = rain, Fog = fog, Turn = Along(Orbit, timeOfDay) };
            // 해가 돈 각도 (라디안)
            float turn = look.Turn * Mathf.Deg2Rad;
            look.Sun = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn) * Mathf.Cos(Tilt), -Mathf.Sin(turn) * Mathf.Sin(Tilt));
            look.SunHeight = Mathf.Asin(Mathf.Clamp(look.Sun.y, -1f, 1f)) * Mathf.Rad2Deg;
            // 해가 비추는지 (아니면 달)
            bool isSun = look.SunHeight > SwapHeight;
            look.LightFrom = isSun ? look.Sun : -look.Sun;
            look.Night = Smooth(2f, -9f, look.SunHeight);
            look.Exposure = Along(Exposures, look.SunHeight) * Mathf.Lerp(1f, RainExposure, rain) * Mathf.Lerp(1f, nightPower, look.Night);
            look.Scatter = (isSun ? SunPower : MoonPower * Smooth(10f, 19f, -look.SunHeight)) * look.Exposure;
            look.Dust = 1f + 2.2f * fog + 1.2f * rain;
            look.Glow = NightGlow * look.Exposure;
            look.Light = Through(EyeHeight, look.LightFrom.y) * (look.Scatter / Mathf.PI * Smooth(-0.012f, 0.05f, look.LightFrom.y));
            look.Direct = Mathf.Lerp(1f, 0.05f, rain) * Mathf.Lerp(1f, 0.22f, fog);
            look.Shafts = ShaftsAt(look);
            AddLamp(ref look, isSun);
            AddAmbient(ref look, nightPower);
            AddShade(ref look);
            AddMood(ref look, timeOfDay);
            return look;
        }
        #endregion

        #region IsSunUp - 그날 시각에 해가 지평선 위에 있는지
        /// <param name="timeOfDay">그날 흐른 시간 (초)</param>
        public static bool IsSunUp(float timeOfDay) => Mathf.Repeat(Along(Orbit, timeOfDay), 360f) < 180f;
        #endregion

        #region AddAmbient - 하늘 네 곳(머리 위, 빛 쪽, 반대쪽, 옆)의 빛을 모아 주변광을 셈함. 흐리면 회색이 되고, 밤에는 어둑하게 보이도록 조금 더함
        /// <param name="look">해·달빛까지 셈한 하늘 (주변광을 채움)</param>
        /// <param name="nightPower">밤의 밝기에 곱하는 배율</param>
        static void AddAmbient(ref SkySpec look, float nightPower)
        {
            // 빛이 있는 쪽 (땅 위 방향)과 그 옆
            Vector3 toward = Flat(look.LightFrom);
            var side = new Vector3(-toward.z, 0f, toward.x);
            // 지평선보다 조금 위를 봄
            Vector3 up = Vector3.up * 0.7f;
            look.Sky = Scattered(Vector3.up, look) * 0.3f + (Scattered(toward + up, look) + Scattered(up - toward, look) + Scattered(side + up, look) * 2f) * 0.175f;
            look.Sky = look.Sky * look.Scatter + look.Glow * 1.3f;
            look.SkyLevel = look.Sky.r * 0.3f + look.Sky.g * 0.5f + look.Sky.b * 0.2f;
            // 흐린 정도와 밤에 더하는 빛
            float dull = Dull(look);
            Color lift = NightLift * (look.Night * (1f - dull * 0.35f) * nightPower);
            look.Above = Color.Lerp(look.Sky, Overcast * (look.SkyLevel * 1.25f), dull) + lift;
            look.Below = (look.Light * Mathf.Max(look.LightFrom.y, 0f) + look.Sky) * GroundBounce + lift * 0.1f;
        }
        #endregion

        #region ShaftsAt - 빛줄기 진하기: 해가 떠 있을 때만. 맑으면 해가 높아질수록 없어지고, 안개가 끼면 3배 진하고, 비가 오면 없음
        /// <param name="look">해 높이와 날씨가 든 하늘</param>
        static float ShaftsAt(in SkySpec look)
        {
            if (look.SunHeight <= -1f || look.Rain >= 0.5f) return 0f;
            // 맑을 때와 안개 낄 때
            float clear = 0.0011f * (1f - Smooth(14f, 32f, look.SunHeight));
            float foggy = 0.0034f * (1f - 0.55f * Smooth(8f, 40f, look.SunHeight));
            return Mathf.Lerp(clear, foggy, look.Fog) * (1f - look.Rain * 2f);
        }
        #endregion

        #region Fill - 해를 바라볼 때 그늘진 앞면에 비출 노을빛: 해가 낮고 해 쪽을 볼수록 세고, 안개가 끼거나 눈부심을 안 줄이면 없음
        /// <param name="look">하늘과 빛</param>
        /// <param name="gaze">보는 쪽</param>
        /// <param name="glare">남기는 눈부심 (0~1, 1 = 안 줄임)</param>
        public static Color Fill(in SkySpec look, Vector3 gaze, float glare)
        {
            // 해 쪽을 보는 정도 (땅 위 방향)
            float facing = Smooth(0.2f, 0.95f, Vector3.Dot(Flat(gaze), Flat(look.Sun)));
            float amount = (1f - glare) * (1f - look.Fog) * facing * (1f - Smooth(18f, 38f, look.SunHeight)) * Smooth(-7f, -1f, look.SunHeight);
            if (amount <= 0f) return Color.clear;
            // 밝기를 1로 맞춘 햇빛 색 (해가 지평선에 닿으면 새빨개져서 그보다 조금 높을 때 색까지만)
            Color warm = Through(EyeHeight, Mathf.Max(look.Sun.y, LowestView));
            warm /= Luminance(warm);
            return Color.Lerp(Color.white, warm, 0.7f) * (look.SkyLevel * amount);
        }
        #endregion

        #region Pale - 밝기는 그대로 두고 색만 흰빛 쪽으로 뺌
        /// <param name="color">색 (선형)</param>
        /// <param name="amount">빼는 정도 (0 = 그대로, 1 = 흰빛)</param>
        public static Color Pale(Color color, float amount) => Color.Lerp(color, Color.white * Luminance(color), amount);
        #endregion

        #region NightDensity - 밤의 어둠이 지수 제곱으로 짙어지는 정도 (보이는 거리에서 6% 남음)
        /// <param name="sight">밤에 보이는 거리 (m)</param>
        /// <param name="night">밤이 된 정도 (0~1)</param>
        public static float NightDensity(float sight, float night) => SightReach / Mathf.Max(sight, 1f) * night;
        #endregion

        #region Spin - 별 하늘을 돌리는 행렬 (해가 도는 축으로, 해와 같이 돎)
        /// <param name="look">하늘과 빛</param>
        public static Matrix4x4 Spin(in SkySpec look) => Matrix4x4.Rotate(Quaternion.AngleAxis(-look.Turn, new Vector3(0f, Mathf.Sin(Tilt), Mathf.Cos(Tilt))));
        #endregion

        #region Dull - 하늘이 흐린 정도 (비면 1, 안개면 0.85)
        /// <param name="look">하늘과 빛</param>
        public static float Dull(in SkySpec look) => Mathf.Max(look.Rain, look.Fog * 0.85f);
        #endregion

        #region Probe - 위아래 두 빛을 주변광으로 (옆을 보는 면은 그 사이)
        /// <param name="above">위를 보는 면에 닿는 빛</param>
        /// <param name="below">아래를 보는 면에 닿는 빛</param>
        public static SphericalHarmonicsL2 Probe(Color above, Color below)
        {
            var probe = new SphericalHarmonicsL2();
            for (int channel = 0; channel < 3; channel++)
            {
                probe[channel, 0] = (above[channel] + below[channel]) * 0.5f;
                probe[channel, 1] = (above[channel] - below[channel]) * 0.5f;
            }
            return probe;
        }
        #endregion

        #region Tone - 화면 밝기 곡선 (Sky.hlsl의 SkyTone에서 색 보정을 뺀 것). 곡선 뒤에 그리는 빗줄기의 밝기를 맞출 때 씀
        /// <param name="level">밝기 (선형)</param>
        public static float Tone(float level) => Mathf.GammaToLinearSpace(Mathf.Pow(Mathf.Clamp01(level * (2.51f * level + 0.03f) / (level * (2.43f * level + 0.59f) + 0.14f)), 1f / 2.2f));
        #endregion

        #region Luminance - 색의 밝기
        /// <param name="color">색 (선형)</param>
        static float Luminance(Color color) => color.r * 0.3f + color.g * 0.55f + color.b * 0.15f;
        #endregion

        #region Flat - 땅 위 방향만 남김 (위아래를 보고 있으면 0)
        /// <param name="direction">방향</param>
        static Vector3 Flat(Vector3 direction) => new Vector3(direction.x, 0f, direction.z).normalized;
        #endregion

        #region Smooth - a에서 0, b에서 1로 부드럽게 바뀌는 값 (a가 b보다 커도 됨)
        /// <param name="a">0이 되는 값</param>
        /// <param name="b">1이 되는 값</param>
        /// <param name="x">지금 값</param>
        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, (x - a) / (b - a));
        #endregion

        #region Along - 적어 둔 점 사이를 곧게 이은 값 (x가 커지는 차례, 밖이면 끝 값)
        /// <param name="points">x = 재는 값, y = 그때 값</param>
        /// <param name="x">지금 재는 값</param>
        static float Along(Vector2[] points, float x)
        {
            for (int i = 1; i < points.Length; i++)
                if (x <= points[i].x) return Mathf.Lerp(points[i - 1].y, points[i].y, Mathf.InverseLerp(points[i - 1].x, points[i].x, x));
            return points[^1].y;
        }
        #endregion
    }
}
