using UnityEngine;

namespace Mage
{
    /// <summary>횃불 하나 (Torch.prefab, 지점 id torch. 켜져 있거나 포효에 꺼져 있음). 용병이 들고 있을 땐 콜라이더가 꺼져 있고, 바닥에 떨어지면 켜져서 바라보고 주움</summary>
    public sealed class TorchView : MonoBehaviour
    {
        /// <summary>바닥에서 바라볼 때 잡히는 콜라이더 (프리팹에선 꺼 둠. 인스펙터에서만 연결)</summary>
        [SerializeField] Collider _collider;

        /// <summary>불꽃 (밤에 둘레가 제 색으로 보이는 가운데. 빛은 이보다 1m 위에서 비춰 가까운 몸과 바닥이 하얗게 안 탐. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _flame;

        /// <summary>횃불 빛 (세기는 프리팹에 적힌 값이 화면 밝기 1일 때. 인스펙터에서만 연결)</summary>
        [SerializeField] Light _light;

        /// <summary>바닥에서 바라볼 때 잡히는 콜라이더</summary>
        public Collider Collider => _collider;

        /// <summary>불꽃</summary>
        public Transform Flame => _flame;

        /// <summary>횃불 빛</summary>
        public Light Light => _light;

        /// <summary>켜져 있는지</summary>
        public bool IsLit => _flame.gameObject.activeSelf;

        #region SetLit - 불꽃과 빛을 켜거나 끔 (막대는 그대로 보임)
        /// <param name="lit">켤지</param>
        public void SetLit(bool lit) => _flame.gameObject.SetActive(lit);
        #endregion
    }
}
