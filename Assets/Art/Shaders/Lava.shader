// 용암: 검게 굳은 껍질이 천천히 떠다니고, 벌어진 틈과 뜨거운 데로 붉은 속이 보임. 스스로 빛나서 Mage/Glow처럼 화면 마무리 뒤에 그려(차례 2501) 밤에 안 묻히고 안개에만 묻힘
Shader "Mage/Lava"
{
    Properties
    {
        [MainColor] _BaseColor("속의 색", Color) = (1, 0.36, 0.06, 1)
        _Crust("껍질 색", Color) = (0.09, 0.05, 0.04, 1)
        _Size("무늬 크기 (m)", Range(1, 100)) = 42
        _Speed("흐르는 빠르기 (m/초)", Range(0, 3)) = 0.5
        [NoScaleOffset] _NoiseTex("무늬 (물의 것과 같음)", 2D) = "grey" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-499" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Lava"
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Sky.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Crust;
                float _Size;
                float _Speed;
            CBUFFER_END

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                // 크기가 다른 얼룩 둘이 엇갈려 흐름
                float2 p = input.positionWS.xz / _Size;
                float t = _Time.y * _Speed / _Size;
                float4 wide = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p + float2(t, t * 0.4));
                float4 fine = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p.yx * 2.7 + float2(-t * 1.3, t * 0.8) + (wide.rg - 0.5) * 0.2);
                float heat = wide.a * 0.6 + fine.a * 0.4;
                // 껍질이 벌어진 틈(같은 높이의 줄)과 넓게 드러난 속
                float gap = saturate(1.0 - abs(heat - 0.47) * 16.0);
                float hot = saturate(smoothstep(0.56, 0.72, heat) + gap * gap * 0.9) * (0.88 + 0.12 * sin(_Time.y * 0.8 + wide.b * 12.0));
                float3 color = lerp(_Crust.rgb, _BaseColor.rgb, hot) + float3(0.5, 0.38, 0.12) * pow(hot, 5.0);
                if (_SkyOn > 0.0)
                {
                    float3 direction = input.positionWS - _WorldSpaceCameraPos;
                    float distance = length(direction);
                    direction /= distance;
                    color = lerp(SkyTone(SkyVeil(direction)), color, SkyLeft(direction, distance, 0.0));
                }
                return float4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
