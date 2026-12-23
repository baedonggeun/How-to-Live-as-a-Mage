using UnityEngine;

namespace Mage
{
    /// <summary>적 자세 (기믹 단계가 눈에 보이게)</summary>
    public enum EnemyPose
    {
        /// <summary>평소: 똑바로 섬</summary>
        Stand,

        /// <summary>예고: 고개를 치켜듦 (늑대 울기)</summary>
        Warn,

        /// <summary>노려봄: 몸을 낮춤 (틈 보기)</summary>
        Low,

        /// <summary>준비: 고개를 숙이고 앞뒤로 들썩임 (땅 긁기, 달려들기)</summary>
        Ready,

        /// <summary>때리기: 고개를 숙인 채 앞으로 내뻗음 (물기, 달리기)</summary>
        Strike,

        /// <summary>후딜: 주저앉음 (때린 뒤 빈틈)</summary>
        Recover,

        /// <summary>박힘: 머리를 처박음 (나무·바위에 박힌 후딜)</summary>
        Stuck,

        /// <summary>덮침: 몸을 뻗고 떠오름 (표범이 뛰어 덮치기)</summary>
        Leap,

        /// <summary>알림: 제자리에서 위아래로 구름 (발 구르기, 꼬리로 물 치기)</summary>
        Alarm,

        /// <summary>치켜듦: 몸을 뒤로 젖혀 버팀 (칼·몽둥이 치켜들기, 허공에 룬 그리기)</summary>
        Raise,

        /// <summary>겨눔: 뒤로 조금 젖히고 잘게 떪 (활시위 당기기)</summary>
        Aim,

        /// <summary>나동그라짐: 등을 대고 뻗어 꿈틀거림 (시체는 옆으로 누움)</summary>
        Fallen,

        /// <summary>내려침: 몸째 앞으로 깊이 숙임 (칼·몽둥이 휘두르기)</summary>
        Swing,

        /// <summary>지침: 앞으로 숙인 채 비틀거림 (휘두르거나 주문을 쓴 뒤 빈틈)</summary>
        Spent,
    }

    // 자세: 기믹 단계와 때리기 준비를 도형의 기울기·높이·들썩임으로 보임. 모델이 생기면 여기만 애니메이션으로 바꿈
    public sealed partial class EnemyController
    {
        /// <summary>자세가 바뀌는 빠르기 (1초에 남은 차이가 이 지수로 줄어듦)</summary>
        const float PoseSpeed = 14f;

        /// <summary>들썩이는 빠르기 (라디안/초)</summary>
        const float ShakeSpeed = 20f;

        /// <summary>자세가 다 잡힌 것으로 칠 차이 제곱</summary>
        const float PoseSettled = 0.0001f;

        /// <summary>자세마다 숙인 각도 (도, 고개를 들면 -)·높이·앞으로 내민 거리·앞뒤로 들썩이는 폭·위아래로 구르는 높이 (m, 크기 1 기준). EnemyPose 차례</summary>
        static readonly (float pitch, float lift, float forward, float shake, float stomp)[] Poses =
        {
            (0f, 0f, 0f, 0f, 0f),
            (-35f, 0.3f, 0f, 0f, 0f),
            (6f, -0.18f, 0f, 0f, 0f),
            (20f, 0.1f, -0.1f, 0.12f, 0f),
            (8f, 0f, 0.35f, 0f, 0f),
            (-14f, -0.12f, -0.1f, 0f, 0f),
            (32f, 0.2f, 0.3f, 0f, 0f),
            (-12f, 0.7f, 0.2f, 0f, 0f),
            (-10f, 0f, 0f, 0f, 0.25f),
            (-28f, 0.12f, -0.15f, 0f, 0f),
            (-14f, 0.05f, -0.05f, 0.03f, 0f),
            (-85f, 0.3f, 0f, 0.04f, 0f),
            (50f, 0.15f, 0.25f, 0f, 0f),
            (30f, 0.06f, 0.1f, 0.05f, 0f),
        };

        /// <summary>지을 자세 (기믹 단계가 정함)</summary>
        EnemyPose _pose;

        /// <summary>지금 몸 (숙인 각도, 높이, 앞으로 내민 거리)</summary>
        Vector3 _posture;

        /// <summary>들썩임 시간 (초)</summary>
        float _shakeTime;

        #region UpdatePose - 지금 단계의 자세로 부드럽게 바꿈 (기본 행동으로 때릴 준비 중이면 준비 자세, 숨어 있으면 엎드린 자세). 상태 이상 공격 빠르기로 흘러서 빙결이면 그대로 굳음
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdatePose(float dt)
        {
            dt *= _unit.AttackRate;
            // 지을 자세
            var goal = Poses[(int)(_wind > 0f ? EnemyPose.Ready : IsLurking ? EnemyPose.Low : _pose)];
            // 지을 몸
            Vector3 to = new(goal.pitch, goal.lift, goal.forward);
            if (goal.shake <= 0f && goal.stomp <= 0f && (to - _posture).sqrMagnitude < PoseSettled) return;
            _posture = Vector3.Lerp(_posture, to, 1f - Mathf.Exp(-PoseSpeed * dt));
            _shakeTime += dt;
            // 앞뒤로 들썩인 거리, 위로 구른 높이
            float shake = Mathf.Sin(_shakeTime * ShakeSpeed) * goal.shake;
            float stomp = Mathf.Abs(Mathf.Sin(_shakeTime * ShakeSpeed * 0.5f)) * goal.stomp;
            _visual.SetLocalPositionAndRotation(new Vector3(0f, _posture.y + stomp, _posture.z + shake) * Monster.Size, Quaternion.Euler(_posture.x, 0f, 0f));
        }
        #endregion
    }
}
