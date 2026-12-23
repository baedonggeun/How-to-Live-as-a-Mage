using UnityEngine;

namespace Mage
{
    /// <summary>사슬 철퇴 연출 (오크 광전사): 몸 가운데에 둔 이 오브젝트에서 사슬이 앞쪽(+z)으로 뻗고 그 끝에 쇠공이 달림. 몸 옆에 늘어뜨리기, 사슬을 뻗으며 둘레로 돌리기, 쇠공을 땅에 떨어뜨리기를 보임. 언제 어디로 돌릴지는 기믹(FlailGimmick)이 정함</summary>
    public sealed class FlailSequence : MonoBehaviour
    {
        /// <summary>사슬이 뻗거나 떨어지는 빠르기 (1초에 남은 차이가 이 지수로 줄어듦)</summary>
        const float SettleSpeed = 8f;

        /// <summary>늘어뜨린 사슬 길이 (m)</summary>
        const float RestLength = 0.7f;

        /// <summary>늘어뜨린 사슬이 향하는 쪽 (도, 몸 앞에서 오른쪽으로)</summary>
        const float RestAngle = 75f;

        /// <summary>늘어뜨린 사슬이 아래로 처진 각도 (도)</summary>
        const float RestPitch = 55f;

        /// <summary>사슬 (앞쪽 길이가 1인 도형. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _chain;

        /// <summary>사슬 끝의 쇠공 (인스펙터에서만 연결)</summary>
        [SerializeField] Transform _ball;

        /// <summary>지금 사슬 길이 (m)</summary>
        float _length;

        /// <summary>지금 사슬이 아래로 처진 각도 (도)</summary>
        float _pitch;

        #region Rest - 몸 옆에 늘어뜨림 (안 돌릴 때. 몸을 따라다님)
        public void Rest()
        {
            _pitch = RestPitch;
            transform.localRotation = Quaternion.Euler(RestPitch, RestAngle, 0f);
            Stretch(RestLength);
        }
        #endregion

        #region Spin - 그 각도를 향해 사슬을 정한 길이까지 편평하게 뻗어 감 (돌리는 동안 매 프레임 부름)
        /// <param name="angle">쇠공이 있는 각도 (도, 월드. +z가 0이고 +x 쪽으로 커짐)</param>
        /// <param name="length">다 뻗은 길이 (m)</param>
        /// <param name="dt">흐를 시간 (초)</param>
        public void Spin(float angle, float length, float dt)
        {
            Settle(angle, 0f, dt);
            Stretch(Mathf.Lerp(_length, length, Closing(dt)));
        }
        #endregion

        #region Drop - 쇠공이 돌던 자리에서 땅으로 떨어짐 (멎어 있는 동안 매 프레임 부름)
        /// <param name="angle">쇠공이 있는 각도 (도, 월드)</param>
        /// <param name="ground">땅 높이 (m, 월드)</param>
        /// <param name="dt">흐를 시간 (초)</param>
        public void Drop(float angle, float ground, float dt)
        {
            // 쇠공이 땅에 얹히는 높이 차이 (m)
            float height = transform.position.y - ground - _ball.lossyScale.y * 0.5f;
            Settle(angle, Mathf.Asin(Mathf.Clamp01(height / _length)) * Mathf.Rad2Deg, dt);
        }
        #endregion

        #region Settle - 그 각도를 향한 채 처진 각도를 목표로 서서히 맞춤
        /// <param name="angle">쇠공이 있는 각도 (도, 월드)</param>
        /// <param name="pitch">목표로 하는 처진 각도 (도)</param>
        /// <param name="dt">흐를 시간 (초)</param>
        void Settle(float angle, float pitch, float dt)
        {
            _pitch = Mathf.Lerp(_pitch, pitch, Closing(dt));
            transform.rotation = Quaternion.Euler(_pitch, angle, 0f);
        }
        #endregion

        #region Closing - 그 시간 동안 줄어드는 남은 차이의 비율 (0~1)
        /// <param name="dt">흐를 시간 (초)</param>
        static float Closing(float dt) => 1f - Mathf.Exp(-SettleSpeed * dt);
        #endregion

        #region Stretch - 사슬 길이를 바꾸고 쇠공을 그 끝에 둠 (몸 크기와 상관없이 m)
        /// <param name="length">사슬 길이 (m)</param>
        void Stretch(float length)
        {
            _length = length;
            // 이 오브젝트 기준 길이
            float local = length / transform.lossyScale.z;
            _chain.localPosition = Vector3.forward * (local * 0.5f);
            _chain.localScale = new Vector3(_chain.localScale.x, _chain.localScale.y, local);
            _ball.localPosition = Vector3.forward * local;
        }
        #endregion
    }
}
