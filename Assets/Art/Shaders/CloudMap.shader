// 구름 그늘 무늬 (SkyController.Clouds가 매 프레임 그려 조명에 붙임): 점마다 그 자리의 땅에 드는 햇빛의 비율. 덩어리 얼룩이 바람에 흘러가고, 네모 끝에서는 해가 드는 것으로 이어짐
Shader "Mage/CloudMap"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            Name "CloudMap"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Sky.hlsl"

            // 그늘 안에 드는 햇빛의 비율
            #define SHADE_LIGHT 0.33

            // xy = 가운데 자리 (동쪽, 북쪽), z = 너비 (m), w = 그늘이 지는 정도
            float4 _CloudPlace;
            // xy = 그림의 가로가 땅에서 향하는 쪽, zw = 세로가 향하는 쪽
            float4 _CloudAxes;
            // xy = 흘러온 거리 (m), z = 덩어리 크기 (m)
            float4 _CloudDrift;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(uint vertexID : SV_VertexID)
            {
                Varyings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
                output.uv = GetFullScreenTriangleTexCoord(vertexID);
                return output;
            }

            float Frag(Varyings input) : SV_Target
            {
                float2 side = input.uv - 0.5;
                float2 ground = _CloudPlace.xy + (_CloudAxes.xy * side.x + _CloudAxes.zw * side.y) * _CloudPlace.z;
                // 큰 덩어리와, 가장자리를 헝클어뜨리는 작은 덩어리 (조금 느리게 흘러 모양이 서서히 바뀜)
                float thick = SkyNoise((ground - _CloudDrift.xy) / _CloudDrift.z + float2(3.4, 0.6)) * 0.68 + SkyNoise((ground - _CloudDrift.xy * 0.6) / _CloudDrift.z * 2.78) * 0.32;
                float shade = smoothstep(0.47, 0.56, thick) * _CloudPlace.w * smoothstep(0.5, 0.42, length(side));
                return lerp(1.0, SHADE_LIGHT, shade);
            }
            ENDHLSL
        }
    }
}
