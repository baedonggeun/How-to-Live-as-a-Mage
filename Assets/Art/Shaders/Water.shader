// 물: 비치는 바닥에 물색을 입히고, 하늘과 둘레의 땅을 비추고, 해 반짝임과 물가·급류의 흰 거품을 얹음. 화면 마무리(SkyScreen) 뒤에 안 비치는 것처럼 그려서(차례 2501) 먼 바다도 안개와 밤에 묻힘: 그 앞에 찍어 둔 그림을 바닥으로 읽고, 안개·밤·밝기 곡선은 여기서 먹임
Shader "Mage/Water"
{
    Properties
    {
        [MainColor] _BaseColor("깊은 물색", Color) = (0.1, 0.27, 0.3, 1)
        _Murk("1m마다 흡수되는 빛 (빨강, 초록, 파랑)", Vector) = (0.5, 0.17, 0.14, 0)
        _Wave("물결 세기", Range(0, 1)) = 0.3
        _WaveSize("물결 크기 (m)", Range(0.5, 60)) = 8
        _Foam("물가 거품 너비 (m, 물 깊이로 잼)", Range(0.01, 2)) = 0.25
        [Toggle(_FLOW)] _Flow("흐르는 물 (무늬 자리의 세로를 따라)", Float) = 0
        [NoScaleOffset] _NoiseTex("무늬 (빨강·초록 = 물결 기울기, 파랑 = 거품, 투명도 = 얼룩)", 2D) = "grey" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-499" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Water"
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _FLOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Sky.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Murk;
                float _Wave;
                float _WaveSize;
                float _Foam;
                float _Flow;
            CBUFFER_END

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            // 둘레를 비추려고 걸어 보는 걸음 수, 첫 걸음 (m), 다음 걸음이 커지는 배수 (끝 걸음이 1km쯤), 둘레를 안 찾고 하늘만 비추는 거리 (m)
            #define MIRROR_STEPS 12
            #define MIRROR_START 0.8
            #define MIRROR_GROW 1.9
            #define MIRROR_REACH 900.0

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            // 물에 닿는 빛 (해·달과 하늘. 하늘 값이 없는 데(씬 창)서는 씬의 조명)
            float3 WaterLight()
            {
                if (_SkyOn <= 0.0) return _MainLightColor.rgb * saturate(_MainLightPosition.y) + SampleSH(float3(0.0, 1.0, 0.0));
                float direct = lerp(1.0, 0.05, _SkyWeather.x) * lerp(1.0, 0.22, _SkyWeather.y);
                return _SkyLightColor.rgb * (direct * saturate(_SkyLight.y)) + lerp(_SkyAmbient.rgb, SkyGrey(), SkyDull());
            }

            // 비친 하늘: 맑은 하늘에 흐르는 구름 얼룩, 흐리면 회색, 밤에는 남은 밤하늘 빛
            float3 MirrorSky(float3 ray)
            {
                if (_SkyOn <= 0.0) return SampleSH(ray);
                float rise = max(ray.y, 0.0);
                float cloud = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, ray.xz / (rise + 0.09) * 0.13 + _Time.y * float2(0.0009, 0.0005), 0).a;
                float3 color = SkyBehind(ray) + _SkyGlow.rgb;
                color = lerp(color, _SkyAmbient.rgb * 0.9 + _SkyLightColor.rgb * 0.16, smoothstep(0.45, 0.8, cloud) * smoothstep(0.02, 0.2, rise) * 0.7);
                return lerp(color, SkyGrey() * 0.85, SkyDull());
            }

            // 물낯에 비친 둘레 (rgb, a = 찾은 정도): 되비친 쪽으로 걸음을 넓혀 가며, 이미 그린 것 뒤로 들어가는 자리를 찾음
            float4 Mirror(float3 from, float3 ray, float jitter)
            {
                float travelled = 0.0;
                float next = MIRROR_START * (0.7 + 0.6 * jitter);
                float2 spot = 0.0;
                float found = 0.0;
                [loop]
                for (int i = 0; i < MIRROR_STEPS; i++)
                {
                    float4 clip = TransformWorldToHClip(from + ray * next);
                    if (clip.w <= 0.0) break;
                    float2 uv = clip.xy / clip.w * float2(0.5, 0.5 * _ProjectionParams.x) + 0.5;
                    if (any(uv != saturate(uv))) break;
                    float behind = clip.w - LinearEyeDepth(LoadSceneDepth(uint2(uv * _ScaledScreenParams.xy)), _ZBufferParams);
                    if (behind > 0.0 && behind < (next - travelled) * 1.5 + 0.3)
                    {
                        // 앞 걸음과 이 걸음 사이를 반씩 좁힘
                        float low = travelled;
                        float high = next;
                        [unroll]
                        for (int k = 0; k < 4; k++)
                        {
                            float middle = 0.5 * (low + high);
                            clip = TransformWorldToHClip(from + ray * middle);
                            uv = clip.xy / clip.w * float2(0.5, 0.5 * _ProjectionParams.x) + 0.5;
                            if (clip.w > LinearEyeDepth(LoadSceneDepth(uint2(uv * _ScaledScreenParams.xy)), _ZBufferParams)) { high = middle; spot = uv; }
                            else low = middle;
                        }
                        if (spot.x + spot.y <= 0.0) spot = uv;
                        travelled = high;
                        float2 edge = saturate((0.5 - abs(spot - 0.5)) * 7.0);
                        found = edge.x * edge.y;
                        break;
                    }
                    travelled = next;
                    next *= MIRROR_GROW;
                }
                if (found <= 0.0) return 0.0;
                float3 color = SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_LinearClamp, spot, 0).rgb;
                if (_SkyOn > 0.0) color = lerp(SkyVeil(ray), color, SkyLeft(ray, travelled, _SkyGlow.w));
                return float4(color, found);
            }

            // 무늬 한 겹 (rgba 그대로)
            float4 Pattern(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 position = input.positionWS;
                float3 view = position - _WorldSpaceCameraPos;
                float distance = length(view);
                view /= distance;
                float3 up = normalize(input.normalWS);
                // 가파르게 떨어지는 정도
                float steep = smoothstep(0.995, 0.88, up.y);

                // 물결: 크기가 다른 셋을 겹침
                float2 slope;
                float foamy;
                #if _FLOW
                    // 흐르는 쪽으로 밀리는 무늬 둘을 번갈아 겹침 (자리마다 빠르기가 달라도 무늬가 안 늘어남)
                    float speed = lerp(1.1, 7.0, steep);
                    float phase = frac(_Time.y * 0.6);
                    float other = frac(phase + 0.5);
                    float swap = abs(1.0 - 2.0 * phase);
                    float2 a = float2(input.uv.x, input.uv.y - speed * phase / 0.6);
                    float2 b = float2(input.uv.x + 5.3, input.uv.y - speed * other / 0.6);
                    // 무늬는 흐르는 쪽으로 길게 (흘러온 길이에 곱하므로 자리마다 다르면 무늬가 접힘)
                    float2 stretch = float2(1.0, 0.45);
                    float4 wide = lerp(Pattern(a * stretch / _WaveSize), Pattern(b * stretch / _WaveSize), swap);
                    float4 fine = lerp(Pattern(a.yx * stretch.yx / (_WaveSize * 0.31)), Pattern(b.yx * stretch.yx / (_WaveSize * 0.31)), swap);
                    slope = (wide.rg - 0.5) * 1.1 + (fine.rg - 0.5) * 0.9;
                    foamy = max(wide.b, fine.b * 0.9);
                #else
                    float2 p = position.xz;
                    float t = _Time.y;
                    float4 wide = Pattern((p + t * float2(0.9, 0.5)) / _WaveSize);
                    float4 fine = Pattern((p.yx + t * float2(-0.5, 0.62)) / (_WaveSize * 0.37));
                    slope = (Pattern((p + t * float2(-0.4, 1.1)) / (_WaveSize * 4.3)).rg - 0.5) * 0.8 + (wide.rg - 0.5) * 0.9 + (fine.rg - 0.5) * 0.7;
                    foamy = max(wide.b, fine.b * 0.8);
                #endif
                // 비가 오면 잔물결이 어지러움
                if (_SkyWeather.x > 0.0)
                    slope += (Pattern(position.xz / 0.9 + SkyHash(floor(_Time.y * 11.0))).rg - 0.5) * (_SkyWeather.x * 1.6 * exp(-distance * 0.06));
                slope *= 2.0 * _Wave;
                float3 normal = normalize(up + float3(slope.x, 0.0, slope.y));

                // 바닥: 물결에 휘어 보임. 휜 자리에 물 밖의 것이 있으면 안 휨
                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;
                float surface = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                float raw = LoadSceneDepth(uint2(input.positionCS.xy));
                float thick = max(LinearEyeDepth(raw, _ZBufferParams) - surface, 0.0);
                float2 bent = uv + slope * (0.05 * saturate(thick * 0.6) / (1.0 + surface * 0.04));
                float bentRaw = LoadSceneDepth(uint2(saturate(bent) * (_ScaledScreenParams.xy - 1.0)));
                if (LinearEyeDepth(bentRaw, _ZBufferParams) > surface) raw = bentRaw;
                else bent = uv;
                float3 bottom = ComputeWorldSpacePosition(bent, raw, UNITY_MATRIX_I_VP);
                // 급류는 부서진 물이라 바닥이 덜 비침
                float path = min(length(bottom - position), 400.0) + steep * 5.0;
                float deep = max(position.y - bottom.y, 0.0);

                // 물속으로 들어갈수록 바닥 대신 물색
                float3 light = WaterLight();
                float3 keep = exp(-_Murk.rgb * path);
                float3 color = SampleSceneColor(bent) * keep + _BaseColor.rgb * light * (1.0 - keep);

                // 멀수록 못 가르는 잔물결을 거친 정도로 바꿔, 지평선 바다가 거울이 안 되게 함
                float rough = _Wave * saturate(distance / 180.0);
                float facing = max(dot(normal, -view), 0.0);
                float shine = 0.02 + 0.98 * pow(1.0 - saturate(max(facing, rough * 0.55)), 5.0);
                float3 ray = reflect(view, normal);
                ray = normalize(float3(ray.x, abs(ray.y) + rough * 0.5, ray.z));
                float3 mirror = MirrorSky(ray);
                shine *= saturate(deep * 9.0) * (1.0 - steep * 0.6);
                // 비침이 거의 안 보이는 데(내려다보는 물, 급류, 아주 먼 바다)에서는 둘레를 안 찾음
                [branch]
                if (shine > 0.035 && steep < 0.8 && distance < MIRROR_REACH)
                {
                    // 둘레를 비추는 물결은 반만 흔들어 덜 자글거리게
                    float3 calm = reflect(view, normalize(up + float3(slope.x, 0.0, slope.y) * 0.4));
                    calm.y = max(abs(calm.y), 0.01);
                    float4 around = Mirror(position + up * 0.05, calm, SkyHash(input.positionCS.xy));
                    mirror = lerp(mirror, around.rgb, around.a * (1.0 - steep) * saturate(shine * 40.0 - 1.4));
                }
                color = lerp(color, mirror, shine);

                // 해·달의 반짝임
                float3 toLight = _SkyOn > 0.0 ? _SkyLight.xyz : _MainLightPosition.xyz;
                float3 lightColor = _SkyOn > 0.0 ? _SkyLightColor.rgb * (lerp(1.0, 0.0, _SkyWeather.x) * lerp(1.0, 0.1, _SkyWeather.y)) : _MainLightColor.rgb;
                float tight = lerp(700.0, 90.0, saturate(rough * 3.0));
                color += lightColor * (pow(saturate(dot(normal, normalize(toLight - view))), tight) * tight * 0.012 * saturate(deep * 4.0));

                // 거품: 물가는 밀려왔다 밀려가고, 급류는 하얗게 부서짐
                float shore = 1.0 - smoothstep(0.0, 1.0, deep / _Foam - 0.3 * sin(_Time.y * 0.8 + wide.a * 7.0) + 0.2);
                float foam = max(shore * smoothstep(0.35, 0.75, foamy + shore * 0.35) * 0.75, steep * smoothstep(0.62 - steep * 0.3, 1.05 - steep * 0.25, foamy * 0.75 + wide.a * 0.55));
                foam *= saturate(deep * 25.0 + steep);
                color = lerp(color, light * 0.62, saturate(foam) * exp(-distance * 0.0012));

                if (_SkyOn > 0.0)
                {
                    color = SkyNight(SkyTone(lerp(SkyVeil(view), color, SkyLeft(view, distance, _SkyGlow.w))), 0.0);
                    color = SRGBToLinear(saturate(LinearToSRGB(color) + (SkyHash(input.positionCS.xy + frac(_Time.y) * 61.0) - 0.5) / 200.0));
                }
                return float4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
