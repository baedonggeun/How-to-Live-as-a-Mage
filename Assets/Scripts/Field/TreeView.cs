using UnityEngine;

namespace Mage
{
    /// <summary>나무 한 그루 (현장 규칙에 등록하면 그 밑에 있는 사람에게는 하늘에서 못 내려옴)</summary>
    public sealed class TreeView : MonoBehaviour
    {
        /// <summary>가지가 가리는 반지름 (m)</summary>
        [SerializeField, Min(0f)] float _shade = 3f;

        /// <summary>가지가 가리는 반지름 (m)</summary>
        public float Shade => _shade;
    }
}
