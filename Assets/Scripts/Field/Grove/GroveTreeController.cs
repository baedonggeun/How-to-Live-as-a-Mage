using UnityEngine;

namespace Mage
{
    /// <summary>드라이어드 숲이나 거미굴 둘레의 나무 하나: 드라이어드가 깃들면 꽃이 핌. 타면 잎이 없어지고 그을린 줄기만 남음. 트렌트로 깨면 그 자리에서 없어졌다가, 트렌트가 돌아오면 다시 섬 (언제 깨고 다시 서는지는 숲이, 언제 타는지는 숲과 매달린 거미줄이 정함)</summary>
    public sealed class GroveTreeController : MonoBehaviour
    {
        /// <summary>평소 꽃 하나의 크기 (m, 나무 크기 1 기준)</summary>
        const float BlossomSize = 0.35f;

        /// <summary>잎 (타면 꺼짐)</summary>
        [SerializeField] GameObject _leaves;

        /// <summary>꽃 묶음 (드라이어드가 깃든 동안만 보임)</summary>
        [SerializeField] GameObject _blossoms;

        /// <summary>꽃 하나하나 (겨누는 동안 부풂)</summary>
        [SerializeField] Transform[] _buds;

        /// <summary>하늘을 가리는 가지 (타면 꺼짐)</summary>
        [SerializeField] TreeView _shade;

        /// <summary>줄기 도형과 그을린 줄기 재질</summary>
        [SerializeField] Renderer _trunk;
        [SerializeField] Material _burntMaterial;

        /// <summary>멀쩡한 줄기 재질</summary>
        Material _freshMaterial;

        /// <summary>트렌트로 깨어나 자리를 비웠는지</summary>
        bool _awake;

        /// <summary>탔는지</summary>
        public bool IsBurnt { get; private set; }

        /// <summary>깃들었거나 옮겨 오는 중인 드라이어드 (없으면 null)</summary>
        public FieldUnitController Guest { get; private set; }

        /// <summary>드라이어드가 와서 꽃이 피었는지</summary>
        public bool IsBlooming => _blossoms.activeSelf;

        /// <summary>멀쩡히 서 있는지 (탈 수 있음)</summary>
        public bool IsStanding => !IsBurnt && !_awake;

        /// <summary>멀쩡하고 아무도 안 깃들었는지 (드라이어드가 옮겨 가거나 트렌트로 깰 수 있음)</summary>
        public bool IsFree => IsStanding && Guest == null;

        /// <summary>하늘을 가리는 가지</summary>
        public TreeView Shade => _shade;

        /// <summary>탐 (이 나무)</summary>
        public event System.Action<GroveTreeController> Burnt;

        #region Reserve - 이 드라이어드가 옮겨 오기 시작함 (꽃은 다 온 다음에 핌)
        /// <param name="guest">옮겨 오는 드라이어드</param>
        public void Reserve(FieldUnitController guest) => Guest = guest;
        #endregion

        #region Bloom - 꽃이 핌. 가시를 겨누는 동안은 부풂
        /// <param name="size">꽃 크기 배율</param>
        public void Bloom(float size)
        {
            _blossoms.SetActive(true);
            foreach (Transform bud in _buds) bud.localScale = Vector3.one * (BlossomSize * size);
        }
        #endregion

        #region Leave - 드라이어드가 떠남: 꽃이 짐
        public void Leave()
        {
            Guest = null;
            _blossoms.SetActive(false);
        }
        #endregion

        #region Burn - 타고 알림 (벌써 탔거나 자리를 비웠으면 아무 일 없음)
        public void Burn()
        {
            if (!IsStanding) return;
            IsBurnt = true;
            _freshMaterial = _trunk.sharedMaterial;
            _trunk.sharedMaterial = _burntMaterial;
            _leaves.SetActive(false);
            _shade.enabled = false;
            Burnt?.Invoke(this);
        }
        #endregion

        #region Wake - 트렌트로 깨어나 자리를 비움
        public void Wake() => SetAwake(true);
        #endregion

        #region Regrow - 타거나 자리를 비운 나무가 다시 멀쩡히 섬
        public void Regrow()
        {
            SetAwake(false);
            if (!IsBurnt) return;
            IsBurnt = false;
            _trunk.sharedMaterial = _freshMaterial;
            _leaves.SetActive(true);
            _shade.enabled = true;
        }
        #endregion

        #region SetAwake - 자리를 비우거나 다시 섬 (줄기 콜라이더까지 같이)
        /// <param name="awake">자리를 비울지</param>
        void SetAwake(bool awake)
        {
            _awake = awake;
            gameObject.SetActive(!awake);
        }
        #endregion
    }
}
