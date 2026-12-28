// 섬의 땅을 그리는 셰이더들(Ground, Rock, Grass)이 같이 쓰는 식: 넓은 얼룩, 옆에서 붙이는 바위 무늬
#ifndef MAGE_LAND_INCLUDED
#define MAGE_LAND_INCLUDED

// 무늬 (빨강·초록 = 물결 기울기, 파랑 = 거품, 투명도 = 얼룩)
TEXTURE2D(_NoiseTex);
SAMPLER(sampler_NoiseTex);
// 바위 색(rgb)·높이(a)와 결
TEXTURE2D(_RockTex);
SAMPLER(sampler_RockTex);
TEXTURE2D(_RockNormal);
// 바위 무늬 한 장이 덮는 너비 (m)
float _RockSize;
// xy = 화산 가운데 (동쪽, 북쪽), z = 바위가 검은 데까지의 거리, w = 다 옅어지는 거리 (m)
float4 _Volcano;

// 자리마다의 넓은 얼룩 (0~1): x = 230m, y = 43m마다 되풀이
float2 LandPatches(float2 p)
{
    return float2(SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p / 230.0).a, SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p.yx / 43.0 + 0.37).a);
}

// 넓은 얼룩 (점마다 셈하는 데서)
float2 LandPatchesAt(float2 p)
{
    return float2(SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, p / 230.0, 0).a, SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, p.yx / 43.0 + 0.37, 0).a);
}

// 넓은 얼룩을 입힌 땅색: 밝고 어두운 데가 섞이고, 풀밭은 군데군데 누렇게 마름
float3 LandTint(float3 albedo, float2 patches)
{
    float both = patches.x * 0.55 + patches.y * 0.45;
    float green = saturate((albedo.g - max(albedo.r, albedo.b)) * 14.0);
    albedo *= lerp(0.74, 1.22, both);
    return lerp(albedo, albedo * float3(1.4, 1.06, 0.92), smoothstep(0.45, 0.85, both) * green * 0.8);
}

// 화산 둘레인 정도 (1 = 검은 바위와 재, 0 = 화산 밖)
float LandBurnt(float2 p)
{
    return 1.0 - smoothstep(_Volcano.z, _Volcano.w, distance(p, _Volcano.xy));
}

// 차원문 둘레의 변이한 지역 (PortalService.MutatedArea.cs가 알림). xy = 문의 x·z, z = 크기 (m, 없으면 0), w = 모양이 몇째 장인지 (0부터 셋씩 수정 동굴, 화산, 하늘섬, 가라앉은 신전)
float4 _MutatedAreas[4];
// 문을 가운데로 칸마다 문에서 땅 표면을 따라 잰 거리 ('섬 만들기' 창이 잼, 칸은 MutatedAreaCalculator)
TEXTURE2D_ARRAY(_MutatedAreaShapes);
// x = 모양 한 장의 너비 (m), y = 적힌 값 1이 몇 m인지
float4 _MutatedAreaScale;

// 그 자리가 든 변이한 지역의 짙기 0~1과 겉모습. 가장자리는 얼룩을 따라 들쭉날쭉
float LandMutation(float2 p, float2 patches, out int look)
{
    float deep = 0.0;
    look = 0;
    float ragged = (patches.y - 0.5) * 16.0;
    for (int i = 0; i < 4; i++)
    {
        float4 area = _MutatedAreas[i];
        float2 away = p - area.xy;
        // 땅을 따라간 거리는 곧은 거리보다 짧을 수 없어서, 곧은 거리로도 밖이면 모양을 안 읽음
        [branch]
        if (area.z > 0.0 && length(away) < area.z + ragged)
        {
            float walk = SAMPLE_TEXTURE2D_ARRAY_LOD(_MutatedAreaShapes, sampler_LinearClamp, away / _MutatedAreaScale.x + 0.5, area.w, 0).r * _MutatedAreaScale.y;
            float here = saturate((area.z + ragged - walk) / 9.0);
            if (here > deep)
            {
                deep = here;
                look = (int)((uint)(area.w + 0.5) / 3);
            }
        }
    }
    return deep;
}

