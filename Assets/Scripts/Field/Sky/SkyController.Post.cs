using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Mage
{
    // 카메라 후처리: 아주 밝은 것 둘레로 번지는 빛과 화면 가장자리의 어둠 (URP의 Bloom·Vignette, 값은 프로필에). 바깥에서만 켬. 밝기 곡선은 SkyScreen이 이미 먹여서 프로필에서 톤 매핑을 꺼 둠. 번지는 것은 곡선 위로 넘친 빛뿐이라 (Sky.hlsl의 SkyOver) 하늘·구름·코덱스 종이는 안 번짐
    public sealed partial class SkyController
    {
        /// <summary>카메라 후처리 설정 (인스펙터에서만 연결)</summary>
        [SerializeField] Volume _post;

        /// <summary>빛 번짐의 세기 (0 = 끔, 1 = 프로필에 적은 만큼)</summary>
        [SerializeField, Min(0f)] float _bloomStrength = 1f;

        /// <summary>눈의 URP 값 (후처리를 켜고 끔)</summary>
        UniversalAdditionalCameraData _camera;

        /// <summary>이 씬에서 바꾸는 빛 번짐 값 (프로필 에셋은 안 건드림)</summary>
        Bloom _bloom;

        /// <summary>이 씬에서 바꾸는 화면 가장자리 값</summary>
        Vignette _edge;

        /// <summary>프로필에 적힌 빛 번짐의 세기, 화면 가장자리의 넓이와 짙기</summary>
        float _bloomPower, _edgeReach, _edgePower;

        #region InitPost - 이 씬에서 바꿀 값을 꺼내고, 프로필에 적힌 세기를 기억함
        void InitPost()
        {
            if (!_post.profile.TryGet(out _bloom) || !_post.profile.TryGet(out _edge)) throw new MissingComponentException("[Sky] 후처리 프로필에 Bloom이나 Vignette가 없음");
            _bloomPower = _bloom.intensity.value;
            _edgeReach = _edge.intensity.value;
            _edgePower = _edge.smoothness.value;
            _camera = _eye.GetComponent<Camera>().GetUniversalAdditionalCameraData();
        }
        #endregion

        #region ApplyPost - 후처리를 켜고 세기를 맞춤. 화면 가장자리는 색 보정과 같이 줄어듦
        /// <param name="look">하늘과 빛</param>
        void ApplyPost(in SkySpec look)
        {
            _camera.renderPostProcessing = true;
            _bloom.intensity.value = _bloomPower * _bloomStrength;
            // 가장자리의 어둠 (짙기를 줄이면 넓이는 그대로 옅어짐)
            float edge = look.Edge * _gradeStrength;
            _edge.intensity.value = edge > 0f ? _edgeReach : 0f;
            _edge.smoothness.value = _edgePower * edge;
        }
        #endregion

        #region ClearPost - 후처리를 끔 (땅속)
        void ClearPost() => _camera.renderPostProcessing = false;
        #endregion
    }
}
