// 김: 밑동에서 피어올라 퍼지며 바람에 눕는 연기 한 줄기 (분화구 연기, 온천 김, 급류의 물안개). 네모 하나가 늘 눈 쪽으로 돌아서고, 땅과 닿는 데와 눈앞에서는 옅어짐. 화면 마무리 뒤에 그리므로 안개·밤·밝기 곡선을 여기서 먹임
Shader "Mage/Steam"
{
    Properties
    {
        [MainColor] _BaseColor("색과 짙기", Color) = (1, 1, 1, 0.6)
        [HDR] _Ember("밑동에 비치는 불빛", Color) = (0, 0, 0, 1)
        _Rise("피어오르는 빠르기 (m/초)", Range(0, 30)) = 2
        [NoScaleOffset] _NoiseTex("무늬 (물의 것과 같음)", 2D) = "grey" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Steam"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Sky.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Ember;
                float _Rise;
            CBUFFER_END

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            struct Attributes
            {
                float3 positionOS : POSITION;
                // 가로 -1~1, 세로 0~1
                float2 uv : TEXCOORD0;
                // 너비, 높이 (m), 줄기마다의 뽑기 0~1, 짙기
                float4 shape : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                nointerpolation float4 shape : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // 밑동에서 눈 쪽을 보게 세움
                float3 foot = TransformObjectToWorld(input.positionOS) - float3(input.uv.x * input.shape.x * 0.5, input.uv.y * input.shape.y, 0.0);
                float2 away = normalize(_WorldSpaceCameraPos.xz - foot.xz + 1e-4);
                output.positionWS = foot + float3(away.y * input.uv.x * input.shape.x * 0.5, input.uv.y * input.shape.y, -away.x * input.uv.x * input.shape.x * 0.5);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.shape = input.shape;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float high = input.uv.y;
                float pick = input.shape.z;
                // 위로 흘러가는 얼룩 둘 (자리는 m로 재서 줄기마다 결의 크기가 같음)
                float2 p = float2(input.uv.x * input.shape.x * 0.5, high * input.shape.y) / input.shape.x;
                float t = _Time.y * _Rise / input.shape.x;
                float wide = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(p.x * 0.55 + pick * 7.3, p.y * 0.4 - t * 0.4)).a;
                float fine = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(p.x * 1.5 - pick * 3.1 + wide * 0.25, p.y * 1.1 - t * 1.0)).a;
                float cloud = wide * 0.6 + fine * 0.4;
                // 밑은 좁고 위로 갈수록 퍼지며 바람에 밀린 줄기
                float bend = high * high * 0.28 * sin(pick * 40.0) + (wide - 0.5) * 0.35 * high;
                float body = lerp(0.3, 0.7, sqrt(high));
                float side = 1.0 - smoothstep(0.0, body, abs(input.uv.x - bend));
                float thick = saturate((side - (1.0 - cloud) * 0.75) * 2.6) * smoothstep(0.0, 0.1, high) * (1.0 - smoothstep(0.4, 0.97, high));
                thick *= 1.0 - smoothstep(0.85, 1.0, abs(input.uv.x));

                // 땅과 닿는 데와 눈앞에서 옅어짐
                float3 view = input.positionWS - _WorldSpaceCameraPos;
                float distance = length(view);
                view /= distance;
                float gap = LinearEyeDepth(LoadSceneDepth(uint2(input.positionCS.xy)), _ZBufferParams) - LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                thick *= saturate(gap / (input.shape.x * 0.15)) * smoothstep(0.5, 5.0, distance) * input.shape.w * _BaseColor.a;
                clip(thick - 0.003);

                // 햇빛과 하늘빛 (짙은 데는 속이 어두움)
                float3 light = _SkyOn > 0.0
                    ? _SkyLightColor.rgb * (0.34 * lerp(1.0, 0.05, _SkyWeather.x) * lerp(1.0, 0.22, _SkyWeather.y)) + lerp(_SkyAmbient.rgb, SkyGrey(), SkyDull())
                    : _MainLightColor.rgb * 0.34 + SampleSH(float3(0.0, 1.0, 0.0));
                float3 color = _BaseColor.rgb * light * lerp(0.7, 1.05, fine);
                if (_SkyOn > 0.0) color = SkyNight(SkyTone(lerp(SkyVeil(view), color, SkyLeft(view, distance, _SkyGlow.w))), 0.0);
                color += _Ember.rgb * (pow(1.0 - high, 6.0) * cloud);
                return float4(color, thick);
            }
            ENDHLSL
        }
    }
}
