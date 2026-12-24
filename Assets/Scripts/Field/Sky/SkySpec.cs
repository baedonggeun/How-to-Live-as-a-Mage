using UnityEngine;

namespace Mage
{
    /// <summary>한 순간의 하늘과 빛: SkyCalculator가 그날 시각과 날씨로 셈하고, SkyController가 빛·주변광·셰이더에 입힘 (저장 안 함). 색은 모두 선형 값이고 화면 밝기 배율(Exposure)을 이미 곱해 둠</summary>
    public struct SkySpec
    {
        /// <summary>해가 있는 쪽 (x 동쪽, y 위, z 북쪽). 달은 정확히 반대편</summary>
        public Vector3 Sun;

        /// <summary>해 높이 (도, 0 = 지평선, 음수 = 짐)</summary>
        public float SunHeight;

        /// <summary>해가 하늘을 돈 각도 (도). 별 하늘도 같이 돎</summary>
        public float Turn;

        /// <summary>지금 비추는 해나 달이 하늘에 보이는 쪽 (하늘색·구름·물에 비친 해가 따름)</summary>
        public Vector3 LightFrom;

        /// <summary>거기서 오는 해·달빛 (비구름·안개에 가리기 전)</summary>
        public Color Light;

        /// <summary>땅을 비추고 그림자를 만드는 조명이 있는 쪽 (해·달과 같은 방위, 30도 아래로 안 내려감)</summary>
        public Vector3 LampFrom;

        /// <summary>그 조명의 빛 (비구름·안개에 가리기 전)</summary>
        public Color LampLight;

        /// <summary>그림자가 그 빛을 가리는 비율 (0~1)</summary>
        public float Shadow;

        /// <summary>해·달빛이 비구름·안개를 뚫고 땅에 닿는 비율 (0~1)</summary>
        public float Direct;

        /// <summary>하늘에서 내려오는 빛 (맑을 때. 구름이 받는 빛)</summary>
        public Color Sky;

        /// <summary>하늘에서 내려오는 빛의 밝기 (흐린 하늘·안개·빗줄기의 회색이 이만큼 밝음)</summary>
        public float SkyLevel;

        /// <summary>위를 보는 면에 닿는 주변광</summary>
        public Color Above;

        /// <summary>아래를 보는 면에 닿는 주변광 (땅에서 튀어 오르는 빛)</summary>
        public Color Below;

        /// <summary>공기가 흩뿌리는 빛의 세기 (하늘색 계산에 곱함)</summary>
        public float Scatter;

        /// <summary>공기 중 먼지 배율 (1 = 맑음. 비·안개면 뿌예짐)</summary>
        public float Dust;

        /// <summary>해·달이 없어도 남는 밤하늘 빛</summary>
        public Color Glow;

        /// <summary>화면 밝기 배율 (어두워지면 눈이 익는 것처럼 밝혀 줌. 다른 색에 이미 곱해 둠)</summary>
        public float Exposure;

        /// <summary>밤이 된 정도 (0 = 낮, 1 = 밤). 적이 검은 윤곽으로 보이는 정도도 이만큼</summary>
        public float Night;

        /// <summary>비 (0~1)</summary>
        public float Rain;

        /// <summary>안개 (0~1)</summary>
        public float Fog;

        /// <summary>빛줄기 진하기 (0 = 없음)</summary>
        public float Shafts;

        /// <summary>구름 그늘이 지는 정도 (0 = 없음, 1 = 맑은 낮)</summary>
        public float Cloudy;

        /// <summary>먼 곳 안개가 가장 짙을 때 덮는 비율 (0~1)</summary>
        public float Haze;

        /// <summary>땅에 깔린 낮은 안개가 가장 짙을 때 덮는 비율 (0~1)</summary>
        public float Mist;

        /// <summary>낮은 안개가 어느 쪽에서나 내는 빛 (여기에 그쪽 하늘색이 더해짐)</summary>
        public Color MistLight;

        /// <summary>낮은 안개가 해·달 쪽에서 더 내는 빛</summary>
        public Color MistGlow;

        /// <summary>꽃가루가 떠다니는 정도 (0~1)</summary>
        public float Pollen;

        /// <summary>반딧불이가 떠다니는 정도 (0~1)</summary>
        public float Fireflies;

        /// <summary>색 보정: 어두운 데에 곱하는 색 (rgb), 색의 짙기 (w)</summary>
        public Vector4 GradeLow;

        /// <summary>색 보정: 밝은 데에 곱하는 색 (rgb), 또렷함 (w)</summary>
        public Vector4 GradeHigh;

        /// <summary>화면 가장자리를 어둡게 하는 정도 (1 = 맑은 날)</summary>
        public float Edge;
    }
}
