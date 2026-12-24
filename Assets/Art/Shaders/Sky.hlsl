// 하늘 셰이더들(Sky, SkyScreen, Glow, Halo, Mote, Lava, Jelly, Water, Steam, NightSilhouette)이 같이 쓰는 값과 식 (URP의 Core.hlsl 다음에 넣음). 값은 SkyController가 전역으로 넣고, 색과 빛에는 화면 밝기 배율이 이미 곱해져 있음
#ifndef MAGE_SKY_INCLUDED
#define MAGE_SKY_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// 지평선 하늘색을 나눈 칸 수 (SkyController.HorizonSteps와 같음)
#define SKY_HORIZON_STEPS 8

// 하늘색을 재는 가장 낮은 높이 (SkyCalculator.LowestView와 같음. 3도. 이보다 낮으면 해 진 뒤 자줏빛이 돌아서 이 높이의 색을 씀)
#define SKY_LOWEST_VIEW 0.05

// 먼 곳 안개가 가장 짙을 때 덮는 비율 (SkyCalculator.HazeMost와 같음)
#define SKY_HAZE_MOST 0.82

// 먼 곳 안개가 옅어지기 시작하는 높이 (m. 섬 땅의 가운데 값)와, 거기서 3분의 1쯤으로 옅어질 때까지 더 오르는 높이 (m)
#define SKY_HAZE_LOW 100.0
#define SKY_HAZE_RISE 200.0

// 낮은 안개를 재는 가장 먼 거리 (m)와 그 사이를 나눈 칸 수
#define SKY_MIST_REACH 1000.0
#define SKY_MIST_STEPS 8

// 낮은 안개가 땅 바로 위에서 1m마다 짙어지는 정도, 높이 1m마다 옅어지는 정도 (0.55 = 40%쯤)
#define SKY_MIST_DENSITY 0.019
#define SKY_MIST_FADE 0.55

// 한 번에 비추는 밤 불빛 최대 수 (SkyController.MaxNightLights와 같음)
#define SKY_NIGHT_LIGHTS 8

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
// xyz = 땅을 비추는 조명이 있는 쪽 (해·달보다 높음), w = 먼 곳 안개가 가장 짙을 때 덮는 비율
float4 _SkyLamp;
// rgb = 낮은 안개가 어느 쪽에서나 내는 빛 (여기에 그쪽 하늘색이 더해짐), w = 낮은 안개가 가장 짙을 때 덮는 비율
float4 _SkyMist;
// rgb = 낮은 안개가 조명 쪽에서 더 내는 빛
float4 _SkyMistGlow;
// 땅 높이 지도 (m)와 그 자리 (xy = 남서쪽 구석, zw = 1 / 너비)
TEXTURE2D(_SkyGround);
float4 _SkyGroundPlace;
// 색 보정: 어두운 데에 곱하는 색과 색의 짙기, 밝은 데에 곱하는 색과 또렷함
float4 _SkyGradeLow;
float4 _SkyGradeHigh;
// 눈에서 가까운 밤 불빛(모닥불, 빛버섯) 수
int _SkyNightLightCount;
// xyz = 불빛 자리, w = 그 둘레가 제 색으로 보이는 거리 (m)
float4 _SkyNightLights[SKY_NIGHT_LIGHTS];
// 불빛이 켜진 정도 (0~1. 꺼지거나 멀어지면 서서히 0)
float _SkyNightLightPowers[SKY_NIGHT_LIGHTS];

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

// 묻히지 않고 남는 비율: 맑은 밤은 4km 밖도 반쯤 남고, 비 오면 더, 안개 낀 날에 많이 묻힘 (안개는 위로 갈수록 옅음). 맑은 낮에는 먼 곳 안개(SkyFar)가 대신함 (둘이 겹치면 먼 산이 다 사라짐). darkness = 밤의 어둠이 짙어지는 정도 (스스로 빛나는 것은 0)
float SkyLeft(float3 direction, float distance, float darkness)
{
    float rise = 0.09 * direction.y;
    float foggy = abs(rise) > 2e-4 ? (1.0 - exp(-rise * distance)) / rise : distance;
    float clear = distance * 0.00022 * saturate(1.0 - _SkyLamp.w / SKY_HAZE_MOST);
    float dark = distance * darkness;
    float rainy = distance * 0.0085;
    return exp(-(clear * clear + dark * dark + _SkyWeather.x * rainy * rainy + _SkyWeather.y * pow(max(foggy, 0.0) * 0.034, 1.6)));
}

