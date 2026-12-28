// 섬 지형의 칠하기 (Ground, GroundAdd, GroundBase가 같이 씀): 바닥 네 가지를 무늬 높이에 따라 섞고, 가파른 데는 옆에서 붙인 바위로 바꾸고, 넓은 얼룩과 바닷물에 젖은 띠를 입힘. 꼭짓점과 지형 값은 URP 지형 셰이더 것을 그대로 씀.
// 바닥이 다섯 가지 넘는 장은 두 번 나눠 그려 더함 (Ground = 앞 네 가지 + 바위, GroundAdd = 나머지). 300m 밖은 유니티가 뭉쳐 둔 그림 한 장으로 그림 (GroundBase)
#ifndef MAGE_GROUND_INCLUDED
#define MAGE_GROUND_INCLUDED

#define _METALLICSPECGLOSSMAP 1
#define _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A 1
#define _NORMALMAP 1
#define _TERRAIN_INSTANCED_PERPIXEL_NORMAL 1
#include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
#include "Land.hlsl"

// 땅의 방향 (무늬 결을 입히기 전)
float3 GroundNormal(Varyings input)
{
    #if defined(ENABLE_TERRAIN_PERPIXEL_NORMAL)
        float2 at = (input.uvMainAndLM.xy / _TerrainHeightmapRecipSize.zw + 0.5) * _TerrainHeightmapRecipSize.xy;
        return normalize(SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, at).rgb * 2.0 - 1.0);
    #else
        return normalize(input.normal.xyz);
    #endif
}

#ifndef TERRAIN_SPLAT_BASEPASS
// 결이 안 보일 만큼 먼 거리 (m)
#define BUMP_REACH 130.0

// 바닥 네 가지를 섞음: 무늬가 높은 쪽이 이겨서 경계가 풀포기·돌 모양으로 갈라짐. 칠이 없는 바닥의 그림은 안 읽음. share = 이 네 가지가 차지하는 몫
half4 GroundMix(Varyings input, out half share, out half smoothness, out half3 bend)
{
    float2 at = (input.uvMainAndLM.xy * (_Control_TexelSize.zw - 1.0) + 0.5) * _Control_TexelSize.xy;
    half4 control = SAMPLE_TEXTURE2D(_Control, sampler_Control, at);
    share = dot(control, 1.0);
    #ifdef TERRAIN_SPLAT_ADDPASS
        clip(share - 0.005);
    #endif
    float4 dx01 = ddx(input.uvSplat01);
    float4 dy01 = ddy(input.uvSplat01);
    float4 dx23 = ddx(input.uvSplat23);
    float4 dy23 = ddy(input.uvSplat23);
    half4 a = 0.0;
    half4 b = 0.0;
    half4 c = 0.0;
    half4 d = 0.0;
    [branch] if (control.r > 0.004) a = SAMPLE_TEXTURE2D_GRAD(_Splat0, sampler_Splat0, input.uvSplat01.xy, dx01.xy, dy01.xy);
    [branch] if (control.g > 0.004) b = SAMPLE_TEXTURE2D_GRAD(_Splat1, sampler_Splat0, input.uvSplat01.zw, dx01.zw, dy01.zw);
    [branch] if (control.b > 0.004) c = SAMPLE_TEXTURE2D_GRAD(_Splat2, sampler_Splat0, input.uvSplat23.xy, dx23.xy, dy23.xy);
    [branch] if (control.a > 0.004) d = SAMPLE_TEXTURE2D_GRAD(_Splat3, sampler_Splat0, input.uvSplat23.zw, dx23.zw, dy23.zw);
    half4 high = control * (0.25 + half4(a.a, b.a, c.a, d.a));
    half top = max(max(high.r, high.g), max(high.b, high.a));
    half4 part = max(high - top + 0.12, 0.0) * control + control * 1e-3;
    part /= dot(part, 1.0) + 1e-5;
    bend = half3(0.0, 0.0, 0.01);
    float near = saturate(4.0 - 4.0 * distance(input.positionWS, _WorldSpaceCameraPos) / BUMP_REACH);
    half4 bumpy = part * (part > 0.02) * near;
    [branch] if (bumpy.r > 0.0) bend += bumpy.r * UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_Normal0, sampler_Normal0, input.uvSplat01.xy, dx01.xy, dy01.xy));
    [branch] if (bumpy.g > 0.0) bend += bumpy.g * UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_Normal1, sampler_Normal0, input.uvSplat01.zw, dx01.zw, dy01.zw));
    [branch] if (bumpy.b > 0.0) bend += bumpy.b * UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_Normal2, sampler_Normal0, input.uvSplat23.xy, dx23.xy, dy23.xy));
    [branch] if (bumpy.a > 0.0) bend += bumpy.a * UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_Normal3, sampler_Normal0, input.uvSplat23.zw, dx23.zw, dy23.zw));
    bend = normalize(bend + half3(0.0, 0.0, 1.0 - near));
    smoothness = dot(part, half4(_Smoothness0, _Smoothness1, _Smoothness2, _Smoothness3));
    return a * part.r + b * part.g + c * part.b + d * part.a;
}
#endif

