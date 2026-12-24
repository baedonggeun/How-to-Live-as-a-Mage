#if UNITY_EDITOR
using UnityEngine;

namespace Mage
{
    /// <summary>하늘 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 밤 밝기, 밤에 보이는 거리, 해 눈부심, 횃불 거리, 분위기 연출마다의 세기 바꿔 보기 (이 씬의 값만. 프리팹 값은 그대로라 다시 들어오면 되돌아감)</summary>
    public sealed partial class SkyController
    {
        #region DebugNightBrightness - 밤의 달빛·주변광·하늘에 곱하는 밝기 (1 = 정한 밝기)
        [DebugControl("하늘", "밤 밝기 (배)")]
        float DebugNightBrightness
        {
            get => _nightPower;
            set => _nightPower = Mathf.Max(0f, value);
        }
        #endregion

        #region DebugNightSight - 밤에 횃불 없이 보이는 거리 (m, 1 이상)
        [DebugControl("하늘", "밤에 보이는 거리 (m)")]
        float DebugNightSight
        {
            get => _nightSight;
            set => _nightSight = Mathf.Max(1f, value);
        }
        #endregion

        #region DebugGlare - 해를 볼 때 남기는 눈부심 (0~1. 1 = 안 줄임)
        [DebugControl("하늘", "해 눈부심 (0~1)")]
        float DebugGlare
        {
            get => _glare;
            set => _glare = Mathf.Clamp01(value);
        }
        #endregion

        #region DebugTorchRange - 횃불 둘레에서 적이 제 색으로 보이는 거리 (m)
        [DebugControl("하늘", "횃불 거리 (m)")]
        float DebugTorchRange
        {
            get => _torchRange;
            set => _torchRange = Mathf.Max(0f, value);
        }
        #endregion

        #region DebugBounce - 보조광의 세기 (0 = 끔, 1 = 정한 만큼)
        [DebugControl("하늘", "연출: 보조광 (0 = 끔, 1 = 그대로)")]
        float DebugBounce
        {
            get => _bounceStrength;
            set => _bounceStrength = Mathf.Max(0f, value);
        }
        #endregion

        #region DebugClouds - 구름 그림자의 세기 (0 = 끔, 1 = 정한 만큼)
        [DebugControl("하늘", "연출: 구름 그림자 (0 = 끔, 1 = 그대로)")]
        float DebugClouds
        {
            get => _cloudStrength;
            set => _cloudStrength = Mathf.Clamp01(value);
        }
        #endregion

        #region DebugCloudSize - 구름 그늘 덩어리의 크기 (m, 1 이상)
        [DebugControl("하늘", "구름 그늘 크기 (m)")]
        float DebugCloudSize
        {
            get => _cloudSize;
            set => _cloudSize = Mathf.Max(1f, value);
        }
        #endregion

        #region DebugCloudSpeed - 구름 그늘이 흐르는 빠르기 (초속 m)
        [DebugControl("하늘", "구름 그늘 빠르기 (m/초)")]
        float DebugCloudSpeed
        {
            get => _cloudSpeed;
            set => _cloudSpeed = Mathf.Max(0f, value);
        }
        #endregion

        #region DebugHaze - 먼 곳 안개의 세기 (0 = 끔, 1 = 정한 만큼)
        [DebugControl("하늘", "연출: 먼 곳 안개 (0 = 끔, 1 = 그대로)")]
        float DebugHaze
        {
            get => _hazeStrength;
            set => _hazeStrength = Mathf.Max(0f, value);
        }
        #endregion

        #region DebugMist - 낮은 안개의 세기 (0 = 끔, 1 = 정한 만큼)
        [DebugControl("하늘", "연출: 낮은 안개 (0 = 끔, 1 = 그대로)")]
        float DebugMist
        {
            get => _mistStrength;
            set => _mistStrength = Mathf.Max(0f, value);
        }
        #endregion

        #region DebugMotes - 떠다니는 꽃가루와 반딧불이의 세기 (0 = 끔, 1 = 정한 만큼)
        [DebugControl("하늘", "연출: 떠다니는 것 (0 = 끔, 1 = 그대로)")]
        float DebugMotes
        {
            get => _moteStrength;
            set => _moteStrength = Mathf.Max(0f, value);
        }
        #endregion

        #region DebugBloom - 빛 번짐의 세기 (0 = 끔, 1 = 정한 만큼)
        [DebugControl("하늘", "연출: 빛 번짐 (0 = 끔, 1 = 그대로)")]
        float DebugBloom
        {
            get => _bloomStrength;
            set => _bloomStrength = Mathf.Max(0f, value);
        }
        #endregion

        #region DebugGrade - 색 보정과 화면 가장자리 어둡게의 세기 (0 = 끔, 1 = 정한 만큼)
        [DebugControl("하늘", "연출: 색 보정 (0 = 끔, 1 = 그대로)")]
        float DebugGrade
        {
            get => _gradeStrength;
            set => _gradeStrength = Mathf.Max(0f, value);
        }
        #endregion
    }
}
#endif
