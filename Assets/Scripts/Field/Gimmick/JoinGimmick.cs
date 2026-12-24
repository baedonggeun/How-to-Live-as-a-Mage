using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '퀸에게 가기' (슬라임): 슬라임 퀸이 부르면 깔려 있거나 싸우던 것을 그만두고 퀸에게 가고, 닿으면 퀸에게 합쳐져 없어짐. 사람을 가두고 있거나, 타거나 얼었으면 못 감. 가다가 그렇게 되거나 칼에 베이거나, 퀸이 쓰러지거나 그만 부르면 하던 대로 돌아감. 부르는 퀸이 없으면 아무 일도 안 함</summary>
    public sealed partial class JoinGimmick : EnemyGimmick
    {
        /// <summary>닿은 것으로 칠 여유 (m, 두 몸 반지름 밖)</summary>
        const float TouchGap = 0.3f;

        /// <summary>퀸에게 가는 속도 (m/s)</summary>
        [SerializeField, Min(0f)] float _speed = 5f;

        /// <summary>부른 퀸 (안 불렸으면 null)</summary>
        EnemyController _caller;

        /// <summary>가는 동안은 안 싸움</summary>
        public override bool Fights => false;

        /// <summary>지금 부르면 가는지 (벌써 불렸거나, 사람을 가두고 있거나, 타거나 얼었으면 아님)</summary>
        public bool CanAnswer => _caller == null && Body.Held == null && !Stiff;

        /// <summary>타거나 얼어서 못 합쳐지는지</summary>
        bool Stiff => Body.Unit.HasStatus(FieldStatus.Burn) || Body.Unit.HasStatus(FieldStatus.Freeze);

        #region Bind - 안 불린 몸으로 시작함
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _caller = null;
        }
        #endregion

        #region Answer - 퀸이 부름: 다음 프레임에 퀸에게 가기 시작함
        /// <param name="caller">부른 퀸</param>
        public void Answer(EnemyController caller)
        {
            _caller = caller;
            Body.Recheck();
        }
        #endregion

        #region Dismiss - 퀸이 그만 부름 (다른 퀸이 부른 것이면 무시)
        /// <param name="caller">불렀던 퀸</param>
        public void Dismiss(EnemyController caller)
        {
            if (_caller == caller) _caller = null;
        }
        #endregion

        #region IsComing - 그 퀸에게 가고 있는지 (방금 타거나 얼었으면 아님)
        /// <param name="caller">부른 퀸</param>
        public bool IsComing(EnemyController caller) => _caller == caller && Body.Unit.IsAlive && !Stiff;
        #endregion

        #region Touches - 그 퀸에게 닿았는지
        /// <param name="caller">부른 퀸</param>
        public bool Touches(EnemyController caller) => Body.DistanceTo(caller.transform.position) <= Body.Unit.Radius + caller.Unit.Radius + TouchGap;
        #endregion

        #region Merge - 퀸에게 합쳐져 현장 등록에서 빠지고 없어짐 (쓰러진 것이 아니라서 죽음 알림은 없음). 남아 있던 체력을 돌려줌
        public float Merge()
        {
            // 남은 체력
            float hp = Body.Unit.Hp;
            Body.GiveUp();
            Field.RemoveEnemy(Body);
            Destroy(Body.gameObject);
            return hp;
        }
        #endregion

        #region Flow - 퀸이 쓰러졌거나, 이 몸이 타거나 얼거나 둘로 갈라졌으면 안 감
        /// <param name="dt">프레임 시간 (초)</param>
        public override void Flow(float dt)
        {
            if (_caller != null && (!_caller.Unit.IsAlive || Stiff || Body.Unit.Cover == FieldCover.Inside)) _caller = null;
        }
        #endregion

        #region CanStart - 퀸이 불렀는지
        public override bool CanStart() => _caller != null;
        #endregion

        #region Enter - 몸을 세우고 감
        public override void Enter() => Body.BeginStep(EnemyPose.Stand);
        #endregion

        #region Tick - 퀸에게 감. 갈 일이 없어졌으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (_caller == null) return false;
            Body.Walk(_caller.transform.position, _speed);
            return true;
        }
        #endregion

        #region Exit - 칼에 베여 나뉘거나 쓰러졌으면 더 안 감
        public override void Exit() => _caller = null;
        #endregion
    }
}
