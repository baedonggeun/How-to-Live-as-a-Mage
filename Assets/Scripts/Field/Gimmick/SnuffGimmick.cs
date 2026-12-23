using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '횃불 끄기' (아울베어): 켜진 횃불이 가까이 있으면 멈춰 서서 포효함(예고). 포효에 둘레의 횃불이 다 꺼져서, 그다음은 어둠 속에서 싸움. 모험가가 다시 붙이면 또 함</summary>
    public sealed partial class SnuffGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum SnuffStep
        {
            /// <summary>멈춰 서기</summary>
            Stop,
            /// <summary>포효하기 (예고, 횃불이 꺼짐)</summary>
            Roar,
        }

        /// <summary>횃불 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>켜진 횃불이 이 안에 있으면 멈춰 섬 (m)</summary>
        [SerializeField, Min(0f)] float _nearDistance = 12f;

        /// <summary>포효에 횃불이 꺼지는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _roarDistance = 25f;

        /// <summary>멈춰 서 있는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _stopSeconds = 0.7f;

        /// <summary>포효하는 시간 (초). 멈춰 선 때부터 덤비기까지가 예고 2~3초</summary>
        [SerializeField, Min(0f)] float _roarSeconds = 1.6f;

        /// <summary>지금 단계</summary>
        SnuffStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>보고 있는 횃불</summary>
        TorchView _torch;

        #region CanStart - 켜진 횃불이 가까이 있는지
        public override bool CanStart() => Field.NearestTorch(Body.transform.position, _nearDistance) != null;
        #endregion

        #region Enter - 멈춰 서기부터
        public override void Enter()
        {
            _torch = Field.NearestTorch(Body.transform.position, _nearDistance);
            Begin(SnuffStep.Stop, EnemyPose.Low, _stopSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">시작할 단계</param>
        /// <param name="pose">그 단계의 자세</param>
        /// <param name="seconds">그 단계의 시간 (초)</param>
        void Begin(SnuffStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 제자리에서 횃불을 보며 멈춰 섰다가 포효함 (상태 이상 공격 빠르기로 흐름). 포효하는 순간 횃불이 꺼지고, 다 포효했으면 끝
        public override bool Tick(float dt)
        {
            Body.Halt();
            if (_torch != null) Body.Turn(_torch.transform.position - Body.transform.position, TurnSpeed, dt);
            _left -= dt * Body.Unit.AttackRate;
            if (_left > 0f) return true;
            if (_step == SnuffStep.Roar) return false;
            Field.BlowOutTorches(Body.transform.position, _roarDistance);
            Begin(SnuffStep.Roar, EnemyPose.Roar, _roarSeconds);
            return true;
        }
        #endregion
    }
}
