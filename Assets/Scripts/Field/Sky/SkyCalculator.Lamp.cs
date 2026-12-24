using UnityEngine;

namespace Mage
{
    // 땅을 비추는 빛 (기획 '땅을 비추는 빛'): 하늘에 보이는 해·달보다 높은 데서 오는 조명과, 밝힌 낮 그늘. 해가 낮아도 땅이 다 그늘에 안 덮이고 그늘 안도 보임. 비·안개 날 낮의 땅은 맑은 날 그늘만큼 밝고, 밤은 땅이 받는 빛의 양을 그대로 둠
    public static partial class SkyCalculator
    {
        /// <summary>조명이 가장 낮을 때의 높이 (도. 해가 지평선에 있을 때. 그림자가 키의 1.7배쯤)</summary>
        const float LampLowest = 30f;

        /// <summary>해·달이 1도 오를 때 조명이 오르는 각도 (가장 높은 55도에서 해·달과 같아짐)</summary>
        const float LampRise = 25f / 55f;

        /// <summary>햇빛이 켜지기 시작하는 해 높이와 다 켜지는 해 높이 (도)</summary>
        const float SunRising = -1f, SunRisen = 13f;

        /// <summary>낮 그림자가 햇빛을 가리는 비율</summary>
        const float DayShadow = 0.85f;

        /// <summary>맑은 낮 그늘에서 파란 기를 빼는 정도 (0~1)</summary>
        const float ShadePale = 0.55f;

        /// <summary>낮 그늘에서 아래를 보는 면의 밝기 (위를 보는 면 = 1)</summary>
        const float ShadeBelow = 0.715f;

        /// <summary>해 높이(도) → 낮 그늘의 빛 밝기 (화면 밝기를 곱한 값. 날씨가 달라도 같음)</summary>
        static readonly Vector2[] Shades = { new(-9f, 0.114f), new(-4f, 0.14f), new(0f, 0.24f), new(8f, 0.44f), new(14f, 0.5f) };

        #region Clear - 하늘이 갠 정도 (비나 안개가 다 끼면 0)
        /// <param name="look">날씨가 든 하늘</param>
        public static float Clear(in SkySpec look) => (1f - look.Rain) * (1f - look.Fog);
        #endregion

        #region AddLamp - 땅을 비추는 조명을 셈함: 해·달과 같은 쪽에서 오되 30도 아래로 안 내려감. 햇빛은 해가 지평선에 걸릴 때 켜져 서서히 세짐. 달빛은 높은 데서 오는 만큼 줄여서, 땅이 받는 빛의 양이 달이 바로 비출 때와 같음
        /// <param name="look">해·달빛까지 셈한 하늘 (조명을 채움)</param>
        /// <param name="isSun">해가 비추는지 (아니면 달)</param>
        static void AddLamp(ref SkySpec look, bool isSun)
        {
            // 비추는 해나 달의 높이 (도), 조명의 높이 (라디안)
            float height = isSun ? look.SunHeight : -look.SunHeight;
            float lamp = (LampLowest + Mathf.Max(height, 0f) * LampRise) * Mathf.Deg2Rad;
            look.LampFrom = Flat(look.LightFrom) * Mathf.Cos(lamp) + Vector3.up * Mathf.Sin(lamp);
            look.LampLight = isSun
                ? Through(EyeHeight, look.LightFrom.y) * (look.Scatter / Mathf.PI * Smooth(SunRising, SunRisen, look.SunHeight))
                : look.Light * (Mathf.Max(look.LightFrom.y, 0f) / look.LampFrom.y);
            look.Shadow = Mathf.Lerp(1f, DayShadow, Smooth(-2f, 6f, look.SunHeight));
        }
        #endregion

        #region AddShade - 낮의 그늘을 밝힘: 맑으면 하늘빛에서 파란 기를 뺀 색, 흐리면 회색으로, 밝기는 해 높이마다 정한 값. 비가 오면 햇빛이 거의 안 들어, 맑은 날 그림자 속으로 새던 햇빛 몫까지 더해 땅이 그 그늘만큼 밝음. 밤은 그대로
        /// <param name="look">주변광까지 셈한 하늘 (주변광을 고침)</param>
        static void AddShade(ref SkySpec look)
        {
            // 그늘의 색 (밝기 1)
            Color clear = Pale(look.Sky, ShadePale);
            Color tint = Color.Lerp(clear / Luminance(clear), Overcast / Luminance(Overcast), Dull(look));
            // 맑은 날 그늘에 새는 햇빛에서 지금 드는 햇빛을 빼고 모자란 몫
            float leak = (1f - look.Shadow) / Mathf.Lerp(1f, RainExposure, look.Rain);
            float missing = Mathf.Max(leak - look.Direct, 0f) * Luminance(look.LampLight) * look.LampFrom.y;
            Color shade = tint * (Along(Shades, look.SunHeight) + missing);
            look.Above = Color.Lerp(look.Above, shade, 1f - look.Night);
            look.Below = Color.Lerp(look.Below, shade * ShadeBelow, 1f - look.Night);
        }
        #endregion
    }
}
