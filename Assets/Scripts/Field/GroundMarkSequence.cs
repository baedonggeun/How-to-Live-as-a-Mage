using UnityEngine;

namespace Mage
{
    /// <summary>땅에 깔리는 둥근 표시 (순수 연출): 곧 내려치거나 덮칠 자리를 미리 보임. 몬스터에 붙어 있지만 몬스터가 움직여도 깔린 자리에 그대로 있고, 비탈이면 비탈만큼 기욺</summary>
    public sealed class GroundMarkSequence : MonoBehaviour
    {
        /// <summary>땅에서 띄우는 높이 (m)</summary>
        const float Lift = 0.06f;

        /// <summary>둥근 원판 (지름 1. 인스펙터에서만 연결)</summary>
        [SerializeField] Renderer _disc;

        /// <summary>깔린 자리</summary>
        Vector3 _at;

        /// <summary>깔린 땅의 기울기</summary>
        Quaternion _tilt = Quaternion.identity;

        #region Show - 그 자리에 그 크기로 깔아 보임. 둘레 네 곳의 땅 높이로 기울기를 잼. 원판은 밤에 적을 검은 윤곽으로 칠하는 레이어에서 뺌 (몬스터를 등록할 때 도형이 다 그 레이어로 감)
        /// <param name="ground">깔 자리 (땅)</param>
        /// <param name="radius">반지름 (m)</param>
        public void Show(Vector3 ground, float radius)
        {
            _at = ground;
            // 가운데를 지나는 두 줄 (동서, 남북)
            Vector3 side = Edge(Vector3.right * radius, radius) - Edge(Vector3.left * radius, radius);
            Vector3 ahead = Edge(Vector3.forward * radius, radius) - Edge(Vector3.back * radius, radius);
            _tilt = Quaternion.FromToRotation(Vector3.up, Vector3.Cross(ahead, side));
            transform.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
            _disc.gameObject.layer = gameObject.layer;
            gameObject.SetActive(true);
            Place();
        }
        #endregion

        #region Hide - 표시를 거둠
        public void Hide() => gameObject.SetActive(false);
        #endregion

        #region Edge - 가운데에서 그만큼 떨어진 곳의 땅 (벼랑이면 반지름만큼만 높거나 낮은 것으로 침)
        /// <param name="offset">가운데에서 떨어진 거리·방향</param>
        /// <param name="radius">반지름 (m)</param>
        Vector3 Edge(Vector3 offset, float radius)
        {
            Vector3 ground = FieldService.Below(_at + offset + Vector3.up * radius);
            ground.y = Mathf.Clamp(ground.y, _at.y - radius, _at.y + radius);
            return ground;
        }
        #endregion

        #region Place - 깔린 자리에 둠
        void Place() => transform.SetPositionAndRotation(_at + Vector3.up * Lift, _tilt);
        #endregion

        #region LateUpdate - 몸이 움직인 다음 다시 깔린 자리에 둠
        void LateUpdate() => Place();
        #endregion
    }
}
