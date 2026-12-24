using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>적이 하는 특별한 행동 하나(기믹)의 공통 틀. 적 프리팹에 붙이면 되고, 붙인 차례(인스펙터 위에서부터)가 고르는 차례. 안은 단계가 있는 작은 FSM이고 여러 종이 같이 씀 (종마다 다른 조건·수치는 인스펙터 값). Update·코루틴을 두지 않고, 고르기·돌리기·끝내기를 몸(EnemyController)이 부를 때만 돎</summary>
    [RequireComponent(typeof(EnemyController))]
    public abstract partial class EnemyGimmick : MonoBehaviour
    {
        /// <summary>이 기믹을 하는 몸</summary>
        protected EnemyController Body { get; private set; }

        /// <summary>현장 규칙 (가까운 사람·무리 물어보기)</summary>
        protected FieldService Field { get; private set; }

        /// <summary>지금은 더 위의 기믹으로 못 넘어가는지 (달리기 시작한 돌진. 보통은 언제든 넘어감)</summary>
        public virtual bool Locked => false;

        /// <summary>파티와 싸우는 기믹인지 (달아나기는 아님: 전투 상황과 노리는 적에 안 셈)</summary>
        public virtual bool Fights => true;

        #region Bind - 몸과 현장 규칙을 받음 (적이 태어나거나 다시 일어날 때 몸이 부름. 여러 번 불려도 됨)
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public virtual void Bind(EnemyController body, FieldService field)
        {
            Body = body != null ? body : throw new System.ArgumentNullException(nameof(body));
            Field = field ?? throw new System.ArgumentNullException(nameof(field));
        }
        #endregion

        #region Flow - 이 기믹을 하는 중이든 아니든 매 프레임 흐름 (다음에 또 하기까지의 시간). 고르기 바로 전에 부름. 보통은 없음
        /// <param name="dt">프레임 시간 (초)</param>
        public virtual void Flow(float dt)
        {
        }
        #endregion

        #region CanStart - 지금 할 수 있는지 (기획 표의 '이럴 때'). 0.2초마다, 깨어날 때, 기믹이 끝난 다음 프레임에 물음. 아무것도 바꾸지 않음
        public abstract bool CanStart();
        #endregion

        #region Enter - 첫 단계를 시작함
        public abstract void Enter();
        #endregion

        #region Tick - 지금 단계를 한 프레임 돌림. 기믹이 끝났으면 false (다음 프레임에 다시 고름)
        /// <param name="dt">프레임 시간 (초)</param>
        public abstract bool Tick(float dt);
        #endregion

        #region Exit - 끝났거나, 더 위의 기믹으로 넘어가거나, 죽음 (잡고 있던 것을 놓는 곳)
        public virtual void Exit()
        {
        }
        #endregion

        #region Spawn - 싸우다가 태어나는 몬스터 하나를 그 자리에 가까운 걸을 수 있는 땅에 놓고 시작시킴 (갈라진 슬라임, 족장의 부하). 이 몸이 알아챈 사람이 있으면 바로 쫓음
        /// <param name="prefab">몬스터 프리팹</param>
        /// <param name="monster">몬스터 데이터</param>
        /// <param name="at">놓을 자리</param>
        /// <param name="pack">무리 번호</param>
        protected EnemyController Spawn(EnemyController prefab, MonsterSO monster, Vector3 at, int pack)
        {
            // 태어난 몬스터
            EnemyController born = Instantiate(prefab, FieldService.Sample(at), Body.transform.rotation);
            SceneManager.MoveGameObjectToScene(born.gameObject, gameObject.scene);
            born.Init(monster, Field, string.Empty, pack);
            if (Body.Noticed != null) born.Wake(Body.Noticed);
            return born;
        }
        #endregion
    }
}
