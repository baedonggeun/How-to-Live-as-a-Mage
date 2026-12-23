using UnityEngine;

namespace Mage
{
    // 숨기: 숨은 정도를 바꾸고, 길찾기 바닥을 떠나 굴·물속·절벽으로 곧게 드나듦 (기믹이 시킴)
    public sealed partial class EnemyController
    {
        /// <summary>닿은 것으로 칠 거리 제곱 (m²)</summary>
        const float SlipArrived = 0.0001f;

        #region SetCover - 숨은 정도를 바꿈. 굴이나 물속이면 도형과 콜라이더를 꺼서 안 보이고 안 맞음
        /// <param name="cover">숨은 정도</param>
        public void SetCover(FieldCover cover)
        {
            // 보이는지
            bool shown = cover != FieldCover.Inside;
            _unit.Cover = cover;
            _visual.gameObject.SetActive(shown);
            _collider.enabled = shown;
        }
        #endregion

        #region Slip - 길찾기 바닥을 떠나 그 곳으로 곧게 감 (굴 속, 물속, 절벽 위. 상태 이상 이동 빠르기를 곱함). 가는 쪽을 봄. 닿았으면 true
        /// <param name="point">갈 곳</param>
        /// <param name="speed">속도 (m/s, 상태 이상 배율 전)</param>
        /// <param name="dt">프레임 시간 (초)</param>
        public bool Slip(Vector3 point, float speed, float dt)
        {
            Leave();
            Face(Vector3.ProjectOnPlane(point - transform.position, Vector3.up));
            transform.position = Vector3.MoveTowards(transform.position, point, speed * _unit.MoveScale * dt);
            return (transform.position - point).sqrMagnitude <= SlipArrived;
        }
        #endregion

        #region Leave - 길찾기 바닥을 떠남 (굴 속, 물속, 땅속): 걸어서는 못 움직이고, 다른 몸이 비켜 가지도 않음
        public void Leave()
        {
            if (_agent.enabled) _agent.enabled = false;
        }
        #endregion

        #region Land - 길찾기 바닥으로 돌아옴 (그 바닥 위에 선 다음에 부름)
        public void Land() => _agent.enabled = true;
        #endregion
    }
}
