using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '숲 닫기' (드라이어드): 누가 숲을 해쳤고 파티가 숲 안에 있으면 나무에서 내려와 두 팔을 들고(준비) 숲 둘레의 나무 사이마다 가시덤불을 솟게 함. 싸움마다 한 번이고, 다른 드라이어드가 먼저 닫았으면 그만둠. 숲 밖에서 태어났으면 안 함</summary>
    public sealed partial class CloseGroveGimmick : EnemyGimmick
    {
        /// <summary>그 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>팔을 드는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _raiseSeconds = 1f;

        /// <summary>사는 숲 (숲 밖에서 태어났으면 null)</summary>
        GroveController _grove;

        /// <summary>팔을 드는 남은 시간 (초)</summary>
        float _left;

        #region Bind - 태어난 자리가 든 숲을 찾음
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _grove = field.GroveAt(body.transform.position);
        }
        #endregion

        #region CanStart - 누가 숲을 해쳤고, 알아챈 사람이 있고, 아직 안 닫았고, 닫으면 갇힐 사람이 있는지
        public override bool CanStart() => _grove != null && _grove.IsHarmed && !_grove.IsClosed && Body.Noticed != null && _grove.CanTrap;
        #endregion

        #region Enter - 팔 들기부터 (나무에 있었으면 땅에 내려선 다음)
        public override void Enter()
        {
            _left = _raiseSeconds;
            Body.BeginStep(EnemyPose.Raise);
        }
        #endregion

        #region Tick - 땅에 내려서서 알아챈 사람을 보며 팔을 듦. 다 들면 숲을 닫고 끝
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (!Body.Drop(dt)) return true;
            if (_grove.IsClosed || Body.Noticed == null) return false;
            Body.Halt();
            Body.Turn(Body.Noticed.transform.position - Body.transform.position, TurnSpeed, dt);
            _left -= dt * Body.Unit.AttackRate;
            if (_left > 0f) return true;
            _grove.Close();
            return false;
        }
        #endregion
    }
}
