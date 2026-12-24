using UnityEngine;
using UnityEngine.Rendering;

namespace Mage
{
    // 빛줄기: 해가 낮을 때 나무 사이로 보이는 빛 (Packages의 URP Volumetric Fog. 땅을 비추는 조명의 그림자를 따라 안개를 밝힘). 해를 볼 때 앞을 덮지 않게 밝기에 한계를 둠
    public sealed partial class SkyController
    {
        /// <summary>모형의 빛줄기 진하기를 패키지 값으로 바꾸는 배율</summary>
        const float ShaftScale = 6.6f;

        /// <summary>빛줄기가 닿는 높이 (눈에서 위로 m. 여기까지 서서히 없어짐)</summary>
        const float ShaftHeight = 12f;

        /// <summary>물체 앞을 덮는 빛줄기 밝기의 한계</summary>
        const float ShaftLimit = 0.1f;

        /// <summary>하늘 앞을 덮는 빛줄기 밝기의 한계</summary>
        const float ShaftSkyLimit = 0.3f;

        /// <summary>전역 셰이더 값: 빛줄기 밝기의 한계 (물체 앞, 하늘 앞, 안 따르는 비율)</summary>
        static readonly int ShaftLimitId = Shader.PropertyToID("_VolumetricFogLimit");

        /// <summary>빛줄기 설정 (거리·칸 수·번짐은 프로필에. 인스펙터에서만 연결)</summary>
        [SerializeField] Volume _shafts;

        /// <summary>이 씬에서 바꾸는 빛줄기 값 (프로필 에셋은 안 건드림)</summary>
        VolumetricFogVolumeComponent _shaftFog;

        #region InitShafts - 이 씬에서 바꿀 빛줄기 값을 꺼냄
        void InitShafts()
        {
            if (!_shafts.profile.TryGet(out _shaftFog)) Debug.LogError("[Sky] 빛줄기 프로필에 Volumetric Fog가 없음. 빛줄기가 안 보임", this);
        }
        #endregion

        #region ApplyShafts - 빛줄기 진하기·빛·퍼짐·높이를 맞춤 (안개로 줄어든 햇빛과, 안개 낀 날 해가 낮을 때 서서히 켜느라 줄인 조명을 되돌려 곱함). 없을 때는 꺼서 그리지 않음
        /// <param name="look">하늘과 빛</param>
        void ApplyShafts(in SkySpec look)
        {
            if (_shaftFog == null) return;
            // 조명의 빛, 빛줄기 진하기
            float lamp = look.LampLight.maxColorComponent;
            float density = lamp > 0f ? look.Shafts / look.Direct * ShaftScale : 0f;
            _shaftFog.enabled.value = density > 0f;
            if (density <= 0f) return;
            _shaftFog.density.value = density;
            _shaftFog.tint.value = Color.white * Mathf.Lerp(1f, look.Light.maxColorComponent / lamp, look.Fog);
            _shaftFog.anisotropy.value = Mathf.Lerp(0.2f, 0.6f, _glare);
            _shaftFog.baseHeight.value = _eye.position.y;
            _shaftFog.maximumHeight.value = _eye.position.y + ShaftHeight;
            Shader.SetGlobalVector(ShaftLimitId, new Vector4(ShaftLimit, ShaftSkyLimit, _glare));
        }
        #endregion

        #region ClearShafts - 빛줄기를 끔 (땅속)
        void ClearShafts()
        {
            if (_shaftFog != null) _shaftFog.enabled.value = false;
        }
        #endregion
    }
}
