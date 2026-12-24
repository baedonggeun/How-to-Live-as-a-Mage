// 스스로 빛나는 것 (횃불과 모닥불의 불꽃, 빛버섯, 차원문, 주문, 공격 예고): 빛을 안 받고 정한 색 그대로 보임. 밤의 어둠에는 안 묻혀 멀리서도 보이고, 안개에만 묻힘. 화면 마무리(SkyScreen) 뒤에 그려서 색이 안 바뀜 (그래서 안 비치는 것도 재질의 그리는 차례를 2501로 둠)
Shader "Mage/Glow"
{
    Properties
    {
        [MainColor] _BaseColor("색", Color) = (1, 1, 1, 1)
        _Bright("밝기 배율 (넘친 만큼 둘레로 번짐)", Range(1, 8)) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("섞기: 이 색", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("섞기: 뒤의 색", Float) = 0
        [Enum(Off, 0, On, 1)] _ZWrite("깊이 쓰기", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Glow"
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Sky.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Bright;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float4 color = float4(_BaseColor.rgb * _Bright, _BaseColor.a);
                UNITY_BRANCH
                if (_SkyOn > 0.0)
                {
                    float3 direction = input.positionWS - _WorldSpaceCameraPos;
                    float distance = length(direction);
                    direction /= distance;
                    color.rgb = SkyFogToned(color.rgb, SkyFog(direction, distance, 0.0));
                }
                return color;
            }
            ENDHLSL
        }
    }
}
