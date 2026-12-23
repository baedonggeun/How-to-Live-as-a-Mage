using UnityEngine;

namespace Mage
{
    // 해를 볼 때 앞면을 비추는 빛: 해가 낮을 때 해 쪽을 보면 적과 사람은 그늘진 면만 보여 새까매짐. 보는 쪽에서 약한 노을빛을 비춰 배경과 구분되게 함 (땅과 나무는 주변광만 조금 밝아짐)
    public sealed partial class SkyController
    {
        /// <summary>노을빛 가운데 주변광으로 모두에게 더하는 비율</summary>
        const float FillAmbient = 0.75f;

        /// <summary>노을빛 가운데 적과 사람의 앞면에 비추는 비율 (비스듬히 비춰 줄어들고 고블린 색이 모형보다 칙칙한 만큼 모형의 1.6보다 큼)</summary>
        const float FillFront = 3f;

        /// <summary>앞면에 비추는 노을빛을 흰빛 쪽으로 빼는 정도 (0~1. 노을색 그대로면 초록 고블린이 누렇게 물든 땅과 섞여서 안 보임)</summary>
        const float FillPale = 0.5f;

        /// <summary>앞면을 비추는 빛이 보는 쪽보다 위에서 내려오는 각도 (도. 곧게 비추면 몸 한가운데가 번들거려서 기울임)</summary>
        const float FillTilt = 35f;

        /// <summary>앞면을 비추는 조명이 닿는 렌더링 레이어 (Light Layer 1. 조명의 Rendering Layers와 같음)</summary>
        const uint FillLayer = 1u << 1;

        /// <summary>앞면을 비추는 조명 (그림자 없는 방향 조명, Light Layer 1만. 인스펙터에서만 연결)</summary>
        [SerializeField] Light _fill;

        #region AddFill - 해를 볼 때 앞면을 비출 몸으로 등록: 도형이 원래 받던 빛은 그대로 받고 앞면 조명도 받게 함
        /// <param name="body">적이나 사람</param>
        public void AddFill(Component body)
        {
            foreach (Renderer shape in body.GetComponentsInChildren<Renderer>(true))
                if (shape is MeshRenderer or SkinnedMeshRenderer) shape.renderingLayerMask |= FillLayer;
        }
        #endregion

        #region ApplyFill - 앞면 조명을 보는 쪽으로 돌리고 노을빛을 넣음 (없으면 끔)
        /// <param name="fill">노을빛 (선형)</param>
        void ApplyFill(Color fill)
        {
            _fill.enabled = fill.maxColorComponent > 0f;
            if (!_fill.enabled) return;
            _fill.transform.rotation = _eye.rotation * Quaternion.Euler(FillTilt, 0f, 0f);
            Paint(_fill, SkyCalculator.Pale(fill, FillPale) * FillFront);
        }
        #endregion
    }
}
