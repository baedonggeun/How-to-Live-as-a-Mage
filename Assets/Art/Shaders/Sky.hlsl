// 하늘 셰이더들(Sky, SkyScreen, Glow, Halo, Water, Steam)이 같이 쓰는 값과 식. 값은 SkyController가 전역으로 넣고, 색과 빛에는 화면 밝기 배율이 이미 곱해져 있음
#ifndef MAGE_SKY_INCLUDED
#define MAGE_SKY_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// 지평선 하늘색을 나눈 칸 수 (SkyController.HorizonSteps와 같음)
#define SKY_HORIZON_STEPS 8

// 하늘색을 재는 가장 낮은 높이 (SkyCalculator.LowestView와 같음. 3도. 이보다 낮으면 해 진 뒤 자줏빛이 돌아서 이 높이의 색을 씀)
#define SKY_LOWEST_VIEW 0.05

// 바깥 하늘이 켜졌는지 (0 = 전초기지·땅속: 화면을 안 건드림)
float _SkyOn;
// xyz = 땅을 비추는 빛(해·달)이 있는 쪽, w = 공기가 흩뿌리는 빛의 세기
float4 _SkyLight;
// rgb = 해·달빛, w = 공기 중 먼지 배율
float4 _SkyLightColor;
// rgb = 하늘에서 내려오는 빛, w = 그 밝기
float4 _SkyAmbient;
// xyz = 해가 있는 쪽 (달은 반대편), w = 화면 밝기 배율
float4 _SkySun;
// rgb = 해·달이 없어도 남는 밤하늘 빛, w = 밤의 어둠이 거리에 따라 짙어지는 정도
float4 _SkyGlow;
// x = 비, y = 안개, z = 밤, w = 해를 볼 때 남기는 눈부심 (1 = 안 줄임)
float4 _SkyWeather;
// 지평선 하늘색 (빛이 있는 쪽부터 반대쪽까지 같은 각도로 나눔)
float4 _SkyHorizonColors[SKY_HORIZON_STEPS];

// 색의 밝기
float SkyLuminance(float3 color)
{
    return dot(color, float3(0.3, 0.55, 0.15));
}

// 하늘이 흐린 정도
float SkyDull()
{
    return max(_SkyWeather.x, _SkyWeather.y * 0.85);
}

// 흐린 하늘과 안개의 색
float3 SkyGrey()
{
    return _SkyAmbient.w * float3(0.93, 0.98, 1.06);
}

// 해 둘레 하늘이 하얗게 타지 않게 밝은 곳을 누름 (0.5부터 누르고 1.15를 안 넘음. 눈부심만큼은 그대로 둠)
float3 SkySoften(float3 color)
{
    float level = SkyLuminance(color);
    float soft = level > 0.5 ? (0.5 + 0.65 * (1.0 - exp((0.5 - level) / 0.65))) / level : 1.0;
    return color * lerp(soft, 1.0, _SkyWeather.w);
}

// 그 방향의 맑은 하늘색을 싸게 흉내 낸 것 (해 원반·구름 없이): 지평선 하늘색에서 위로 갈수록 하늘 전체의 빛으로
float3 SkyBehind(float3 direction)
{
    // 빛과 벌어진 각도 (땅 위에서)
    float facing = clamp(dot(normalize(_SkyLight.xz + 1e-5), normalize(direction.xz + 1e-5)), -1.0, 1.0);
    float place = acos(facing) * INV_PI * (SKY_HORIZON_STEPS - 1);
    int step = min((int)place, SKY_HORIZON_STEPS - 2);
    float3 color = lerp(_SkyHorizonColors[step].rgb, _SkyHorizonColors[step + 1].rgb, place - step);
    return SkySoften(lerp(_SkyAmbient.rgb, color, exp((SKY_LOWEST_VIEW - max(direction.y, SKY_LOWEST_VIEW)) * 6.25)));
}

// 먼 곳이 묻히는 색: 맑으면 그 뒤의 하늘색이고 밤이 될수록 어둠, 흐리면 회색
float3 SkyVeil(float3 direction)
{
    float3 color = lerp(SkyBehind(direction), _SkyGlow.rgb * 0.22, _SkyWeather.z);
    color = lerp(color, SkyGrey() * lerp(0.8, 1.0, _SkyWeather.y), SkyDull());
    return color * lerp(1.0, 0.45, _SkyWeather.z * _SkyWeather.y);
}

// 묻히지 않고 남는 비율: 맑은 날은 4km 밖 산도 반쯤 보이고, 비 오면 더, 안개 낀 날에 많이 묻힘 (안개는 위로 갈수록 옅음). darkness = 밤의 어둠이 짙어지는 정도 (스스로 빛나는 것은 0)
float SkyLeft(float3 direction, float distance, float darkness)
{
    float rise = 0.09 * direction.y;
    float foggy = abs(rise) > 2e-4 ? (1.0 - exp(-rise * distance)) / rise : distance;
    float clear = distance * 0.00022;
    float dark = distance * darkness;
    float rainy = distance * 0.0085;
    return exp(-(clear * clear + dark * dark + _SkyWeather.x * rainy * rainy + _SkyWeather.y * pow(max(foggy, 0.0) * 0.034, 1.6)));
}

// 화면 밝기 곡선 (SkyCalculator.Tone과 같은 식): 밝은 곳은 하얗게 잘리지 않고 천천히 하얘지고, 아주 어두운 곳은 새까맣게 뭉치지 않음
float3 SkyTone(float3 color)
{
    color = saturate(color * (2.51 * color + 0.03) / (color * (2.43 * color + 0.59) + 0.14));
    return SRGBToLinear(pow(color, 1.0 / 2.2));
}

// 어두우면 색이 옅고 푸르게 보임. lit = 횃불이 비추는 정도 (제 색)
float3 SkyNight(float3 color, float lit)
{
    return lerp(color, SkyLuminance(color) * float3(0.82, 0.95, 1.2), _SkyWeather.z * 0.3 * (1.0 - lit * 0.8));
}

// 자리마다 정해진 0~1 값
float SkyHash(float2 p)
{
    float3 q = frac(p.xyx * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

#endif
