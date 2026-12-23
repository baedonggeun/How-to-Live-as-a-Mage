using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    /// <summary>하늘 캡슐 (Sky 프리팹 루트. 새 씬에는 프리팹을 놓고 화면 참조에 이으면 됨): 그날 시각과 날씨를 물어 하늘 모습을 정하고, 해·달 빛·주변광·하늘 반사·하늘 덮개·안개·빗줄기에 입힘 (맑은 낮은 씬의 원래 모습 그대로). 땅속이면 시각·날씨와 상관없이 맑은 낮의 밝기. 밤의 검은 윤곽은 SkyController.Silhouette.cs</summary>
    public sealed partial class SkyController : MonoBehaviour
    {
        /// <summary>하늘 덮개 셰이더 속성: 위쪽 색</summary>
        static readonly int TopId = Shader.PropertyToID("_Top");

        /// <summary>하늘 덮개 셰이더 속성: 지평선 색</summary>
        static readonly int HorizonId = Shader.PropertyToID("_Horizon");

        /// <summary>하늘 덮개 셰이더 속성: 덮는 정도</summary>
        static readonly int CoverId = Shader.PropertyToID("_Cover");

        /// <summary>해·달 빛 (방향 조명. 높이만 바꾸고 있는 쪽은 프리팹 그대로. 인스펙터에서만 연결)</summary>
        [SerializeField] Light _light;

        /// <summary>하늘 덮개 (SkyCover 재질을 입힌 구. 인스펙터에서만 연결)</summary>
        [SerializeField] Renderer _cover;

        /// <summary>빗줄기 (초당 개수는 비가 다 올 때 값. 인스펙터에서만 연결)</summary>
        [SerializeField] ParticleSystem _rain;

        /// <summary>눈을 따라다니는 묶음 (하늘 덮개·빗줄기. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _follow;

        /// <summary>낮 모습 (씬의 원래 모습과 같게)</summary>
        [SerializeField] SkySpec _day;

        /// <summary>저녁 한가운데 모습</summary>
        [SerializeField] SkySpec _evening;

        /// <summary>밤 모습</summary>
        [SerializeField] SkySpec _night;

        /// <summary>새벽 한가운데 모습</summary>
        [SerializeField] SkySpec _dawn;

        /// <summary>비가 겹치는 것</summary>
        [SerializeField] SkyWeatherEntry _rainy;

        /// <summary>안개가 겹치는 것</summary>
        [SerializeField] SkyWeatherEntry _foggy;

        /// <summary>날씨가 바뀔 때 다 바뀌기까지 (초)</summary>
        [SerializeField, Min(0.1f)] float _weatherSeconds = 20f;

        /// <summary>플레이어 눈 (빗줄기가 따라다님)</summary>
        Transform _eye;

        /// <summary>그날 흐른 시간(초)을 묻는 함수 (Init 전엔 null: 아무것도 안 함)</summary>
        Func<float> _timeOfDay;

        /// <summary>오늘 날씨를 묻는 함수</summary>
        Func<Weather> _weather;

        /// <summary>눈이 땅속(던전 안)인지 묻는 함수</summary>
        Func<bool> _isUnderground;

        /// <summary>씬의 원래 주변광</summary>
        SphericalHarmonicsL2 _ambient;

        /// <summary>해·달이 있는 쪽 (도, 프리팹의 조명 방향)</summary>
        float _yaw;

        /// <summary>비가 겹친 정도 (0~1)</summary>
        float _rainWeight;

        /// <summary>안개가 겹친 정도 (0~1)</summary>
        float _fogWeight;

        /// <summary>비가 다 올 때 빗줄기 초당 개수</summary>
        float _rainRate;

        /// <summary>하늘 덮개 색 칠하기</summary>
        MaterialPropertyBlock _block;

        #region Init - 눈, 시각·날씨·땅속인지 묻는 함수를 받고 지금 모습을 바로 입힘 (들어올 때는 천천히 안 바뀜)
        /// <param name="eye">플레이어 눈</param>
        /// <param name="timeOfDay">그날 흐른 시간(초)을 묻는 함수</param>
        /// <param name="weather">오늘 날씨를 묻는 함수</param>
        /// <param name="isUnderground">눈이 땅속(던전 안)인지 묻는 함수</param>
        public void Init(Transform eye, Func<float> timeOfDay, Func<Weather> weather, Func<bool> isUnderground)
        {
            _eye = eye != null ? eye : throw new ArgumentNullException(nameof(eye));
            _timeOfDay = timeOfDay ?? throw new ArgumentNullException(nameof(timeOfDay));
            _weather = weather ?? throw new ArgumentNullException(nameof(weather));
            _isUnderground = isUnderground ?? throw new ArgumentNullException(nameof(isUnderground));
            _yaw = _light.transform.eulerAngles.y;
            _ambient = RenderSettings.ambientProbe;
            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            _rainRate = _rain.emission.rateOverTimeMultiplier;
            _block = new MaterialPropertyBlock();
            _rainWeight = Target(Weather.Rain);
            _fogWeight = Target(Weather.Fog);
            Apply(Look());
        }
        #endregion

        #region LateUpdate - 날씨를 천천히 바꾸고 지금 모습을 입힘 (멈췄으면 그대로)
        void LateUpdate()
        {
            if (_timeOfDay == null) return;
            // 이번 프레임에 날씨가 바뀌는 정도
            float step = Time.deltaTime / _weatherSeconds;
            _rainWeight = Mathf.MoveTowards(_rainWeight, Target(Weather.Rain), step);
            _fogWeight = Mathf.MoveTowards(_fogWeight, Target(Weather.Fog), step);
            Apply(Look());
        }
        #endregion

        #region OnDisable - 씬을 넘어 남는 전역 값(밤의 윤곽)을 비움. 주변광·안개는 씬마다 따로라 안 되돌림
        void OnDisable() => ClearSilhouette();
        #endregion

        #region Target - 오늘 날씨가 그 날씨면 1, 아니면 0
        /// <param name="weather">날씨</param>
        float Target(Weather weather) => _weather() == weather ? 1f : 0f;
        #endregion

        #region Look - 지금 하늘 모습: 땅속이면 낮 그대로, 아니면 시각의 하늘에 비·안개를 겹침
        SkySpec Look()
        {
            if (_isUnderground()) return _day;
            // 맑을 때 모습
            SkySpec look = SkyCalculator.At(_timeOfDay(), _day, _evening, _night, _dawn);
            look = SkyCalculator.Over(look, _rainy, _rainWeight);
            return SkyCalculator.Over(look, _foggy, _fogWeight);
        }
        #endregion

        #region Apply - 하늘 모습을 빛·주변광·하늘 반사·하늘 덮개·안개·빗줄기·밤의 윤곽에 입힘
        /// <param name="look">하늘 모습</param>
        void Apply(in SkySpec look)
        {
            _follow.position = _eye.position;
            _light.transform.rotation = Quaternion.Euler(look.LightHeight, _yaw, 0f);
            _light.color = look.LightColor;
            _light.intensity = look.LightPower;
            RenderSettings.ambientProbe = Tint(_ambient, look.Ambient);
            RenderSettings.reflectionIntensity = look.Reflection;
            RenderSettings.fog = look.Fog > 0f;
            RenderSettings.fogDensity = look.Fog;
            RenderSettings.fogColor = look.Horizon;
            _cover.enabled = look.Cover > 0f;
            _block.SetColor(TopId, look.Top);
            _block.SetColor(HorizonId, look.Horizon);
            _block.SetFloat(CoverId, look.Cover);
            _cover.SetPropertyBlock(_block);
            ApplyRain(look);
            ApplySilhouette(look.Night);
        }
        #endregion

        #region ApplyRain - 비가 오면 빗줄기를 켜고 개수와 밝기를 맞춤, 안 오면 끔
        /// <param name="look">하늘 모습</param>
        void ApplyRain(in SkySpec look)
        {
            // 비가 오는지
            bool raining = look.Rain > 0f;
            if (_rain.gameObject.activeSelf != raining) _rain.gameObject.SetActive(raining);
            if (!raining) return;
            // 초당 개수
            ParticleSystem.EmissionModule emission = _rain.emission;
            emission.rateOverTimeMultiplier = _rainRate * look.Rain;
            // 새 빗줄기 색 (어두울수록 어둡게, 투명도는 프리팹 그대로)
            ParticleSystem.MainModule main = _rain.main;
            main.startColor = new Color(look.Brightness, look.Brightness, look.Brightness, main.startColor.color.a);
        }
        #endregion

        #region Tint - 주변광에 색을 곱함
        /// <param name="probe">원래 주변광</param>
        /// <param name="tint">곱할 색 (값을 그대로 곱함)</param>
        static SphericalHarmonicsL2 Tint(SphericalHarmonicsL2 probe, Color tint)
        {
            for (int channel = 0; channel < 3; channel++)
                for (int i = 0; i < 9; i++) probe[channel, i] *= tint[channel];
            return probe;
        }
        #endregion
    }
}
