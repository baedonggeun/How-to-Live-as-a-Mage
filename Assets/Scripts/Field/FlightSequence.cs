using UnityEngine;

namespace Mage
{
    /// <summary>나는 몬스터의 날개와 그림자 (순수 연출): 떠 있는 동안 날개를 치고 바로 아래 땅에 검은 그림자를 드리움. 내리꽂는 동안은 날개를 접고, 땅에 서면 접고 그림자가 없음</summary>
    public sealed class FlightSequence : MonoBehaviour
    {
        /// <summary>이보다 높이 떠 있어야 나는 것 (m)</summary>
        const float FlyHeight = 0.6f;

        /// <summary>이보다 빨리 내려가면 날개를 접음 (m/s)</summary>
        const float DiveSpeed = 7f;

        /// <summary>그림자를 땅에서 띄우는 높이 (m)</summary>
        const float ShadowLift = 0.06f;

        /// <summary>날개를 치는 빠르기 (라디안/초)</summary>
        const float FlapSpeed = 9f;

        /// <summary>날개를 치는 폭 (도)</summary>
        const float FlapAngle = 28f;

        /// <summary>접은 날개가 뒤로 젖혀진 각도 (도)</summary>
        const float FoldAngle = 68f;

        /// <summary>날개가 움직이는 빠르기 (1초에 남은 차이가 이 지수로 줄어듦)</summary>
        const float WingSpeed = 10f;

        /// <summary>왼 날개 (어깨에서 돎. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _left;

        /// <summary>오른 날개 (어깨에서 돎. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _right;

        /// <summary>그림자 (납작한 원판. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _shadow;

        /// <summary>지난 프레임 높이 (월드 y)</summary>
        float _lastHeight;

        /// <summary>지금 접은 정도 (0 폄 ~ 1 접음)</summary>
        float _fold = 1f;

        #region LateUpdate - 몸이 움직인 다음 그림자를 땅에 놓고 날개를 맞춤 (쓰러진 몸도 떨어지는 동안은 그림자가 있음)
        void LateUpdate()
        {
            // 이번 프레임 시간, 바로 아래 땅, 떠 있는지
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 ground = FieldService.Below(transform.position);
            bool aloft = transform.position.y - ground.y > FlyHeight;
            if (_shadow.gameObject.activeSelf != aloft) _shadow.gameObject.SetActive(aloft);
            if (aloft) _shadow.SetPositionAndRotation(ground + Vector3.up * ShadowLift, Quaternion.identity);
            // 내려가는 속도 (m/s)
            float sink = (_lastHeight - transform.position.y) / dt;
            _lastHeight = transform.position.y;
            _fold = Mathf.Lerp(_fold, aloft && sink < DiveSpeed ? 0f : 1f, 1f - Mathf.Exp(-WingSpeed * dt));
            // 날개를 친 각도, 뒤로 접은 각도
            float flap = Mathf.Sin(Time.time * FlapSpeed) * FlapAngle * (1f - _fold);
            float back = FoldAngle * _fold;
            _left.localRotation = Quaternion.Euler(0f, -back, -flap);
            _right.localRotation = Quaternion.Euler(0f, back, flap);
        }
        #endregion
    }
}
