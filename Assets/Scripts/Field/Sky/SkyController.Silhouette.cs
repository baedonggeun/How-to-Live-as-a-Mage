using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 밤의 검은 윤곽: 적의 도형을 Silhouette 레이어로 옮겨 두면 렌더러(PC_Renderer의 Render Objects)가 그 위에 검은색을 덧그림. 횃불 둘레는 비워서 제 색이 보임. 적의 재질은 안 건드림
    public sealed partial class SkyController
    {
        /// <summary>적의 도형을 옮길 레이어 이름 (PC_Renderer의 Render Objects가 이 레이어만 그림)</summary>
        const string SilhouetteLayer = "Silhouette";

        /// <summary>한 번에 비추는 횃불 최대 수 (NightSilhouette 셰이더의 MAX_TORCHES와 같음)</summary>
        const int MaxTorches = 8;

        /// <summary>전역 셰이더 값: 윤곽 정도</summary>
        static readonly int SilhouetteAmountId = Shader.PropertyToID("_SilhouetteAmount");

        /// <summary>전역 셰이더 값: 켜진 횃불 수</summary>
        static readonly int SilhouetteTorchCountId = Shader.PropertyToID("_SilhouetteTorchCount");

        /// <summary>전역 셰이더 값: 횃불 거리·끝에서 서서히 윤곽이 되는 폭</summary>
        static readonly int SilhouetteTorchRangeId = Shader.PropertyToID("_SilhouetteTorchRange");

        /// <summary>전역 셰이더 값: 횃불 자리</summary>
        static readonly int SilhouetteTorchesId = Shader.PropertyToID("_SilhouetteTorches");

        /// <summary>횃불 둘레에서 제 색으로 보이는 거리 (m, 기획 시작값)</summary>
        [SerializeField, Min(0f)] float _torchRange = 15f;

        /// <summary>그 거리 끝에서 서서히 윤곽이 되는 폭 (m)</summary>
        [SerializeField, Min(0.01f)] float _torchFade = 3f;

        /// <summary>횃불 자리 (매 프레임 다시 씀)</summary>
        readonly Vector4[] _torchPoints = new Vector4[MaxTorches];

        /// <summary>켜진 횃불 (횃불 캡슐의 목록. 안 받았으면 null)</summary>
        IReadOnlyList<TorchView> _torches;

        #region SetTorches - 켜진 횃불 목록을 받음 (목록이 바뀌면 그대로 따라감)
        /// <param name="torches">켜진 횃불</param>
        public void SetTorches(IReadOnlyList<TorchView> torches) => _torches = torches;
        #endregion

        #region AddSilhouette - 밤에 검은 윤곽으로 보일 적으로 등록: 도형만 Silhouette 레이어로 옮김 (파티클·콜라이더 자리는 그대로). 해를 볼 때는 앞면을 비춤
        /// <param name="enemy">적 (시체도)</param>
        public void AddSilhouette(EnemyController enemy)
        {
            AddFill(enemy);
            // 옮길 레이어 번호
            int layer = LayerMask.NameToLayer(SilhouetteLayer);
            foreach (Renderer shape in enemy.GetComponentsInChildren<Renderer>(true))
                if (shape is MeshRenderer or SkinnedMeshRenderer) shape.gameObject.layer = layer;
        }
        #endregion

        #region ApplySilhouette - 윤곽 정도와 켜진 횃불 자리·거리를 셰이더에 넣음
        /// <param name="amount">윤곽 정도 (0~1)</param>
        void ApplySilhouette(float amount)
        {
            // 켜진 횃불 수
            int count = 0;
            for (int i = 0; _torches != null && i < _torches.Count && count < MaxTorches; i++)
                if (_torches[i] != null) _torchPoints[count++] = _torches[i].Flame.position;
            Shader.SetGlobalFloat(SilhouetteAmountId, amount);
            Shader.SetGlobalInteger(SilhouetteTorchCountId, count);
            Shader.SetGlobalVector(SilhouetteTorchRangeId, new Vector4(_torchRange, _torchFade));
            Shader.SetGlobalVectorArray(SilhouetteTorchesId, _torchPoints);
        }
        #endregion

        #region ClearSilhouette - 윤곽을 끔 (전역 값이라 다음 씬에 남지 않게)
        static void ClearSilhouette() => Shader.SetGlobalFloat(SilhouetteAmountId, 0f);
        #endregion
    }
}
