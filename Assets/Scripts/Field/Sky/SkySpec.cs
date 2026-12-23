using System;
using UnityEngine;

namespace Mage
{
    /// <summary>하늘 모습 하나: 해·달 빛, 주변광, 하늘 반사, 기본 하늘을 덮는 색, 안개, 빗줄기, 밤의 윤곽. 때마다 하나씩 Sky 프리팹에 적어 두고, SkyCalculator가 시각과 날씨에 맞춰 섞음</summary>
    [Serializable]
    public struct SkySpec
    {
        /// <summary>해·달의 높이 (도, 0 = 지평선, 90 = 머리 위)</summary>
        [Range(0f, 90f)] public float LightHeight;

        /// <summary>해·달 빛의 색</summary>
        public Color LightColor;

        /// <summary>해·달 빛의 세기</summary>
        [Min(0f)] public float LightPower;

        /// <summary>주변광에 곱하는 색 (값을 그대로 곱함. 흰색 = 씬 그대로)</summary>
        public Color Ambient;

        /// <summary>물건에 비치는 하늘의 세기 (1 = 씬 그대로)</summary>
        [Range(0f, 1f)] public float Reflection;

        /// <summary>덮는 하늘의 위쪽 색</summary>
        public Color Top;

        /// <summary>덮는 하늘의 지평선 색 (안개도 이 색)</summary>
        public Color Horizon;

        /// <summary>기본 하늘을 덮는 정도 (0 = 기본 하늘 그대로, 1 = 다 덮음)</summary>
        [Range(0f, 1f)] public float Cover;

        /// <summary>흐린 하늘·안개·빗줄기 색에 곱하는 밝기 (낮 1)</summary>
        [Range(0f, 1f)] public float Brightness;

        /// <summary>안개 진하기 (0 = 없음)</summary>
        [Min(0f)] public float Fog;

        /// <summary>빗줄기 (0 = 안 옴, 1 = 다 옴)</summary>
        [Range(0f, 1f)] public float Rain;

        /// <summary>적이 검은 윤곽으로 보이는 정도 (0 = 제 색, 1 = 새까맘). 0보다 크면 떠 있는 것이 달</summary>
        [Range(0f, 1f)] public float Night;
    }
}
