// 숲 화면 마무리 (PC_Renderer의 Full Screen Pass 둘이 씀. 투명한 것과 스스로 빛나는 것을 그리기 전이라 주문·불꽃·코덱스 색은 안 바뀜). 값은 SkyController가 전역으로 넣고, 전초기지와 땅속에서는 아무것도 안 그림
Shader "Mage/SkyScreen"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Sky.hlsl"

        // 바깥 하늘이 꺼졌으면 꼭짓점을 한 점으로 모아 아무것도 안 그림
        Varyings SkyVert(Attributes input)
        {
            Varyings output = Vert(input);
            if (_SkyOn <= 0.0) output.positionCS = float4(0.0, 0.0, 0.0, 1.0);
            return output;
        }
        ENDHLSL

        Pass
        {
            // 거리에 따른 밤의 어둠과 안개, 비에 젖은 땅. 결과 = 이미 그린 색 × a + rgb
            Name "SkyFog"
            Blend One SrcAlpha, Zero One

            HLSLPROGRAM
            #pragma vertex SkyVert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            // 비에 젖은 땅에서 하늘이 비치는 빛: 비스듬히 볼수록 많이 비치고, 빗방울 물결이 번짐
            float3 WetLight(float3 position, float3 direction, float distance)
            {
                float graze = pow(1.0 - saturate(-direction.y), 5.0);
                float2 q = position.xz * 4.5;
                float2 cell = floor(q);
                float phase = frac(_Time.y * 1.9 + SkyHash(cell) * 7.0);
                float ring = step(0.45, SkyHash(cell + 3.0)) * smoothstep(0.09, 0.0, abs(length(frac(q) - 0.5) - phase * 0.4)) * (1.0 - phase) * exp(-distance * 0.22);
                return SkyGrey() * (0.5 * (graze + ring));
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float depth = SampleSceneDepth(uv);
                // 하늘은 그대로 둠
                if (depth == UNITY_RAW_FAR_CLIP_VALUE) return float4(0.0, 0.0, 0.0, 1.0);
                float3 position = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 direction = position - _WorldSpaceCameraPos;
                float distance = length(direction);
                direction /= distance;

                float3 add = 0.0;
                float keep = 1.0;
                UNITY_BRANCH
                if (_SkyWeather.x > 0.0)
                {
                    // 위를 보는 면만 젖음 (손에 든 것은 뺌)
                    float wet = _SkyWeather.x * smoothstep(0.8, 0.95, SampleSceneNormals(uv).y) * smoothstep(1.0, 1.5, distance);
                    keep = lerp(1.0, 0.55, wet);
                    add = WetLight(position, direction, distance) * wet;
                }

                // 멀수록 안개나 밤의 어둠에 묻힘
                float left = SkyLeft(direction, distance, _SkyGlow.w);
                return float4(add * left + SkyVeil(direction) * (1.0 - left), keep * left);
            }
            ENDHLSL
        }

        Pass
        {
            // 화면 밝기 곡선과 밤의 색
            Name "SkyTone"

            HLSLPROGRAM
            #pragma vertex SkyVert
            #pragma fragment Frag

            // 켜진 횃불 (NightSilhouette과 같은 값)
            #define MAX_TORCHES 8
            int _SilhouetteTorchCount;
            float4 _SilhouetteTorchRange;
            float4 _SilhouetteTorches[MAX_TORCHES];

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float3 color = SkyTone(SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0).rgb);
                float night = _SkyWeather.z;
                UNITY_BRANCH
                if (night > 0.0)
                {
                    // 어두우면 색이 옅고 푸르게 보임. 횃불 둘레는 제 색
                    float lit = 0.0;
                    float depth = SampleSceneDepth(uv);
                    if (depth != UNITY_RAW_FAR_CLIP_VALUE && _SilhouetteTorchCount > 0)
                    {
                        float3 position = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                        for (int i = 0; i < _SilhouetteTorchCount; i++)
                            lit = max(lit, 1.0 - smoothstep(_SilhouetteTorchRange.x - _SilhouetteTorchRange.y, _SilhouetteTorchRange.x, distance(position, _SilhouetteTorches[i].xyz)));
                    }
                    color = lerp(color, SkyLuminance(color) * float3(0.82, 0.95, 1.2), night * 0.3 * (1.0 - lit * 0.8));
                }
                // 어두운 하늘에 띠가 안 보이게 아주 작은 얼룩을 섞음
                color = LinearToSRGB(color) + (SkyHash(input.positionCS.xy + frac(_Time.y) * 61.0) - 0.5) / 200.0;
                return float4(SRGBToLinear(saturate(color)), 1.0);
            }
            ENDHLSL
        }
    }
}
