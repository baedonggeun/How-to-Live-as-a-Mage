// 하늘 덮개: 씬의 기본 하늘 위에 지평선 색 → 위쪽 색을 겹쳐 그림 (저녁·밤·새벽·흐린 날·안개 낀 날. SkyController가 색과 덮는 정도를 넣음)
Shader "Mage/SkyCover"
{
    Properties
    {
        _Top("위쪽 색", Color) = (0, 0, 0, 1)
        _Horizon("지평선 색", Color) = (0, 0, 0, 1)
        _Cover("덮는 정도", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-499" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "SkyCover"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // 지평선에서 위쪽 색으로 넘어가는 빠르기 (높이 30도쯤에서 거의 위쪽 색)
            #define RISE 4.0

            CBUFFER_START(UnityPerMaterial)
                half4 _Top;
                half4 _Horizon;
                half _Cover;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            // 구 꼭짓점을 카메라 둘레의 방향으로만 써서 늘 카메라가 가운데고, 깊이는 가장 먼 곳이라 물건이 없는 하늘에만 그려짐
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.direction = input.positionOS;
                output.positionCS = TransformWorldToHClip(GetCameraPositionWS() + normalize(input.positionOS));
                output.positionCS.z = UNITY_RAW_FAR_CLIP_VALUE * output.positionCS.w;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 지평선 0 ~ 머리 위 1
                half height = saturate(normalize(input.direction).y);
                return half4(lerp(_Horizon.rgb, _Top.rgb, 1.0h - exp(-height * RISE)), _Cover);
            }
            ENDHLSL
        }
    }
}
