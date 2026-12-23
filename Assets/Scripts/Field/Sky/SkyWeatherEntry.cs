using System;
using UnityEngine;

namespace Mage
{
    /// <summary>날씨 하나가 하늘 모습에 겹치는 것: 흐린 하늘색, 빛과 주변광을 줄이는 배율, 안개, 빗줄기 (비·안개마다 하나씩 Sky 프리팹에 적어 둠. 맑음은 겹치는 것이 없음)</summary>
    [Serializable]
    public struct SkyWeatherEntry
    {
        /// <summary>흐린 하늘의 위쪽 색 (낮 기준, 때마다 밝기를 곱함)</summary>
        public Color Top;

        /// <summary>흐린 하늘의 지평선 색 (안개도 이 색. 낮 기준, 때마다 밝기를 곱함)</summary>
        public Color Horizon;

        /// <summary>해·달 빛 배율</summary>
        [Range(0f, 1f)] public float LightScale;

        /// <summary>주변광·하늘 반사 배율</summary>
        [Range(0f, 1f)] public float AmbientScale;

        /// <summary>안개 진하기</summary>
        [Min(0f)] public float Fog;

        /// <summary>빗줄기 (0~1)</summary>
        [Range(0f, 1f)] public float Rain;
    }
}