void GroundFragment(Varyings input, out half4 outColor : SV_Target0)
{
    float3 position = input.positionWS;
    float3 slope = GroundNormal(input);
    float2 patches = LandPatches(position.xz);
    half share = 1.0;
    half smoothness = 0.0;
    half3 bend = half3(0.0, 0.0, 1.0);
    #ifdef TERRAIN_SPLAT_BASEPASS
        half4 ground = half4(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uvMainAndLM.xy).rgb, 0.5);
    #else
        half4 ground = GroundMix(input, share, smoothness, bend);
    #endif

    // 달궈진 땅의 갈라진 틈은 스스로 빛남 (다른 바닥에는 이만큼 붉은 데가 없음)
    half3 glow = ground.rgb * smoothstep(0.42, 0.7, ground.r - ground.b) * 2.2;
    half3 albedo = LandTint(ground.rgb, patches);
    half occlusion = lerp(0.6, 1.0, ground.a);

    // 바닷가의 젖은 띠
    half wet = smoothstep(1.0, 0.25, position.y + (patches.y - 0.5) * 0.9);
    albedo *= lerp(1.0, 0.55, wet);
    smoothness = lerp(smoothness, 0.6, wet);

    InputData data;
    InitializeInputData(input, bend, data);

    // 가파른 데는 바위. 바닥 무늬가 낮은 데부터 드러남
    float cliff = saturate((smoothstep(0.86, 0.62, slope.y + (patches.y - 0.5) * 0.12) * 1.6 - ground.a * 0.6));
    #ifdef TERRAIN_SPLAT_ADDPASS
        half alpha = share * (1.0 - cliff);
    #else
        half alpha = share * (1.0 - cliff) + cliff;
        float3 dx = ddx(position);
        float3 dy = ddy(position);
        [branch]
        if (cliff > 0.0)
        {
            float3 rockNormal = slope;
            half4 rock = LandRock(position, dx, dy, patches, rockNormal);
            half part = cliff / alpha;
            albedo = lerp(albedo, rock.rgb, part);
            glow *= 1.0 - part;
            occlusion = lerp(occlusion, lerp(0.5, 1.0, rock.a), part);
            smoothness = lerp(smoothness, 0.12, part);
            data.normalWS = normalize(lerp(data.normalWS, rockNormal, part));
        }
    #endif

    // 차원문 둘레의 변이한 지역. 틈 = 바닥 무늬의 낮은 데
    LandMutate(position, patches, smoothstep(0.5, 0.2, ground.a), albedo, smoothness, glow);

    InitializeBakedGIData(input, data);
    half4 color = UniversalFragmentPBR(data, albedo, 0.0, half3(0.0, 0.0, 0.0), smoothness, occlusion, glow, 1.0);
    outColor = half4(color.rgb * alpha, 1.0);
}

#endif
