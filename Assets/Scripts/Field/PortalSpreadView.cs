using UnityEngine;

namespace Mage
{
    /// <summary>차원문 번짐 하나 (씬 참조): 이 자리를 가운데로 한 둥근 땅. 어떤 자리가 안인지만 답함. 현장 규칙(FieldService)에 등록해서 씀</summary>
    public sealed class PortalSpreadView : MonoBehaviour
    {
        /// <summary>번짐 반지름 (m)</summary>
        [SerializeField, Min(0f)] float _radius = 14f;

        /// <summary>번짐 반지름 (m)</summary>
        public float Radius => _radius;

        #region Contains - 그 자리가 번짐 안인지 (평면 거리로 봄)
        /// <param name="position">볼 자리</param>
        public bool Contains(Vector3 position) => Vector3.ProjectOnPlane(position - transform.position, Vector3.up).sqrMagnitude <= _radius * _radius;
        #endregion
    }
}