// 변이한 지역의 바닥. 수정 동굴 = 푸르스름한 수정 가루, 화산 = 그을린 땅과 틈의 붉은 빛, 하늘섬 = 옅은 금빛 먼지, 가라앉은 신전 = 젖은 검푸른 이끼. crack = 바닥 무늬의 낮은 틈 0~1
// 바다는 안 물듦: 바닥이 물낯에서 1m 아래부터 옅어져 3m면 없음 (늪의 못은 0.7m보다 얕아서 다 물듦)
void LandMutate(float3 position, float2 patches, float crack, inout float3 albedo, inout float smoothness, inout float3 glow)
{
    int look;
    float deep = LandMutation(position.xz, patches, look) * saturate((position.y + 3.0) * 0.5);
    float gray = dot(albedo, float3(0.3, 0.59, 0.11));
    // 틈이 난 데를 넓은 얼룩으로 한 번 더 걸러, 바닥 무늬가 되풀이되어 보이지 않게
    [branch]
    if (deep > 0.0) crack *= smoothstep(0.42, 0.68, LandPatchesAt(position.xz * 3.7).x);
    float3 color = gray * float3(0.34, 0.5, 0.44);
    float wet = 0.7;
    float3 light = 0.0;
    if (look == 0)
    {
        color = lerp(gray * float3(0.9, 1.0, 1.25), float3(0.34, 0.42, 0.62), 0.35);
        wet = 0.45;
        light = float3(0.16, 0.34, 0.8) * (0.05 + crack * 1.3);
    }
    else if (look == 1)
    {
        color = gray * float3(0.42, 0.34, 0.3);
        wet = 0.1;
        light = float3(1.0, 0.2, 0.03) * (crack * 1.8);
    }
    else if (look == 2)
    {
        color = lerp(gray * float3(1.1, 1.0, 0.78), float3(0.72, 0.62, 0.4), 0.4);
        wet = 0.15;
    }
    albedo = lerp(albedo, color, deep * 0.85);
    smoothness = lerp(smoothness, wet, deep * 0.8);
    glow += light * deep;
}

// 가파른 땅의 바위: 옆과 위에서 붙여 무늬가 안 늘어남. 돌려주는 것 = 색(rgb)과 높이(a), normal = 바위 결을 입힌 방향으로 바뀜
float4 LandRock(float3 position, float3 dx, float3 dy, float2 patches, inout float3 normal)
{
    float3 p = position / _RockSize;
    dx /= _RockSize;
    dy /= _RockSize;
    float3 side = normal * normal;
    side *= side;
    side /= side.x + side.y + side.z;
    float4 color = 0.0;
    float3 bend = 0.0;
    // 동서, 위아래, 남북에서 본 무늬 (거의 안 보이는 쪽은 건너뜀)
    [branch]
    if (side.x > 0.05)
    {
        color += side.x * SAMPLE_TEXTURE2D_GRAD(_RockTex, sampler_RockTex, p.zy, dx.zy, dy.zy);
        bend.zy += side.x * UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_RockNormal, sampler_RockTex, p.zy, dx.zy, dy.zy)).xy;
    }
    [branch]
    if (side.y > 0.05)
    {
        color += side.y * SAMPLE_TEXTURE2D_GRAD(_RockTex, sampler_RockTex, p.xz, dx.xz, dy.xz);
        bend.xz += side.y * UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_RockNormal, sampler_RockTex, p.xz, dx.xz, dy.xz)).xy;
    }
    [branch]
    if (side.z > 0.05)
    {
        color += side.z * SAMPLE_TEXTURE2D_GRAD(_RockTex, sampler_RockTex, p.xy, dx.xy, dy.xy);
        bend.xy += side.z * UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_RockNormal, sampler_RockTex, p.xy, dx.xy, dy.xy)).xy;
    }
    normal = normalize(normal + bend * 1.3);
    // 가로로 쌓인 지층, 화산 둘레는 검은 바위
    float layer = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, float2(position.y / 37.0 + patches.y * 0.2, patches.x * 0.3), 1).a;
    color.rgb *= lerp(0.62, 1.3, layer) * lerp(float3(1.0, 1.0, 1.0), float3(0.46, 0.42, 0.42), LandBurnt(position.xz));
    return color;
}

#endif
