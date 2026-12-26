using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '날아오르기' (와이번·하피): 땅에 떨어진 지 정한 시간이 지나면 날개를 펴고 하늘로 날아오름. 태어나서 아직 안 날았으면 바로 함. 둥지에서 쉬는 때면 안 함</summary>
    public sealed partial class TakeOffGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum TakeOffStep
        {
            /// <summary>날개 펴기</summary>
            Spread,

            /// <summary>날아오르기</summary>
            Rise,
        }

        /// <summary>땅에 떨어진 다음 이만큼 지나야 날아오름 (초)</summary>
        [SerializeField, Min(0f)] float _groundSeconds = 15f;

        /// <summary>날개를 펴는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _spreadSeconds = 1f;

        /// <summary>날아오르는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _height = 12f;

        /// <summary>날아오르는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _riseSpeed = 6f;

        /// <summary>지금 단계</summary>
        TakeOffStep _step;

        /// <summary>날개를 다 펴기까지 남은 시간 (초)</summary>
        float _left;

        /// <summary>다 오른 자리</summary>
        Vector3 _top;

        #region CanStart - 땅에 있고, 내려선 지 정한 시간이 지났고, 쉬는 때가 아닌지
        public override bool CanStart() => !Body.IsAloft && Body.GroundedSeconds >= _groundSeconds && !Body.WantsRest;
        #endregion

        #region Enter - 날개 펴기부터
        public override void Enter()
        {
            _step = TakeOffStep.Spread;
            _left = _spreadSeconds;
            _top = Body.transform.position + Vector3.up * _height;
            Body.BeginStep(EnemyPose.Raise);
        }
        #endregion

        #region Tick - 제자리에서 날개를 펴고 곧게 오름. 다 올랐으면 끝
        public override bool Tick(float dt)
        {
            if (_step == TakeOffStep.Rise) return !Body.Fly(_top, _riseSpeed, dt);
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            if (_left > 0f) return true;
            _step = TakeOffStep.Rise;
            Body.BeginStep(EnemyPose.Warn);
            return true;
        }
        #endregion
    }
}
