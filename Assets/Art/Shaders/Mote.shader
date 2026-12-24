// 떠다니는 꽃가루와 반딧불이: SkyController가 수만큼 그리라고만 하고, 자리·흔들림·반짝임은 여기서 알의 번호와 시각으로 셈함. 땅에 매여 있어서 눈이 움직여도 따라오지 않고, 둘레 네모를 벗어난 알은 반대쪽 끝에서 다시 나옴. 화면 마무리(SkyScreen) 뒤에 그려서 화면 밝기 곡선을 여기서 먹임
Shader "Mage/Mote"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Mote"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Sky.hlsl"

            // 화면에서 가장 작을 때와 가장 클 때의 지름 (화면 높이의 몫. 멀어도 점이 안 사라지고, 눈앞에서 너무 안 커짐)
            #define LEAST_SIZE 0.0028
            #define MOST_SIZE 0.016

            // rgb = 빛, w = 나오는 정도 (0~1)
            float4 _MoteLight;
            // 1 = 반딧불이, 0 = 꽃가루
            float _MoteFly;
            // 떠다니는 땅인지 (땅 높이 지도와 같은 자리. 1 = 떠다님)
            TEXTURE2D(_MoteLand);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                // 가운데에서 떨어진 정도 (1 = 끝)
                float2 place : TEXCOORD0;
                nointerpolation float3 color : TEXCOORD1;
                // 안개에 안 묻히고 남는 비율
                nointerpolation float left : TEXCOORD2;
            };

            Varyings Vert(uint corner : SV_VertexID, uint mote : SV_InstanceID)
            {
                Varyings output;
                bool fly = _MoteFly > 0.5;
                float id = mote;
                float4 dice = float4(SkyHash(float2(id, 0.1)), SkyHash(float2(id, 3.7)), SkyHash(float2(id, 9.2)), SkyHash(float2(id, 15.4)));

                // 눈 둘레의 네모 (m) 안에서 천천히 흘러가고, 제자리에서 조금씩 흔들림
                float3 box = fly ? float3(30.0, 2.4, 30.0) : float3(26.0, 4.6, 26.0);
                float3 drift = fly ? float3(0.18 * sin(id), 0.0, 0.18 * cos(id)) : float3(0.31, -0.018, 0.18) * (0.5 + dice.w);
                float3 spot = dice.xyz * box + drift * _Time.y;
                float2 away = spot.xz - _WorldSpaceCameraPos.xz;
                away -= box.xz * round(away / box.xz);
                float3 position = float3(_WorldSpaceCameraPos.x + away.x, spot.y - box.y * floor(spot.y / box.y), _WorldSpaceCameraPos.z + away.y);
                position += float3(sin(_Time.y * 0.7 + id), sin(_Time.y * 0.9 + id * 2.0), cos(_Time.y * 0.6 + id)) * (fly ? 0.35 : 0.12);
                float2 land = (position.xz - _SkyGroundPlace.xy) * _SkyGroundPlace.zw;
                position.y += SAMPLE_TEXTURE2D_LOD(_SkyGround, sampler_LinearClamp, land, 0).r + (fly ? 0.3 : 0.0);

                // 네모 끝에서 서서히 사라지고, 떠다니는 땅에서만 보임
                float3 view = position - _WorldSpaceCameraPos;
                float distance = length(view);
                view /= distance;
                float amount = _MoteLight.w * smoothstep(1.0, 0.8, max(abs(away.x), abs(away.y)) / (box.x * 0.5)) * smoothstep(0.4, 0.6, SAMPLE_TEXTURE2D_LOD(_MoteLand, sampler_LinearClamp, land, 0).r);
                // 반딧불이는 천천히 깜빡이고, 꽃가루는 빛이 오는 쪽을 볼 때 반짝임
                if (fly) amount *= smoothstep(-0.1, 0.9, sin(_Time.y * (0.8 + dice.w) + id * 7.0));
                else amount *= max(0.4 + 0.6 * sin(_Time.y * (1.0 + dice.w) + id), 0.0) * (0.05 + 1.5 * pow(saturate(dot(view, _SkyLamp.xyz)), 5.0));
                amount *= smoothstep(0.8, 2.2, distance);

                output.positionCS = TransformWorldToHClip(position);
                output.place = float2(corner == 1 || corner == 2 || corner == 4 ? 1.0 : -1.0, corner >= 2 && corner != 3 ? 1.0 : -1.0);
                output.color = _MoteLight.rgb * amount;
                output.left = 0.0;
                if (amount > 0.01 && output.positionCS.w > 0.3)
                {
                    // 지름 (화면 높이의 몫)
                    float size = clamp((fly ? 0.1 : 0.034) * abs(UNITY_MATRIX_P._m11) * 0.5 / output.positionCS.w, LEAST_SIZE, MOST_SIZE);
                    output.positionCS.xy += output.place * float2(_ScreenParams.y / _ScreenParams.x, 1.0) * (size * output.positionCS.w);
                    output.left = SkyFog(view, distance, 0.0).a;
                }
                // 안 보이는 알은 한 점으로 모아 안 그림
                else output.positionCS = float4(0.0, 0.0, 0.0, 1.0);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float r = length(input.place);
                float3 color = SkyTone(input.color * (exp(-r * r * 3.5) * smoothstep(1.0, 0.6, r)));
                return float4(color, Max3(color.r, color.g, color.b)) * input.left;
            }
            ENDHLSL
        }
    }
}