// 자리마다 정해진 0~1 값
float SkyHash(float2 p)
{
    float3 q = frac(p.xyx * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

// 매끄러운 얼룩 (0~1, 한 칸 = 1)
float SkyNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(SkyHash(cell), SkyHash(cell + float2(1, 0)), f.x), lerp(SkyHash(cell + float2(0, 1)), SkyHash(cell + float2(1, 1)), f.x), f.y);
}

// 눈에서 그 높이까지 지나는 먼 곳 안개의 짙기 (낮은 땅에서는 1). 높은 데일수록 공기가 맑아서, 산과 화산 김은 멀어도 또렷하고 산꼭대기에서는 섬이 넓게 보임
float SkyHazeThick(float height)
{
    float2 rise = max(float2(_WorldSpaceCameraPos.y, height) - SKY_HAZE_LOW, 0.0) / SKY_HAZE_RISE;
    float2 thin = exp(-rise);
    float change = rise.y - rise.x;
    return abs(change) > 0.01 ? (thin.x - thin.y) / change : thin.x;
}

// 먼 곳이 묻힌 결과 (보일 색 = 원래 색 × a + rgb): 먼 곳 안개로 뒤의 하늘색에 잠기고 (조명 쪽이 아니면 조금 푸르게. 낮은 땅에서 100m 13%, 400m 35%, 800m 52%, 2km 73%), 그 위에 날씨와 밤의 어둠. darkness는 SkyLeft와 같음
float4 SkyFar(float3 direction, float distance, float darkness)
{
    float3 veil = SkyVeil(direction);
    float left = SkyLeft(direction, distance, darkness);
    float haze = _SkyLamp.w * (1.0 - exp(-pow(max(distance * 0.001266 * SkyHazeThick(_WorldSpaceCameraPos.y + direction.y * distance), 0.0), 0.85)));
    float3 color = veil * lerp(float3(0.9, 0.97, 1.08), 1.0, saturate(dot(direction, _SkyLamp.xyz)));
    return float4(color * (haze * left) + veil * (1.0 - left), (1.0 - haze) * left);
}

// 그 자리가 바로 아래 땅에서 떨어진 높이를 낮은 안개가 옅어지는 몫으로 잰 것 (짙기 = exp(-이 값))
float SkyMistRise(float3 position)
{
    float ground = SAMPLE_TEXTURE2D_LOD(_SkyGround, sampler_LinearClamp, (position.xz - _SkyGroundPlace.xy) * _SkyGroundPlace.zw, 0).r;
    return SKY_MIST_FADE * max(position.y - ground, 0.0);
}

// 눈에서 그 거리까지 지나는 낮은 안개 (m로 잰 두께 × 짙기): 가까울수록 촘촘한 칸으로 나누고, 한 칸 안에서는 땅에서의 높이가 고르게 바뀐다고 보고 더함
float SkyMistDepth(float3 direction, float distance)
{
    float reach = min(distance, SKY_MIST_REACH);
    float before = SkyMistRise(_WorldSpaceCameraPos);
    float thick = exp(-before);
    float passed = 0.0;
    float sum = 0.0;
    [unroll]
    for (int i = 1; i <= SKY_MIST_STEPS; i++)
    {
        float u = i / (float)SKY_MIST_STEPS;
        float next = reach * u * u;
        float now = SkyMistRise(_WorldSpaceCameraPos + direction * next);
        float thin = exp(-now);
        float change = now - before;
        sum += (next - passed) * (abs(change) > 0.01 ? (thick - thin) / change : thick);
        before = now;
        thick = thin;
        passed = next;
    }
    return sum * SKY_MIST_DENSITY;
}

