// 큰 바위와 쓰러진 거목: 지형의 바위와 같은 무늬를 세 쪽에서 붙이고, 위를 보는 면에는 이끼(화산 둘레는 재, 높은 산은 눈)를 얹음
Shader "Mage/Rock"
{
    Properties
    {
        [MainColor] _BaseColor("무늬에 곱하는 색", Color) = (1, 1, 1, 1)
        _Moss("이끼 색", Color) = (0.28, 0.35, 0.16, 1)
        _Snow("눈이 쌓이기 시작하는 높이와 다 덮는 높이 (m)", Vector) = (330, 390, 0, 0)
        [NoScaleOffset] _NoiseTex("무늬 (물의 것과 같음)", 2D) = "grey" {}
        [NoScaleOffset] _RockTex("바위 색과 높이", 2D) = "grey" {}
        [NoScaleOffset] _RockNormal("바위 결", 2D) = "bump" {}
        _RockSize("바위 무늬 한 장의 너비 (m)", Float) = 4
        _Volcano("화산 가운데 (동, 북), 검은 바위까지의 거리, 옅어지는 거리 (m)", Vector) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #include_with_pragmas "LandPragmas.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #include "Land.hlsl"

            float4 _BaseColor;
            float4 _Moss;
            float4 _Snow;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #ifdef LOD_FADE_CROSSFADE
                    LODFadeCrossFade(input.positionCS);
                #endif
                float3 position = input.positionWS;
                float2 patches = LandPatches(position.xz);
                float3 face = normalize(input.normalWS);
                float3 normal = face;
                float4 rock = LandRock(position, ddx(position), ddy(position), patches, normal);

                // 위를 보는 면에 쌓인 것
                float burnt = LandBurnt(position.xz);
                float snow = smoothstep(_Snow.x, _Snow.y, position.y) * (1.0 - burnt);
                float top = smoothstep(0.5, 0.78, face.y * 0.6 + normal.y * 0.4 + (rock.a - 0.5) * 0.3 + (patches.y - 0.5) * 0.25 + snow * 0.15);
                float3 cover = lerp(lerp(_Moss.rgb * lerp(0.7, 1.3, rock.a), float3(0.075, 0.066, 0.063), burnt), float3(0.8, 0.84, 0.88), snow);

                InputData data = (InputData)0;
                data.positionWS = position;
                data.positionCS = input.positionCS;
                data.normalWS = normal;
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(position);
                data.shadowCoord = TransformWorldToShadowCoord(position);
                data.bakedGI = SampleSH(normal);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = 1.0;
                return UniversalFragmentPBR(data, lerp(rock.rgb * _BaseColor.rgb, cover, top * 0.9), 0.0, half3(0.0, 0.0, 0.0), 0.12, lerp(0.5, 1.0, rock.a), half3(0.0, 0.0, 0.0), 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
}
