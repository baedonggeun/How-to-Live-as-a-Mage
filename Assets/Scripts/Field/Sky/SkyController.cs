using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>하늘 캡슐 (Sky 프리팹 루트. 새 씬에는 프리팹을 놓고 화면 참조에 이으면 됨): 그날 시각과 날씨를 물어 하늘과 빛을 셈하고(SkyCalculator), 해·달 빛과 그림자, 주변광, 하늘 반사, 빗줄기에 입힘. 땅속이면 시각·날씨와 상관없이 프리팹에 적힌 조명과 씬의 원래 주변광 그대로. 셰이더에 넣는 값은 SkyController.Screen.cs, 빛줄기는 SkyController.Shafts.cs, 해를 볼 때 앞면을 비추는 빛은 SkyController.Fill.cs, 밤의 검은 윤곽은 SkyController.Silhouette.cs, 안개는 SkyController.Fog.cs, 구름 그림자는 SkyController.Clouds.cs, 꽃가루와 반딧불이는 SkyController.Motes.cs, 빛 번짐과 화면 가장자리는 SkyController.Post.cs, 멀리서도 보이는 밤 불빛은 SkyController.NightLights.cs</summary>
    public sealed partial class SkyController : MonoBehaviour
    {
        /// <summary>물건에 비치는 하늘의 세기 = 하늘빛 밝기 × 이 값 (씬의 하늘 반사는 낮 하늘이라 어두울수록 줄임)</summary>
        const float ReflectionScale = 1.5f;

        /// <summary>빗줄기 밝기 = 흐린 하늘 밝기 × 이 값</summary>
        const float RainLevel = 1.5f;

        /// <summary>땅을 비추는 해·달 빛 (방향 조명. 그림자는 바깥에서만 켬. 프리팹에 적힌 방향·색·세기는 땅속의 빛. 인스펙터에서만 연결)</summary>
        [SerializeField] Light _light;

        /// <summary>빗줄기 (초당 개수는 비가 다 올 때 값. 인스펙터에서만 연결)</summary>
        [SerializeField] ParticleSystem _rain;

        /// <summary>눈을 따라다니는 묶음 (빗줄기. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _follow;

        /// <summary>하늘 재질 (Sky 셰이더. 들어올 때 씬의 하늘로 씀)</summary>
        [SerializeField] Material _skybox;

        /// <summary>해를 볼 때 남기는 눈부심 (기획 시작값. 1 = 안 줄임)</summary>
        [SerializeField, Range(0f, 1f)] float _glare = 0.15f;

        /// <summary>밤의 밝기에 곱하는 배율 (1 = 정한 밝기)</summary>
        [SerializeField, Min(0f)] float _nightPower = 1f;

        /// <summary>보조광의 세기 (0 = 끔, 1 = 정한 만큼)</summary>
        [SerializeField, Min(0f)] float _bounceStrength = 1f;

        /// <summary>날씨가 바뀔 때 다 바뀌기까지 (초)</summary>
        [SerializeField, Min(0.1f)] float _weatherSeconds = 20f;

        /// <summary>플레이어 눈 (빗줄기가 따라다니고, 보는 쪽으로 눈부심을 줄임)</summary>
        Transform _eye;

        /// <summary>그날 흐른 시간(초)을 묻는 함수 (Init 전엔 null: 아무것도 안 함)</summary>
        Func<float> _timeOfDay;

        /// <summary>오늘 날씨를 묻는 함수</summary>
        Func<Weather> _weather;

        /// <summary>눈이 땅속(던전 안)인지 묻는 함수</summary>
        Func<bool> _isUnderground;

        /// <summary>땅속의 주변광 (씬의 원래 주변광)</summary>
        SphericalHarmonicsL2 _caveAmbient;

        /// <summary>땅속에서 물건에 비치는 하늘의 세기 (씬의 원래 값)</summary>
        float _caveReflection;

        /// <summary>땅속의 빛 방향 (프리팹에 적힌 값)</summary>
        Quaternion _caveTurn;

        /// <summary>땅속의 빛 색 (프리팹에 적힌 값)</summary>
        Color _caveColor;

        /// <summary>땅속의 빛 세기 (프리팹에 적힌 값)</summary>
        float _cavePower;

        /// <summary>비가 겹친 정도 (0~1)</summary>
        float _rainWeight;

        /// <summary>안개가 겹친 정도 (0~1)</summary>
        float _fogWeight;

        /// <summary>비가 다 올 때 빗줄기 초당 개수</summary>
        float _rainRate;

        /// <summary>마지막으로 알린 화면 밝기</summary>
        float _exposure;

        /// <summary>화면 밝기 배율이 바뀜 (땅속이면 1. 횃불처럼 바깥에서 켜는 빛에 곱함. Init에서 처음 알림)</summary>
        public event Action<float> ExposureChanged;

        #region Init - 눈, 지형, 떠다니는 것이 있는 땅인지·시각·날씨·땅속인지 묻는 함수를 받고 지금 하늘을 바로 입힘 (들어올 때는 천천히 안 바뀜)
        /// <param name="eye">플레이어 눈 (카메라)</param>
        /// <param name="terrains">지형 (없는 씬이면 비어 있음)</param>
        /// <param name="hasMotes">꽃가루와 반딧불이가 떠다니는 땅인지 묻는 함수 (들어올 때 한 번 훑음)</param>
        /// <param name="timeOfDay">그날 흐른 시간(초)을 묻는 함수</param>
        /// <param name="weather">오늘 날씨를 묻는 함수</param>
        /// <param name="isUnderground">눈이 땅속(던전 안)인지 묻는 함수</param>
        public void Init(Transform eye, IReadOnlyList<Terrain> terrains, Func<Vector3, bool> hasMotes, Func<float> timeOfDay, Func<Weather> weather, Func<bool> isUnderground)
        {
            _eye = eye != null ? eye : throw new ArgumentNullException(nameof(eye));
            _timeOfDay = timeOfDay ?? throw new ArgumentNullException(nameof(timeOfDay));
            _weather = weather ?? throw new ArgumentNullException(nameof(weather));
            _isUnderground = isUnderground ?? throw new ArgumentNullException(nameof(isUnderground));
            _caveAmbient = RenderSettings.ambientProbe;
            _caveReflection = RenderSettings.reflectionIntensity;
            _caveTurn = _light.transform.rotation;
            _caveColor = _light.color;
            _cavePower = _light.intensity;
            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.skybox = _skybox;
            RenderSettings.sun = _light;
            _rainRate = _rain.emission.rateOverTimeMultiplier;
            InitShafts();
            InitFog(terrains);
            InitClouds();
            InitMotes(hasMotes);
            InitPost();
            _rainWeight = Target(Weather.Rain);
            _fogWeight = Target(Weather.Fog);
            Apply();
        }
        #endregion

        #region LateUpdate - 날씨를 천천히 바꾸고 지금 하늘을 입힘 (멈췄으면 그대로)
        void LateUpdate()
        {
            if (_timeOfDay == null) return;
            // 이번 프레임에 날씨가 바뀌는 정도
            float step = Time.deltaTime / _weatherSeconds;
            _rainWeight = Mathf.MoveTowards(_rainWeight, Target(Weather.Rain), step);
            _fogWeight = Mathf.MoveTowards(_fogWeight, Target(Weather.Fog), step);
            Apply();
        }
        #endregion

        #region OnDisable - 씬을 넘어 남는 셰이더 값(화면 마무리·밤의 윤곽)을 비움. 주변광·하늘은 씬마다 따로라 안 되돌림
        void OnDisable()
        {
            ClearScreen();
            ClearSilhouette();
        }
        #endregion

        #region OnDestroy - 만든 땅 높이 지도와 구름 무늬와 떠다니는 땅 지도를 지움
        void OnDestroy()
        {
            Destroy(_groundMap);
            Destroy(_cloudMap);
            Destroy(_moteLand);
        }
        #endregion

        #region Target - 오늘 날씨가 그 날씨면 1, 아니면 0
        /// <param name="weather">날씨</param>
        float Target(Weather weather) => _weather() == weather ? 1f : 0f;
        #endregion

        #region Apply - 땅속이면 땅속의 빛, 아니면 지금 시각·날씨의 하늘을 입힘
        void Apply()
        {
            _follow.position = _eye.position;
            if (_isUnderground()) ApplyUnderground();
            else ApplySky(SkyCalculator.At(_timeOfDay(), _rainWeight, _fogWeight, _nightPower));
        }
        #endregion

        #region ApplySky - 바깥 하늘을 해·달 빛과 그림자, 주변광과 보조광, 하늘 반사, 빗줄기, 셰이더, 안개, 빛줄기, 구름 그림자, 떠다니는 것, 카메라 후처리, 밤의 윤곽과 불빛에 입힘
        /// <param name="look">하늘과 빛</param>
        void ApplySky(in SkySpec look)
        {
            // 해를 볼 때 그늘진 앞면에 비출 노을빛
            Color fill = SkyCalculator.Fill(look, _eye.forward, _glare);
            _light.transform.rotation = Quaternion.LookRotation(-look.LampFrom);
            _light.shadows = LightShadows.Soft;
            _light.shadowStrength = look.Shadow;
            Paint(_light, look.LampLight * look.Direct);
            // 위아래의 그늘 빛과 보조광, 그 위에 노을빛
            SphericalHarmonicsL2 ambient = SkyCalculator.Bounced(SkyCalculator.Probe(look.Above, look.Below), look, _bounceStrength);
            ambient.AddAmbientLight(fill * FillAmbient);
            RenderSettings.ambientProbe = ambient;
            RenderSettings.reflectionIntensity = Mathf.Clamp01(look.SkyLevel * ReflectionScale);
            ApplyFill(fill);
            ApplyRain(look.Rain, SkyCalculator.Tone(look.SkyLevel * RainLevel));
            ApplyScreen(look);
            ApplyFog(look);
            ApplyShafts(look);
            ApplyClouds(look);
            ApplyMotes(look);
            ApplyPost(look);
            ApplySilhouette(look.Night);
            ApplyNightLights();
            SetExposure(look.Exposure);
        }
        #endregion

        #region ApplyUnderground - 땅속: 프리팹에 적힌 조명과 씬의 원래 주변광으로 되돌리고, 바깥 하늘에서 오는 것은 다 끔
        void ApplyUnderground()
        {
            _light.transform.rotation = _caveTurn;
            _light.shadows = LightShadows.None;
            _light.color = _caveColor;
            _light.intensity = _cavePower;
            RenderSettings.ambientProbe = _caveAmbient;
            RenderSettings.reflectionIntensity = _caveReflection;
            ApplyFill(Color.clear);
            ApplyRain(0f, 0f);
            ClearScreen();
            ClearShafts();
            ClearPost();
            if (_cloudAmount > 0f) DrawClouds(0f);
            ApplySilhouette(0f);
            SetExposure(1f);
        }
        #endregion

        #region SetExposure - 화면 밝기가 바뀌었으면 알림
        /// <param name="exposure">화면 밝기 배율</param>
        void SetExposure(float exposure)
        {
            if (Mathf.Approximately(_exposure, exposure)) return;
            _exposure = exposure;
            ExposureChanged?.Invoke(exposure);
        }
        #endregion

        #region ApplyRain - 비가 오면 빗줄기를 켜고 개수와 밝기를 맞춤, 안 오면 끔
        /// <param name="rain">비 (0~1)</param>
        /// <param name="level">빗줄기 밝기 (선형)</param>
        void ApplyRain(float rain, float level)
        {
            // 비가 오는지
            bool raining = rain > 0f;
            if (_rain.gameObject.activeSelf != raining) _rain.gameObject.SetActive(raining);
            if (!raining) return;
            // 초당 개수
            ParticleSystem.EmissionModule emission = _rain.emission;
            emission.rateOverTimeMultiplier = _rainRate * rain;
            // 새 빗줄기 색 (어두울수록 어둡게, 투명도는 프리팹 그대로)
            ParticleSystem.MainModule main = _rain.main;
            float shade = Mathf.LinearToGammaSpace(level);
            main.startColor = new Color(shade, shade, shade, main.startColor.color.a);
        }
        #endregion

        #region Paint - 조명에 선형 색을 넣음 (세기 = 가장 밝은 색, 조명 색은 그 비율)
        /// <param name="light">조명</param>
        /// <param name="color">빛의 색과 세기 (선형)</param>
        static void Paint(Light light, Color color)
        {
            // 빛의 세기
            float power = color.maxColorComponent;
            light.intensity = power;
            if (power > 0f) light.color = new Color(color.r / power, color.g / power, color.b / power).gamma;
        }
        #endregion
    }
}
