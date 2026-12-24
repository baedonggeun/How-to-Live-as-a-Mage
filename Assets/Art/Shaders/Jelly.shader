// 비치는 몸 (슬라임): 앞뒤 면을 다 그려서 밖에서는 몸속이, 몸속에서는 바깥이 그 색으로 물들어 보임. 해·달·하늘빛과 횃불 빛과 구름 그늘을 받음. 화면 마무리(SkyScreen) 뒤에 그려지니 먼 곳의 안개, 밤의 어둠, 화면 밝기 곡선을 같은 식으로 여기서 넣음
Shader "Mage/Jelly"
{
    Properties
    {
        [MainColor] _BaseColor("색", Color) = (0.4, 0.8, 0.5, 1)
        _Thickness("한 겹이 가리는 정도", Range(0, 1)) = 0.4
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Jelly"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Sky.hlsl"
            #include "CloudShade.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Thickness;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            // 빛이 몸을 뚫고 들어와서 그늘진 쪽도 조금 밝음
            float3 Through(Light light, float3 normal)
            {
                return light.color * light.distanceAttenuation * (0.5 + 0.5 * dot(normal, light.direction));
            }

            float4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 direction = input.positionWS - _WorldSpaceCameraPos;
                float distance = length(direction);
                direction /= distance;
                float3 normal = normalize(input.normalWS) * (front ? 1.0 : -1.0);

                float3 light = SampleSH(normal) + Through(GetMainLight(), normal) * CloudShade(input.positionWS);
                #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    light += Through(GetAdditionalLight(lightIndex, input.positionWS), normal);
                LIGHT_LOOP_END
                #endif

                float3 color = _BaseColor.rgb * light;
                // 비스듬히 보이는 가장자리는 더 두꺼움
                float edge = 1.0 - abs(dot(normal, direction));
                float thick = saturate(_Thickness * (1.0 + edge * edge));
                UNITY_BRANCH
                if (_SkyOn > 0.0)
                {
                    float4 fog = SkyFog(direction, distance, _SkyGlow.w);
                    color = SkyTone(color * fog.a + fog.rgb);
                }
                return float4(color, thick);
            }
            ENDHLSL
        }
    }
}
