using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>밤 불빛 캡슐 (씬의 NightLights 오브젝트): 오크 야영지의 모닥불과 빛버섯이 해가 지면 켜지고 해가 뜨면 꺼짐. 모닥불은 켤 때 그 야영지에 산 오크가 있어야 붙고, 불이 일렁임. 비가 와도 그대로 (임시). 빛의 세기는 받은 화면 밝기를 따라가고, 켜진 불빛 목록은 멀리서도 보이게 할 때 씀</summary>
    public sealed partial class NightLightController : MonoBehaviour
    {
        /// <summary>다 켜지거나 다 꺼지기까지 (초, 임시)</summary>
        const float FadeSeconds = 4f;

        /// <summary>스스로 빛나는 재질의 색</summary>
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>밤 불빛 (NightLights 자식. 인스펙터에서만 연결)</summary>
        [SerializeField] NightLightView[] _lights;

        /// <summary>밤 불빛의 세기 (0 = 끔, 1 = 정한 만큼)</summary>
        [SerializeField, Min(0f)] float _strength = 1f;

        /// <summary>켜진 불빛 (꺼지는 중인 것도)</summary>
        readonly List<NightLightView> _lit = new();

        /// <summary>불빛마다 프리팹에 적힌 빛의 세기</summary>
        readonly Dictionary<NightLightView, float> _intensities = new();

        /// <summary>스스로 빛나는 것에 색을 넣을 때 쓰는 묶음</summary>
        MaterialPropertyBlock _block;

        /// <summary>해가 떠 있는지 묻는 함수 (Init 전엔 null: 아무것도 안 함)</summary>
        Func<bool> _isSunUp;

        /// <summary>그 자리의 무리에 산 적이 있는지 묻는 함수</summary>
        Func<string, bool> _hasAlive;

        /// <summary>빛에 곱하는 화면 밝기 (1 = 프리팹에 적힌 세기)</summary>
        float _exposure = 1f;

        /// <summary>켜진 정도 (0~1. 모든 불빛이 같이 켜지고 꺼짐)</summary>
        float _fade;

        /// <summary>지금 켤 때인지 (해가 졌는지)</summary>
        bool _isDark;

        /// <summary>켜진 밤 불빛 (목록이 바뀌면 그대로 따라감)</summary>
        public IReadOnlyList<NightLightView> Lit => _lit;

        /// <summary>켜진 불빛들의 세기 (0 = 꺼짐, 1 = 다 켜짐. 켜지고 꺼지는 동안 그 사이)</summary>
        public float Power => _fade * _strength;

        #region Init - 해와 무리를 묻는 함수를 받고 지금 때에 맞게 켬 (들어올 때는 천천히 안 바뀜)
        /// <param name="isSunUp">해가 떠 있는지 묻는 함수</param>
        /// <param name="hasAlive">그 자리의 무리에 산 적이 있는지 묻는 함수</param>
        public void Init(Func<bool> isSunUp, Func<string, bool> hasAlive)
        {
            _isSunUp = isSunUp ?? throw new ArgumentNullException(nameof(isSunUp));
            _hasAlive = hasAlive ?? throw new ArgumentNullException(nameof(hasAlive));
            _block = new MaterialPropertyBlock();
            foreach (NightLightView light in _lights) _intensities[light] = light.Light.intensity;
            _isDark = !_isSunUp();
            if (!_isDark) return;
            _fade = 1f;
            Kindle();
            Shine();
        }
        #endregion

        #region SetExposure - 화면 밝기가 바뀜: 켜진 빛을 거기에 맞춤 (횃불과 같음)
        /// <param name="exposure">화면 밝기 배율</param>
        public void SetExposure(float exposure) => _exposure = exposure;
        #endregion

        #region Update - 해가 지면 켜고 뜨면 끔. 켜진 동안 일렁임
        void Update()
        {
            if (_isSunUp == null) return;
            // 해가 졌는지
            bool dark = !_isSunUp();
            if (dark && !_isDark) Kindle();
            _isDark = dark;
            if (_lit.Count == 0) return;
            _fade = Mathf.MoveTowards(_fade, dark ? 1f : 0f, Time.deltaTime / FadeSeconds);
            Shine();
            if (_fade <= 0f) PutOut();
        }
        #endregion

        #region Kindle - 꺼지는 중이던 불빛이 있으면 끄고, 빛버섯과 산 오크가 있는 야영지의 모닥불을 켬
        void Kindle()
        {
            PutOut();
            foreach (NightLightView light in _lights)
            {
                if (light.Camp != null && !_hasAlive(light.Camp.Id)) continue;
                light.Glow.SetActive(true);
                _lit.Add(light);
            }
        }
        #endregion

        #region PutOut - 켜진 불빛을 다 끔
        void PutOut()
        {
            foreach (NightLightView light in _lit) light.Glow.SetActive(false);
            _lit.Clear();
        }
        #endregion

        #region Shine - 켜진 불빛마다 켜진 정도만큼 빛의 세기와 빛나는 색을 맞춤. 불꽃은 일렁임
        void Shine()
        {
            foreach (NightLightView light in _lit)
            {
                // 일렁이는 불의 밝기 (자리마다 다른 때)
                float flicker = light.Flame != null ? Flicker(Time.time + light.transform.position.x) : 1f;
                light.Light.intensity = _intensities[light] * _exposure * Power * flicker;
                if (light.Flame != null) light.Flame.localScale = new Vector3(1f, flicker * flicker, 1f);
                foreach (Renderer shine in light.Shines)
                {
                    _block.SetColor(BaseColorId, shine.sharedMaterial.GetColor(BaseColorId) * Mathf.Clamp01(Power));
                    shine.SetPropertyBlock(_block);
                }
            }
        }
        #endregion

        #region Flicker - 일렁이는 불의 밝기 (0.7~1.05쯤)
        /// <param name="time">시각 (초)</param>
        static float Flicker(float time) => 0.88f + 0.12f * Mathf.Sin(9.1f * time) * Mathf.Sin(5.3f * time + 1f) + 0.05f * Mathf.Sin(23f * time);
        #endregion
    }
}
