using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 멀리서도 보이는 밤 불빛 (모닥불·빛버섯): 불빛 둘레는 밤의 어둠에 안 묻히고 제 색으로 보이게 자리와 거리를 셰이더에 넣음 (Sky.hlsl의 SkyLit). 멀어지면 서서히 빼서, 아주 멀리서는 스스로 빛나는 불꽃과 갓만 보임
    public sealed partial class SkyController
    {
        /// <summary>한 번에 비추는 밤 불빛 최대 수 (Sky.hlsl의 SKY_NIGHT_LIGHTS와 같음). 가까운 것만 넣어서 이보다 많이 모이지 않음</summary>
        const int MaxNightLights = 8;

        /// <summary>불빛이 닿은 땅과 적이 안 보이기 시작하는 거리와 다 안 보이는 거리 (m, 임시)</summary>
        const float NightLightNear = 110f, NightLightFar = 150f;

        /// <summary>전역 셰이더 값: 밤 불빛 수, 자리와 제 색으로 보이는 거리, 켜진 정도</summary>
        static readonly int NightLightCountId = Shader.PropertyToID("_SkyNightLightCount"), NightLightsId = Shader.PropertyToID("_SkyNightLights"), NightLightPowersId = Shader.PropertyToID("_SkyNightLightPowers");

        /// <summary>밤 불빛의 자리와 거리 (매 프레임 다시 씀)</summary>
        readonly Vector4[] _nightLightPoints = new Vector4[MaxNightLights];

        /// <summary>밤 불빛이 켜진 정도 (매 프레임 다시 씀)</summary>
        readonly float[] _nightLightPowers = new float[MaxNightLights];

        /// <summary>켜진 밤 불빛 (밤 불빛 캡슐의 목록. 안 받았으면 null)</summary>
        IReadOnlyList<NightLightView> _nightLights;

        /// <summary>그 불빛들의 세기를 묻는 함수</summary>
        Func<float> _nightLightPower;

        #region SetNightLights - 켜진 밤 불빛 목록과 그 세기를 묻는 함수를 받음 (목록이 바뀌면 그대로 따라감)
        /// <param name="lights">켜진 밤 불빛</param>
        /// <param name="power">세기를 묻는 함수 (0 = 꺼짐, 1 = 다 켜짐)</param>
        public void SetNightLights(IReadOnlyList<NightLightView> lights, Func<float> power)
        {
            _nightLights = lights;
            _nightLightPower = power;
        }
        #endregion

        #region ApplyNightLights - 가까운 밤 불빛의 자리·거리·켜진 정도를 셰이더에 넣음
        void ApplyNightLights()
        {
            // 넣은 수
            int count = 0;
            for (int i = 0; _nightLights != null && i < _nightLights.Count && count < MaxNightLights; i++)
            {
                // 이 불빛이 켜진 정도 (멀면 0)
                NightLightView light = _nightLights[i];
                float power = Mathf.Clamp01(_nightLightPower()) * Mathf.InverseLerp(NightLightFar, NightLightNear, Vector3.Distance(light.transform.position, _eye.position));
                if (power <= 0f) continue;
                _nightLightPoints[count] = With(light.transform.position, light.Range);
                _nightLightPowers[count++] = power;
            }
            Shader.SetGlobalInteger(NightLightCountId, count);
            Shader.SetGlobalVectorArray(NightLightsId, _nightLightPoints);
            Shader.SetGlobalFloatArray(NightLightPowersId, _nightLightPowers);
        }
        #endregion
    }
}
