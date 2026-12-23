#ifndef VOLUMETRIC_FOG_LIMIT_INCLUDED
#define VOLUMETRIC_FOG_LIMIT_INCLUDED

// How to Live as a Mage에서 더한 파일: 해를 바라볼 때 빛줄기가 앞을 하얗게 덮지 않게 밝기에 한계를 둠.
// 화면에 합치기 직전에만 쓰고, 값은 게임(SkyController)이 전역으로 넣음. 안 넣으면 원본과 똑같이 그림

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

// x = 물체 앞의 한계 (0 = 한계 없음), y = 하늘 앞의 한계, z = 한계를 안 따르는 비율 (1 = 한계 없음)
float4 _VolumetricFogLimit;

// 빛줄기가 밝을수록 더 눌러 한계에 천천히 다가가게 함
float3 LimitVolumetricFog(float3 light, float2 uv)
{
    UNITY_BRANCH
    if (_VolumetricFogLimit.x > 0.0)
    {
        float limit = _VolumetricFogLimit.x;
        UNITY_BRANCH
        if (SampleSceneDepth(uv) == UNITY_RAW_FAR_CLIP_VALUE)
        {
            // 하늘은 지평선에서 위로 갈수록 하늘 앞의 한계로 바뀜 (지평선에서 먼 물체와 밝기가 이어지게)
            float3 direction = normalize(ComputeWorldSpacePosition(uv, UNITY_RAW_FAR_CLIP_VALUE, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos);
            limit = lerp(limit, _VolumetricFogLimit.y, smoothstep(0.015, 0.1, direction.y));
        }
        light *= lerp(limit / (limit + dot(light, float3(0.3, 0.55, 0.15))), 1.0, _VolumetricFogLimit.z);
    }
    return light;
}

#endif
