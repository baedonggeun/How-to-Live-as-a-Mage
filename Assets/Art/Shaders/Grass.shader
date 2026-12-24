// 풀: GrassController가 넘긴 칸 하나의 풀잎 면을, 지형의 높이 그림과 바닥 칠을 읽어 땅에 세움. 풀밭엔 빽빽이, 숲 바닥엔 듬성듬성, 늪엔 키 큰 갈대. 가파른 데와 먼 데는 안 남고, 바람에 흔들림. 빛은 점마다 셈해 가벼움
Shader "Mage/Grass"
{
    Properties
    {
        _Root("밑동 색", Color) = (0.2, 0.25, 0.12, 1)
        _Tip("끝 색", Color) = (0.44, 0.52, 0.27, 1)
        _Reed("갈대 끝 색", Color) = (0.62, 0.55, 0.36, 1)
        _Height("키 (m)", Range(0.05, 2)) = 0.42
        _Width("너비 (m)", Range(0.002, 0.1)) = 0.0085
        [NoScaleOffset] _NoiseTex("무늬 (물의 것과 같음)", 2D) = "grey" {}
    }

    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Land.hlsl"
        #include "CloudShade.hlsl"

        float4 _Root;
        float4 _Tip;
        float4 _Reed;
        float _Height;
        float _Width;

        // 지형 장 (GrassController): 남서쪽 구석(동쪽, 북쪽)·너비·바닥 높이, 높이 배율·보이는 거리·듬성해지는 빠르기, 높이 그림, 칠 그림 둘과 바닥마다의 색 칸
        float4 _GrassPlace;
        float4 _GrassScale;
        TEXTURE2D(_GrassHeights);
        float4 _GrassHeights_TexelSize;
        TEXTURE2D(_GrassPaintA);
        float4 _GrassPaintA_TexelSize;
        TEXTURE2D(_GrassPaintB);
        float4 _MeadowA;
        float4 _MeadowB;
        float4 _WoodsA;
        float4 _WoodsB;
        float4 _SwampA;
        float4 _SwampB;

        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 sideOS : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // 땅에 세운 풀잎의 점 하나
        struct Blade
        {
            float3 position;
            float3 normal;
            float3 color;
        };

        // 그 자리의 땅 높이
        float GroundAt(float2 spot)
        {
            float2 uv = (spot * (_GrassHeights_TexelSize.zw - 1.0) + 0.5) * _GrassHeights_TexelSize.xy;
            return UnpackHeightmap(SAMPLE_TEXTURE2D_LOD(_GrassHeights, sampler_LinearClamp, uv, 0)) * _GrassScale.x + _GrassPlace.w;
        }

        // 풀잎을 세움. 이 자리에 풀이 없으면 false (비싼 셈일수록 안쪽 조건에서)
        bool Grow(Attributes input, out Blade blade)
        {
            blade = (Blade)0;
            bool alive = false;
            float3 root = TransformObjectToWorld(float3(input.positionOS.x, 0.0, input.positionOS.z));
            float t = input.positionOS.y;
            float pick = input.sideOS.y;
            float2 spot = (root.xz - _GrassPlace.xy) / _GrassPlace.z;

            // 멀수록 남는 잎이 적고 (GrassController.Share와 같은 식), 남은 잎은 그만큼 넓음
            float away = distance(root.xz, _WorldSpaceCameraPos.xz);
            float share = (1.0 - smoothstep(_GrassScale.y * 0.7, _GrassScale.y, away)) / (1.0 + away * _GrassScale.z);
            [branch]
            if (pick < share)
            {
                // 바닥 칠과 얼룩으로 정한 빽빽함
                float2 paintUv = (spot * (_GrassPaintA_TexelSize.zw - 1.0) + 0.5) * _GrassPaintA_TexelSize.xy;
                float4 a = SAMPLE_TEXTURE2D_LOD(_GrassPaintA, sampler_LinearClamp, paintUv, 0);
                float4 b = SAMPLE_TEXTURE2D_LOD(_GrassPaintB, sampler_LinearClamp, paintUv, 0);
                float2 patches = LandPatchesAt(root.xz);
                float meadow = smoothstep(0.2, 0.7, dot(a, _MeadowA) + dot(b, _MeadowB));
                float woods = dot(a, _WoodsA) + dot(b, _WoodsB);
                float swamp = dot(a, _SwampA) + dot(b, _SwampB);
                float reedy = swamp * smoothstep(0.45, 0.7, patches.y) * 0.35;
                float cover = (meadow * lerp(0.45, 1.0, patches.y) + woods * 0.4 * smoothstep(0.3, 0.75, patches.y) + reedy) * share;
                [branch]
                if (pick < cover)
                {
                    // 땅의 높이와 기울기 (가파른 바위와 물가에는 안 남)
                    float reach = 1.0 / _GrassPlace.z;
                    root.y = GroundAt(spot);
                    float3 ground = normalize(float3(root.y - GroundAt(spot + float2(reach, 0.0)), 1.0, root.y - GroundAt(spot + float2(0.0, reach))));
                    alive = ground.y > 0.8 && root.y > 0.35;

                    // 잎마다 다른 키와 기운 쪽. 늪에서는 갈대
                    float vary = frac(pick * 917.3);
                    float reed = step(vary, reedy / max(meadow + woods + reedy, 1e-3));
                    float tall = _Height * lerp(0.55, 1.25, frac(pick * 371.7)) * lerp(0.7, 1.15, patches.x) * lerp(1.0, 3.6, reed) * saturate((1.0 - pick / cover) * 5.0);
                    float3 side = TransformObjectToWorldDir(float3(input.sideOS.x, 0.0, input.sideOS.z));
                    // 두 가장자리가 같은 앞을 보게 (한쪽은 너비 쪽이 뒤집혀 있음)
                    float3 front = float3(side.z, 0.0, -side.x) * (dot(side, float3(0.71, 0.0, 0.7)) >= 0.0 ? 1.0 : -1.0);

                    // 바람: 넓게 지나가는 물결과 잎마다의 떨림
                    float gust = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, (root.xz - _Time.y * float2(3.4, 2.1)) / 58.0, 0).a;
                    float2 lean = float2(0.85, 0.53) * (gust * 0.75 - 0.12 + 0.07 * sin(_Time.y * 4.3 + vary * 50.0)) + front.xz * (vary - 0.3) * 0.7;
                    float curve = t * t;
                    float wide = _Width * (1.0 + away * _GrassScale.z) * lerp(1.0, 0.7, reed) * (1.0 - t * 0.55);
                    blade.position = root + side * wide + float3(lean.x, 0.0, lean.y) * (tall * curve) + ground * (tall * t * (1.0 - 0.35 * dot(lean, lean) * t));
                    blade.normal = normalize(ground + front * 0.35 + float3(0.0, 0.25, 0.0));
                    blade.color = LandTint(lerp(_Root.rgb, lerp(_Tip.rgb, _Reed.rgb, max(reed, step(0.93, vary) * 0.7)), t * lerp(0.75, 1.0, vary)), patches);
                    float plain = 0.0;
                    float3 none = 0.0;
                    LandSpreadTint(root.xz, patches, 0.0, blade.color, plain, none);
                }
            }
            return alive;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_vertex _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_vertex _ _CLUSTER_LIGHT_LOOP

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                Blade blade;
                output.color = 0.0;
                output.positionCS = float4(2.0, 2.0, 2.0, 1.0);
                [branch]
                if (Grow(input, blade))
                {
                    output.positionCS = TransformWorldToHClip(blade.position);

                    // 해·달빛 (잎을 비추고 조금은 비쳐 나옴. 구름 그늘에서는 줄어듦), 하늘빛, 횃불
                    Light sun = GetMainLight(TransformWorldToShadowCoord(blade.position), blade.position, 1.0);
                    float3 view = GetWorldSpaceNormalizeViewDir(blade.position);
                    float through = pow(saturate(dot(-view, sun.direction)), 3.0) * 0.6 * input.positionOS.y;
                    float3 light = sun.color * (sun.shadowAttenuation * CloudShade(blade.position) * (saturate(dot(blade.normal, sun.direction)) + through)) + SampleSH(blade.normal) * lerp(0.55, 1.0, input.positionOS.y);
                    #if defined(_ADDITIONAL_LIGHTS)
                        InputData inputData = (InputData)0;
                        inputData.positionWS = blade.position;
                        inputData.normalizedScreenSpaceUV = saturate(output.positionCS.xy / output.positionCS.w * float2(0.5, 0.5 * _ProjectionParams.x) + 0.5);
                        uint count = GetAdditionalLightsCount();
                        LIGHT_LOOP_BEGIN(count)
                            Light lamp = GetAdditionalLight(lightIndex, blade.position, half4(1.0, 1.0, 1.0, 1.0));
                            light += lamp.color * (lamp.distanceAttenuation * (0.4 + 0.6 * saturate(dot(blade.normal, lamp.direction))));
                        LIGHT_LOOP_END
                    #endif
                    output.color = blade.color * light;
                }
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            // 깊이와 방향 (안개와 그늘이 풀을 땅과 따로 셈하게)
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                Blade blade;
                output.positionCS = Grow(input, blade) ? TransformWorldToHClip(blade.position) : float4(2.0, 2.0, 2.0, 1.0);
                output.normalWS = blade.normal;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.normalWS, 0.0);
            }
            ENDHLSL
        }
    }
}
