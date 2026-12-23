using System;
using UnityEngine;

namespace Mage
{
    /// <summary>몸에서 따로 움직이는 부분 하나 (와이번 꼬리. 순수 연출): 몸이 정한 자세를 지으면 이 오브젝트를 그 각도로 돌리고, 다른 자세면 0도로 되돌림. 몸이 자세를 맞출 때 같이 불러서, 얼면 같이 멈추고 느려지면 같이 느려짐</summary>
    public sealed class LimbSequence : MonoBehaviour
    {
        /// <summary>자세 하나와 그때의 각도</summary>
        [Serializable]
        struct LimbAngle
        {
            /// <summary>몸의 자세</summary>
            public EnemyPose Pose;

            /// <summary>그때 이 부분이 돌아간 각도 (도, 부모 기준)</summary>
            public Vector3 Angles;
        }

        /// <summary>따로 움직이는 자세 (여기 없는 자세면 0도)</summary>
        [SerializeField] LimbAngle[] _angles;

        #region Follow - 몸이 짓는 자세의 각도로 부드럽게 돌림
        /// <param name="pose">몸이 짓는 자세</param>
        /// <param name="closing">이번에 줄이는 남은 차이의 비율 (0~1, 1이면 바로)</param>
        public void Follow(EnemyPose pose, float closing)
        {
            // 그 자세의 각도
            Vector3 angles = Vector3.zero;
            foreach (LimbAngle angle in _angles)
                if (angle.Pose == pose) angles = angle.Angles;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(angles), closing);
        }
        #endregion
    }
}
