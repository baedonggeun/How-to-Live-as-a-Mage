using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '뿔나팔 불고 습격' (고블린): 무리가 파티를 먼저 봤는데 훨씬 많으면, 무리의 첫째가 뿔나팔을 불고(예고) 나머지는 들썩이다가, 다 불면 소리가 들리는 같은 자리의 고블린까지 다 함께 덤빔</summary>
    public sealed partial class HornGimmick : EnemyGimmick
    {
        /// <summary>파티 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>뿔나팔을 부는 시간 (초, 예고)</summary>
        [SerializeField, Min(0f)] float _blowSeconds = 2f;

        /// <summary>다 불 때까지 남은 시간 (초)</summary>
        float _left;

        /// <summary>이 몸이 뿔나팔을 부는지</summary>
        bool _blows;

        #region CanStart - 무리가 습격하기로 했는지
        public override bool CanStart() => Body.Scheme == WildScheme.Raid && Body.Noticed != null;
        #endregion

        #region Enter - 무리의 첫째는 뿔나팔을 불고, 나머지는 들썩임
        public override void Enter()
        {
            _blows = Field.PackOf(Body).Rank == 0;
            _left = _blowSeconds;
            Body.BeginStep(_blows ? EnemyPose.Raise : EnemyPose.Alarm);
        }
        #endregion

        #region Tick - 서서 파티 쪽을 봄 (상태 이상 공격 빠르기로 흐름). 다 불었으면 다 함께 덤비고 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            // 알아챈 사람
            FieldUnitController person = Body.Noticed;
            if (person == null || Body.Scheme != WildScheme.Raid) return false;
            Body.Halt();
            Body.Turn(person.transform.position - Body.transform.position, TurnSpeed, dt);
            _left -= dt * Body.Unit.AttackRate;
            if (_left > 0f) return true;
            if (_blows) Field.Rouse(Body, person);
            else Body.Attack();
            return false;
        }
        #endregion
    }
}
