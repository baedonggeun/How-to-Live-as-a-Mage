// 숲의 하늘 (스카이박스): 공기에 흩어지는 빛, 해, 달, 별, 흐르는 구름, 비구름과 안개. 값은 SkyController가 전역으로 넣음. 식은 기획의 '낮밤 모형'에서 옮김
Shader "Mage/Sky"
{
    Properties
    {
        _Treeline("지평선에 보이는 먼 숲의 높이 (0 = 없음)", Range(0, 0.05)) = 0.0125
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }

        Pass
        {
            Name "Sky"
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Sky.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Treeline;
            CBUFFER_END

            // 별 하늘이 돈 정도
            float4x4 _SkySpin;

            // 땅과 공기 끝의 반지름 (km), 하늘 한 방향을 나눠 재는 칸 수 (SkyCalculator.AirSteps와 같음)
            #define GROUND_RADIUS 6360.0
            #define AIR_RADIUS 6440.0
            #define AIR_STEPS 10
            // 해와 달의 크기 (반지름, 라디안)
            #define SUN_SIZE 0.0155
            #define MOON_SIZE 0.03
            // 지평선에 보이는 먼 숲까지의 거리 (m)
            #define TREELINE_DISTANCE 620.0

            // 공기 알갱이가 빛을 흩뿌리는 정도와 오존이 가리는 정도 (색마다)
            static const float3 AirScatter = float3(5.8, 13.5, 33.1) * 1e-3;
            static const float3 OzoneOut = float3(0.65, 1.88, 0.085) * 1e-3;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = mul((float3x3)GetObjectToWorldMatrix(), input.positionOS.xyz);
                return output;
            }

            // 매끄러운 얼룩
            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(SkyHash(cell), SkyHash(cell + float2(1, 0)), f.x), lerp(SkyHash(cell + float2(0, 1)), SkyHash(cell + float2(1, 1)), f.x), f.y);
            }

            // 크고 작은 얼룩을 겹친 것 (구름, 달 무늬, 은하수)
            float Clouds(float2 p)
            {
                float sum = 0.0;
                float weight = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    sum += weight * Noise(p);
                    p = float2(1.6 * p.x - 1.2 * p.y, 1.2 * p.x + 1.6 * p.y);
                    weight *= 0.5;
                }
                return sum;
            }

            // 빛이 비스듬히 들어올 때 지나는 공기가 곧게 들어올 때의 몇 배인지
            float Slant(float x, float up)
            {
                float level = sqrt(1.5708 * x);
                if (up >= 0.0) return level / ((level - 1.0) * up + 1.0);
                float s = sqrt(max(0.0, 1.0 - up * up));
                return level / ((level - 1.0) * up - 1.0) + 2.0 * level * exp(min(70.0, x - x * s)) * sqrt(s);
            }

            // 해·달빛이 공기를 지나 그 높이(km)에 닿는 비율
            float3 Through(float height, float up)
            {
                float radius = GROUND_RADIUS + height;
                float air = 8.0 * exp(-height / 8.0) * Slant(radius / 8.0, up);
                float dust = 1.2 * exp(-height / 1.2) * Slant(radius / 1.2, up);
                float shell = (GROUND_RADIUS + 25.0) / radius;
                float ozone = 15.0 / sqrt(max(2e-3, 1.0 - (1.0 - up * up) / (shell * shell))) * (1.0 - smoothstep(10.0, 40.0, height));
                return exp(-min(60.0, AirScatter * air + 8.4e-3 * dust + OzoneOut * ozone));
            }

            // 하늘 한 방향에서 눈으로 오는 빛 (빛의 세기 1일 때. SkyCalculator.Scattered와 같은 계산)
            float3 Scattered(float3 direction, float3 from, float dustScale)
            {
                direction.y = max(direction.y, SKY_LOWEST_VIEW);
                direction = normalize(direction);
                float mu = dot(direction, from);
                float airPhase = 0.0596831 * (1.0 + mu * mu);
                float dustPhase = 0.0286479 / pow(max(1e-3, 1.64 - 1.6 * mu), 1.5);
                float start = GROUND_RADIUS + 0.1;
                float b = start * direction.y;
                float end = -b + sqrt(b * b + AIR_RADIUS * AIR_RADIUS - start * start);
                float passed = 0.0;
                float3 sum = 0.0;
                float3 left = 1.0;
                for (int i = 1; i <= AIR_STEPS; i++)
                {
                    float u = i / (float)AIR_STEPS;
                    float next = end * u * u;
                    float len = next - passed;
                    float at = 0.5 * (next + passed);
                    passed = next;
                    float radius = sqrt(start * start + at * at + 2.0 * start * at * direction.y);
                    float height = radius - GROUND_RADIUS;
                    float3 light = Through(height, (start * from.y + at * mu) / radius);
                    float air = exp(-height / 8.0);
                    float dust = exp(-height / 1.2) * dustScale;
                    float ozone = max(0.0, 1.0 - abs(height - 25.0) / 15.0);
                    float3 lost = AirScatter * air + 8.4e-3 * dust + OzoneOut * ozone + 1e-7;
                    float3 scatter = AirScatter * air;
                    float3 gained = (scatter * airPhase + 4e-3 * dust * dustPhase) * light + (scatter + 4e-3 * dust) * 0.034 * pow(light, 0.35);
                    float3 kept = exp(-lost * len);
                    sum += left * gained * (1.0 - kept) / lost;
                    left *= kept;
                }
                return sum;
            }

            // 자리마다 정해진 0~1 값 (별 자리)
            float Hash3(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            // 별: 하늘을 작은 칸으로 나눠 열 칸에 하나쯤 별을 둠. 밝은 별은 드물고 조금씩 깜박임
            float Stars(float3 direction, float pixel)
            {
                float sum = 0.0;
                for (int k = 0; k < 2; k++)
                {
                    float3 p = direction * (k == 0 ? 34.0 : 61.0);
                    float3 cell = floor(p);
                    float pick = Hash3(cell);
                    if (pick > 0.9)
                    {
                        float3 center = cell + 0.5 + (float3(Hash3(cell + 3.1), Hash3(cell + 5.7), Hash3(cell + 9.3)) - 0.5) * 0.5;
                        float r = length(normalize(center) - direction) / pixel;
                        float bright = (pick - 0.9) / 0.1;
                        sum += (0.05 + 1.7 * bright * bright * bright * bright * bright) * exp(-r * r * 1.5) * (0.8 + 0.2 * sin(_Time.y * 3.0 + pick * 900.0));
                    }
                }
                return sum;
            }

            // 해, 달, 별 (구름 뒤에 그림)
            float3 Bodies(float3 color, float3 direction, float pixel)
            {
                float3 sun = _SkySun.xyz;
                float3 moon = -sun;
                float exposure = _SkySun.w;
                float starry = smoothstep(-0.05, -0.2, sun.y);
                UNITY_BRANCH
                if (starry > 0.0)
                {
                    float3 fixedSky = mul((float3x3)_SkySpin, direction);
                    float across = dot(fixedSky, normalize(float3(0.3, 0.55, -0.78))) * 4.2;
                    float milky = exp(-across * across) * Clouds(fixedSky.xy * 5.0 + 3.0);
                    color += (Stars(fixedSky, pixel) * float3(0.9, 0.95, 1.1) * 0.16 + milky * float3(0.011, 0.012, 0.018)) * (exposure * starry * (1.0 - SkyDull()) * smoothstep(0.0, 0.16, max(direction.y, 0.0)));
                }
                UNITY_BRANCH
                if (dot(direction, moon) > 0.0 && moon.y > -0.03)
                {
                    float away = length(cross(direction, moon));
                    float3 side = normalize(cross(moon, float3(0, 1, 0)));
                    float2 face = float2(dot(direction, side), dot(direction, cross(side, moon))) / MOON_SIZE;
                    float disc = smoothstep(MOON_SIZE + pixel * 0.7, MOON_SIZE - pixel * 0.7, away);
                    float3 through = Through(0.1, max(moon.y, 0.0)) * exposure;
                    color = lerp(color, through * float3(1.0, 0.97, 0.9) * (0.55 + 0.5 * Clouds(face * 1.7 + 4.0)) * lerp(0.7, 0.42, starry), disc);
                    color += through * float3(0.55, 0.68, 1.0) * (exp(-away * 16.0) * 0.035 + exp(-away * 4.0) * 0.008) * starry;
                }
                UNITY_BRANCH
                if (dot(direction, sun) > 0.0 && sun.y > -0.03)
                    color += Through(0.1, max(direction.y, 0.0)) * (_SkyLight.w * 2.6 * smoothstep(SUN_SIZE + pixel, SUN_SIZE - pixel, length(cross(direction, sun))));
                return color;
            }

            // 지평선의 먼 숲: 나뭇잎 색으로 셈하고 먼 만큼 안개나 어둠에 묻음
            float3 Treeline(float3 direction, float direct)
            {
                float3 normal = normalize(float3(-direction.x, 0.3, -direction.z));
                float3 light = _SkyLightColor.rgb * (direct * max(dot(normal, _SkyLight.xyz), 0.0)) + lerp(_SkyAmbient.rgb, SkyGrey(), SkyDull()) * 0.75;
                float left = SkyLeft(direction, TREELINE_DISTANCE, _SkyGlow.w);
                return lerp(SkyVeil(direction), float3(0.033, 0.147, 0.033) * light, left);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                // 화면 한 점의 크기 (라디안)
                float pixel = abs(2.0 / (UNITY_MATRIX_P._m11 * _ScreenParams.y));
                float rise = max(direction.y, 0.0);
                float rain = _SkyWeather.x;
                float fog = _SkyWeather.y;
                float3 grey = SkyGrey();
                float mu = max(dot(direction, _SkyLight.xyz), 0.0);
                float direct = lerp(1.0, 0.05, rain) * lerp(1.0, 0.22, fog);

                // 땅이 끝나는 곳부터 지평선 조금 위까지는 먼 숲
                if (_Treeline > 0.0 && direction.y < _Treeline * (1.0 + 0.5 * Noise(float2(atan2(direction.z, direction.x) * 70.0, 3.0))))
                    return float4(Treeline(direction, direct), 1.0);

                // 맑은 하늘과 해·달·별
                float3 air = SkySoften(Scattered(direction, _SkyLight.xyz, _SkyLightColor.w) * _SkyLight.w + _SkyGlow.rgb * (1.0 + 1.2 * exp(-rise * 5.0)));
                float3 color = Bodies(air, direction, pixel);

                // 구름: 빛 쪽으로 조금 옮긴 자리의 두께로 그늘을 짐작함
                float2 place = direction.xz / (rise + 0.09) * 0.85 + _Time.y * float2(0.006, 0.0035);
                float gap = lerp(lerp(0.57, 0.16, rain), 0.36, fog * (1.0 - rain));
                float thick = Clouds(place);
                float cover = lerp(1.0 - exp(-3.2 * smoothstep(gap, gap + 0.3, thick) * smoothstep(0.015, 0.14, rise)), 1.0, rain);
                float ahead = Clouds(place + normalize(_SkyLight.xz + 1e-4) * (0.16 * (1.0 - _SkyLight.y)));
                float open = exp(-max(0.0, ahead - gap) * 3.4);
                float3 cloud = _SkyLightColor.rgb * ((0.10 + 0.55 * pow(mu, 10.0) * (1.0 - cover * 0.55) + 0.17 * open) * open * direct * 2.1) + _SkyAmbient.rgb * (0.55 + 0.5 * open);
                cloud *= lerp(1.0, 0.5 + 0.45 * (1.0 - smoothstep(0.3, 0.75, thick)), rain);
                cloud = lerp(cloud, grey * (0.55 + 0.75 * (1.0 - smoothstep(0.3, 0.8, thick))), rain * 0.9);
                color = lerp(air + (color - air) * (1.0 - cover), cloud, cover * lerp(0.96, 1.0, rain));

                // 비와 안개는 지평선부터 하늘을 묻음
                color = lerp(color, grey * 0.8, rain * exp(-rise * 9.0));
                float3 foggy = grey * lerp(1.0, 0.45, _SkyWeather.z) + _SkyLightColor.rgb * (0.05 * pow(mu, 24.0));
                color = lerp(color, foggy, max(fog * exp(-rise * 2.6) * 0.97, fog * 0.6));
                return float4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
