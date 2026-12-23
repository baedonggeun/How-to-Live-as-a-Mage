// 횃불 불꽃 둘레로 번지는 빛: 늘 카메라를 보는 사각형에, 가운데가 밝고 둘레로 옅어지는 빛을 더함. 화면 마무리(SkyScreen) 뒤에 그려서 화면 밝기 곡선을 여기서 먹임. 안개에만 묻히고, 땅속에서는 안 그림
Shader "Mage/Halo"
{
    Properties
    {
        [MainColor] _BaseColor("빛의 색", Color) = (1, 0.683, 0.351, 1)
        _Core("가운데 밝은 빛의 반지름 (m)", Range(0.01, 1)) = 0.09
        _Spread("둘레로 번지며 옅어지는 거리 (m)", Range(0.01, 2)) = 0.35
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Halo"
            Blend One OneMinusSrcColor
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Sky.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Core;
                float _Spread;
            CBUFFER_END

            // 불꽃에 안 가리게 카메라 쪽으로 당기는 거리 (m)
            #define HALO_PULL 0.15

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                // xy = 가운데에서 떨어진 거리 (m), z = 사각형 끝까지의 거리, w = 안개에 안 묻히고 남는 비율
                float4 place : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float size = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float2 offset = input.positionOS.xy * size;
                float3 center = TransformWorldToView(TransformObjectToWorld(float3(0.0, 0.0, 0.0)));
                float distance = length(center);
                float3 toward = center / max(distance, 1e-3);
                output.positionCS = TransformWViewToHClip(center - toward * min(HALO_PULL, distance * 0.5) + float3(offset, 0.0));
                output.place = float4(offset, size * 0.5, SkyLeft(mul((float3x3)UNITY_MATRIX_I_V, toward), distance, 0.0));
                // 바깥 하늘이 꺼졌으면 (땅속) 한 점으로 모아 안 그림
                if (_SkyOn <= 0.0) output.positionCS = float4(0.0, 0.0, 0.0, 1.0);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float r = length(input.place.xy);
                float core = r / _Core;
                // 가운데 밝은 빛과 둘레의 옅은 빛. 사각형 끝에서는 0
                float glow = exp(-core * core) * 2.2 + exp(-r / _Spread) * 0.035;
                float edge = saturate(1.0 - r / input.place.z);
                return float4(SkyTone(_BaseColor.rgb * (glow * edge * _SkySun.w)) * input.place.w, 1.0);
            }
            ENDHLSL
        }
    }
}
