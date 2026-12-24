// 밤의 검은 윤곽: 적을 제 재질로 그린 뒤 그 위에 검은색을 덧그림 (PC_Renderer의 Render Objects가 Silhouette 레이어만 이 재질로 다시 그림. 적의 재질·프리팹은 안 건드림).
// 횃불과 밤 불빛(모닥불, 빛버섯) 둘레는 비워서 제 색이 보임. 안개와 밤의 어둠은 다음에 그리는 화면 마무리(SkyScreen)가 윤곽까지 덮음. 값은 SkyController가 전역으로 넣음
Shader "Mage/NightSilhouette"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "NightSilhouette"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Sky.hlsl"

            // 횃불 최대 수 (SkyController.MaxTorches와 같음)
            #define MAX_TORCHES 8

            // 윤곽 정도 (0 = 안 그림, 1 = 새까맘)
            float _SilhouetteAmount;
            // 켜진 횃불 수
            int _SilhouetteTorchCount;
            // x = 제 색으로 보이는 거리 (m), y = 끝에서 서서히 윤곽이 되는 폭 (m)
            float4 _SilhouetteTorchRange;
            // 횃불 자리 (월드)
            float4 _SilhouetteTorches[MAX_TORCHES];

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

            // 윤곽이 없을 때(낮)는 꼭짓점을 한 점으로 모아 아무것도 안 그림
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = _SilhouetteAmount > 0.0 ? TransformWorldToHClip(output.positionWS) : float4(0.0, 0.0, 0.0, 1.0);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 가장 잘 비추는 불이 비추는 정도 (0 = 안 닿음, 1 = 제 색)
                float lit = SkyLit(input.positionWS);
                for (int i = 0; i < _SilhouetteTorchCount; i++)
                    lit = max(lit, 1.0 - smoothstep(_SilhouetteTorchRange.x - _SilhouetteTorchRange.y, _SilhouetteTorchRange.x, distance(input.positionWS, _SilhouetteTorches[i].xyz)));
                return half4(0.0h, 0.0h, 0.0h, _SilhouetteAmount * (1.0 - lit));
            }
            ENDHLSL
        }
    }
}
