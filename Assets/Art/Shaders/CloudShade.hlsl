// 구름 그늘: 그 자리에 드는 햇빛의 비율. 직접 만든 셰이더가 URP의 Lit과 같은 무늬(SkyController가 조명에 붙인 것)를 읽게 함 (URP의 Lighting.hlsl 다음에 넣음. 꼭짓점에서도 됨. 무늬가 없으면 1)
#ifndef MAGE_CLOUD_SHADE_INCLUDED
#define MAGE_CLOUD_SHADE_INCLUDED

float CloudShade(float3 position)
{
    float2 uv = mul(_MainLightWorldToLight, float4(position, 1.0)).xy * 0.5 + 0.5;
    return SAMPLE_TEXTURE2D_LOD(_MainLightCookieTexture, sampler_LinearClamp, uv, 0).r;
}

#endif
