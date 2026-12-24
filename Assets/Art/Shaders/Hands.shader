// 손에 든 것 (두 손, 지팡이, 코덱스의 단단한 판). URP의 Lit과 똑같이 칠하되 자리를 둘로 나눔: 화면 자리는 원점 가까운 무대에서 셈하고 (섬 끝에서도 안 떨림), 빛과 그림자는 섬의 진짜 자리에서 받음. HandsStageController가 그릴 때만 재질의 셰이더 대신 넣음 (재질은 보통 Lit이라 편집 중에는 그냥 보임). 지금 손 재질이 안 쓰는 갈래(결 무늬, 구멍, 스스로 빛남)는 없으니, 그런 재질을 들면 여기에 더함
Shader "Mage/Hands"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "UniversalMaterialType" = "Lit" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

        // 무대 → 눈 (보는 행렬), 무대 → 섬의 진짜 자리
        float4x4 _HandsView;
        float4x4 _HandsWorld;

        // 화면 자리: 무대에서 바로 눈으로 (섬 자리를 안 거침)
        float4 HandsToHClip(float3 positionOS)
        {
            return mul(UNITY_MATRIX_P, mul(_HandsView, mul(UNITY_MATRIX_M, float4(positionOS, 1.0))));
        }

        VertexPositionInputs HandsPositionInputs(float3 positionOS)
        {
            VertexPositionInputs output = GetVertexPositionInputs(positionOS);
            output.positionWS = mul(_HandsWorld, float4(output.positionWS, 1.0)).xyz;
            output.positionCS = HandsToHClip(positionOS);
            return output;
        }

        VertexNormalInputs HandsNormalInputs(float3 normalOS, float4 tangentOS)
        {
            VertexNormalInputs output = GetVertexNormalInputs(normalOS, tangentOS);
            output.tangentWS = mul((float3x3)_HandsWorld, output.tangentWS);
            output.bitangentWS = mul((float3x3)_HandsWorld, output.bitangentWS);
            output.normalWS = mul((float3x3)_HandsWorld, output.normalWS);
            return output;
        }

        // 아래에 넣는 Lit의 꼭짓점 함수가 위의 것을 부르게 함
        #define TransformObjectToHClip HandsToHClip
        #define GetVertexPositionInputs HandsPositionInputs
        #define GetVertexNormalInputs HandsNormalInputs
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            // 에디터에서 처음 쓸 때 다 만들 때까지 기다림 (안 그러면 그동안 손이 안 보임)
            #pragma editor_sync_compilation
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #include_with_pragmas "LandPragmas.hlsl"
            // 앞면 조명(SkyController.Fill.cs)이 손에는 안 닿게 렌더링 레이어를 봄
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 3.5
            // 에디터에서 처음 쓸 때 다 만들 때까지 기다림 (안 그러면 그동안 손이 안 보임)
            #pragma editor_sync_compilation
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