// 거기에 낮은 안개를 더한 결과. 하늘은 fog = (0, 0, 0, 1)로 부름
float4 SkyMisted(float4 fog, float3 direction, float distance)
{
    UNITY_BRANCH
    if (_SkyMist.w > 0.0)
    {
        // 20m쯤 되는 얼룩이 천천히 흘러 짙은 데와 옅은 데가 생김
        float patches = 0.35 + 1.3 * SkyNoise((_WorldSpaceCameraPos.xz + direction.xz * (min(distance, 60.0) * 0.6)) * 0.05 + _Time.y * 0.04);
        float amount = _SkyMist.w * (1.0 - exp(-SkyMistDepth(direction, distance) * patches));
        float3 color = SkyBehind(direction) * (0.55 * (1.0 - 0.4 * _SkyWeather.z)) + _SkyMist.rgb + _SkyMistGlow.rgb * pow(saturate(dot(direction, _SkyLamp.xyz)), 6.0);
        fog = float4(fog.rgb * (1.0 - amount) + color * amount, fog.a * (1.0 - amount));
    }
    return fog;
}

// 밤 불빛이 그 자리를 비추는 정도 (0 = 안 닿음, 1 = 제 색). 정한 거리에서 절반이고 앞뒤로 서서히 바뀜
float SkyLit(float3 position)
{
    float lit = 0.0;
    for (int i = 0; i < _SkyNightLightCount; i++)
    {
        float4 lamp = _SkyNightLights[i];
        lit = max(lit, _SkyNightLightPowers[i] * smoothstep(lamp.w * 1.3, lamp.w * 0.7, distance(position, lamp.xyz)));
    }
    return lit;
}

// 눈에서 그 자리까지 끼는 것을 다 더한 결과 (보일 색 = 원래 색 × a + rgb). 밤 불빛이 닿는 데는 멀어도 밤의 어둠에 안 묻힘. darkness는 SkyLeft와 같음
float4 SkyFog(float3 direction, float distance, float darkness)
{
    float4 fog = SkyFar(direction, distance, darkness);
    UNITY_BRANCH
    if (darkness > 0.0 && _SkyNightLightCount > 0)
        fog = lerp(fog, SkyFar(direction, distance, 0.0), SkyLit(_WorldSpaceCameraPos + direction * distance));
    return SkyMisted(fog, direction, distance);
}

// 화면 밝기 곡선 (SkyCalculator.Tone과 같은 식): 밝은 곳은 하얗게 잘리지 않고 천천히 하얘지고, 아주 어두운 곳은 새까맣게 뭉치지 않음. 이어서 때마다의 색 보정: 어두운 데와 밝은 데를 다른 색으로 물들이고, 색을 짙게, 밝고 어두움을 또렷하게
float3 SkyTone(float3 color)
{
    color = saturate(color * (2.51 * color + 0.03) / (color * (2.43 * color + 0.59) + 0.14));
    color = pow(color, 1.0 / 2.2);
    color *= lerp(_SkyGradeLow.rgb, _SkyGradeHigh.rgb, smoothstep(0.05, 0.8, SkyLuminance(color)));
    color = saturate(lerp(SkyLuminance(color), color, _SkyGradeLow.w));
    color = lerp(color, color * color * (3.0 - 2.0 * color), _SkyGradeHigh.w);
    return SRGBToLinear(color);
}

// 밝기 곡선 위로 넘치는 빛: 해와 불처럼 아주 밝은 것만 1을 넘게 남김. 화면에는 1까지만 보이고, 카메라 후처리의 빛 번짐이 넘친 만큼만 번지게 함 (하늘, 구름, 눈밭, 종이는 안 넘침)
float3 SkyOver(float3 color)
{
    return min(color, 30.0) * smoothstep(2.5, 5.0, SkyLuminance(color));
}

// 밝기 곡선을 이미 먹인 색을 안개에 묻음 (스스로 빛나는 것: 정한 색 그대로 보이고 안개에만 묻힘)
float3 SkyFogToned(float3 color, float4 fog)
{
    return color * fog.a + SkyTone(fog.rgb / max(1.0 - fog.a, 1e-4)) * (1.0 - fog.a);
}

// 어두우면 색이 옅고 푸르게 보임. lit = 횃불이 비추는 정도 (제 색)
float3 SkyNight(float3 color, float lit)
{
    return lerp(color, SkyLuminance(color) * float3(0.82, 0.95, 1.2), _SkyWeather.z * 0.3 * (1.0 - lit * 0.8));
}

#endif
