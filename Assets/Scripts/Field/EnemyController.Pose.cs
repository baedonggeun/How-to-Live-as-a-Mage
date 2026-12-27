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

        /// <summary>깔림: 물웅덩이처럼 납작하게 퍼짐 (슬라임이 숨어 있기, 삼킨 뒤 퍼지기)</summary>
        Puddle,

        /// <summary>부풂: 몸을 크게 부풀리며 떪 (슬라임이 삼키기 바로 전)</summary>
        Swell,

        /// <summary>품음: 사람이 들어갈 만큼 커져서 느리게 출렁임 (슬라임이 사람을 가둔 동안)</summary>
        Full,

        /// <summary>출렁임: 옆으로 퍼져 크게 흔들림 (둘로 갈라지기 바로 전)</summary>
        Wobble,

        /// <summary>가라앉음: 땅 밑으로 다 내려감 (땅속에 사는 종)</summary>
        Sunk,

        /// <summary>솟음: 고개를 들고 위로 길게 뻗음 (땅속에서 솟아 물기)</summary>
        Erupt,

        /// <summary>들이쉼: 고개를 들고 몸통이 부풂 (불을 뿜기 바로 전)</summary>
        Inhale,

        /// <summary>포효: 뒷발로 서서 몸을 부풀리고 떪 (횃불을 끄는 포효)</summary>
        Roar,

        /// <summary>눈부심: 고개를 돌려 처박고 움츠러듦 (불 주문에 눈이 부셔 멈칫하기)</summary>
        Dazzled,

        /// <summary>날개 접음: 머리를 아래로 두고 몸을 모음 (내리꽂기 바로 전)</summary>
        Fold,

        /// <summary>틂: 고개를 낮추고 몸을 옆으로 틂 (꼬리를 치켜들고 후려치기 바로 전)</summary>
        Coil,

        /// <summary>휘돎: 몸째 빙 돎 (꼬리로 둘레 후려치기). 자세가 바뀌어도 돌던 바퀴는 마저 돎</summary>
        Whirl,

        /// <summary>떪: 제자리에서 부르르 떪 (슬라임 퀸이 슬라임을 부르기)</summary>
        Shiver,

        /// <summary>움츠림: 옆으로 퍼지며 반쯤 눌림 (슬라임 퀸이 뛰어오르기 바로 전)</summary>
        Crouch,

        /// <summary>쉼: 고개를 조금 숙이고 웅크려 앉음 (굴이나 모닥불 곁에서 쉬기, 길목에 숨기, 발자국 살피기)</summary>
        Rest,

        /// <summary>먹음: 고개를 땅까지 숙이고 뜯음 (시체 먹기)</summary>
        Feed,
    }

    // 자세: 기믹 단계와 때리기 준비를 도형의 기울기·높이·들썩임·몸집으로 보임. 모델이 생기면 여기만 애니메이션으로 바꿈
    public sealed partial class EnemyController
    {
        /// <summary>자세가 바뀌는 빠르기 (1초에 남은 차이가 이 지수로 줄어듦)</summary>
        const float PoseSpeed = 14f;

        /// <summary>들썩이는 빠르기 (라디안/초)</summary>
        const float ShakeSpeed = 20f;

        /// <summary>자세가 다 잡힌 것으로 칠 차이 제곱</summary>
        const float PoseSettled = 0.0001f;

        /// <summary>'틂' 자세에서 몸을 튼 각도 (도, 왼쪽이 -)</summary>
        const float CoilTurn = -40f;

        /// <summary>몸을 틀거나 되돌리는 빠르기 (도/초)</summary>
        const float CoilSpeed = 160f;

        /// <summary>'휘돎' 자세에서 도는 빠르기 (도/초)</summary>
        const float WhirlSpeed = 1200f;

        /// <summary>자세마다 숙인 각도 (도, 고개를 들면 -)·높이·앞으로 내민 거리·앞뒤로 들썩이는 폭·위아래로 구르는 높이 (m, 크기 1 기준)·옆과 위로 부푼 배율. EnemyPose 차례</summary>
        static readonly (float pitch, float lift, float forward, float shake, float stomp, float wide, float tall)[] Poses =
        {
            (0f, 0f, 0f, 0f, 0f, 1f, 1f),
            (-35f, 0.3f, 0f, 0f, 0f, 1f, 1f),
            (6f, -0.18f, 0f, 0f, 0f, 1f, 1f),
            (20f, 0.1f, -0.1f, 0.12f, 0f, 1f, 1f),
            (8f, 0f, 0.35f, 0f, 0f, 1f, 1f),
            (-14f, -0.12f, -0.1f, 0f, 0f, 1f, 1f),
            (32f, 0.2f, 0.3f, 0f, 0f, 1f, 1f),
            (-12f, 0.7f, 0.2f, 0f, 0f, 1f, 1f),
            (-10f, 0f, 0f, 0f, 0.25f, 1f, 1f),
            (-28f, 0.12f, -0.15f, 0f, 0f, 1f, 1f),
            (-14f, 0.05f, -0.05f, 0.03f, 0f, 1f, 1f),
            (-85f, 0.3f, 0f, 0.04f, 0f, 1f, 1f),
            (50f, 0.15f, 0.25f, 0f, 0f, 1f, 1f),
            (30f, 0.06f, 0.1f, 0.05f, 0f, 1f, 1f),
            (0f, 0f, 0f, 0f, 0f, 1.6f, 0.16f),
            (0f, 0f, 0f, 0.06f, 0f, 1.15f, 1.4f),
            (0f, 0f, 0f, 0.03f, 0.04f, 1.45f, 1.3f),
            (0f, 0f, 0f, 0.16f, 0f, 1.4f, 0.75f),
            (0f, -2.6f, 0f, 0f, 0f, 1f, 1f),
            (-18f, 0.35f, 0f, 0f, 0f, 1f, 1.2f),
            (-24f, 0.12f, -0.05f, 0.03f, 0f, 1.18f, 1.1f),
            (-30f, 0.25f, 0f, 0.07f, 0f, 1.12f, 1.15f),
            (38f, -0.1f, -0.25f, 0.02f, 0f, 1.02f, 0.85f),
            (42f, 0.2f, 0f, 0.03f, 0f, 0.8f, 1f),
            (12f, 0f, 0f, 0.02f, 0f, 1f, 1f),
            (0f, 0f, 0f, 0f, 0f, 1f, 1f),
            (0f, 0f, 0f, 0.05f, 0.06f, 1.05f, 1.05f),
            (0f, 0f, 0f, 0f, 0f, 1.35f, 0.55f),
            (4f, 0f, 0f, 0f, 0f, 1.12f, 0.6f),
            (36f, 0.05f, 0.2f, 0.06f, 0f, 1f, 0.95f),
        };

        /// <summary>지을 자세 (기믹 단계가 정함)</summary>
        EnemyPose _pose;

        /// <summary>지금 몸 (숙인 각도, 높이, 앞으로 내민 거리)</summary>
        Vector3 _posture;

        /// <summary>지금 몸집 (옆으로 부푼 배율, 위로 부푼 배율)</summary>
        Vector2 _girth = Vector2.one;

        /// <summary>몸을 튼 각도 (도. 휘도는 동안은 0~360)</summary>
        float _turn;

        /// <summary>몸에서 따로 움직이는 부분 (꼬리. 없으면 빈 배열)</summary>
        LimbSequence[] _limbs;

        /// <summary>들썩임 시간 (초)</summary>
        float _shakeTime;

        #region UpdatePose - 지금 단계의 자세로 부드럽게 바꿈 (기본 행동으로 때릴 준비 중이면 준비 자세, 숨어 있으면 엎드린 자세, 떠나기 전에 울면 고개를 든 자세, 쉬면 웅크린 자세). 따로 움직이는 부분도 같이 맞춤. 상태 이상 공격 빠르기로 흘러서 빙결이면 그대로 굳음
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdatePose(float dt)
        {
            dt *= _unit.AttackRate;
            // 지을 자세와 그 모양
            EnemyPose pose = _wind > 0f ? EnemyPose.Ready : IsLurking ? EnemyPose.Low : IsCrying ? EnemyPose.Warn : IsResting ? EnemyPose.Rest : _pose;
            var goal = Poses[(int)pose];
            // 이번 프레임에 줄어드는 남은 차이의 비율
            float closing = 1f - Mathf.Exp(-PoseSpeed * dt);
            foreach (LimbSequence limb in _limbs) limb.Follow(pose, closing);
            // 몸을 튼 각도가 바뀌었는지
            bool turned = TurnBody(pose, dt);
            // 지을 몸
            Vector3 to = new(goal.pitch, goal.lift, goal.forward);
            // 될 몸집
            Vector2 girth = new(goal.wide, goal.tall);
            if (!turned && goal.shake <= 0f && goal.stomp <= 0f && (to - _posture).sqrMagnitude < PoseSettled && (girth - _girth).sqrMagnitude < PoseSettled) return;
            _posture = Vector3.Lerp(_posture, to, closing);
            SetGirth(Vector2.Lerp(_girth, girth, closing));
            _shakeTime += dt;
            // 앞뒤로 들썩인 거리, 위로 구른 높이
            float shake = Mathf.Sin(_shakeTime * ShakeSpeed) * goal.shake;
            float stomp = Mathf.Abs(Mathf.Sin(_shakeTime * ShakeSpeed * 0.5f)) * goal.stomp;
            _visual.SetLocalPositionAndRotation(new Vector3(0f, _posture.y + stomp, _posture.z + shake) * Size, Quaternion.Euler(_posture.x, _turn, 0f));
        }
        #endregion

        #region TurnBody - 도형을 튼 각도를 맞춤: 휘도는 자세면 계속 돌고(돌던 바퀴는 자세가 바뀌어도 마저 돎), 트는 자세면 옆으로 틀고, 아니면 앞을 보게 되돌림. 각도가 바뀌었으면 true
        /// <param name="pose">지을 자세</param>
        /// <param name="dt">흐를 시간 (초, 상태 이상 공격 빠르기를 곱한 것)</param>
        bool TurnBody(EnemyPose pose, float dt)
        {
            // 지난 각도
            float before = _turn;
            if (pose == EnemyPose.Whirl || _turn > 0f) _turn += WhirlSpeed * dt;
            else _turn = Mathf.MoveTowards(_turn, pose == EnemyPose.Coil ? CoilTurn : 0f, CoilSpeed * dt);
            if (_turn >= 360f) _turn = 0f;
            return _turn != before;
        }
        #endregion

        #region SetGirth - 몸집이 바뀌었으면 맞춤
        /// <param name="girth">옆으로 부푼 배율, 위로 부푼 배율</param>
        void SetGirth(Vector2 girth)
        {
            if (girth == _girth) return;
            _girth = girth;
            FitGirth();
        }
        #endregion

        #region FitGirth - 도형·콜라이더 높이·겨눌 높이를 지금 몸집에 맞춤. 콜라이더는 위 끝을 보이는 높이에 맞춰서, 납작하면 아래쪽이 땅에 묻힘 (사람이 밟고 지나가게)
        void FitGirth()
        {
            _visual.localScale = new Vector3(_girth.x, _girth.y, _girth.x) * Size;
            // 콜라이더 높이 (m)
            float height = BaseHeight * Size * _girth.y;
            _collider.height = height;
            _collider.center = Vector3.up * (height - Mathf.Max(height * 0.5f, _collider.radius));
            _unit.Height = _girth.y * _sizeScale;
        }
        #endregion
    }
}
