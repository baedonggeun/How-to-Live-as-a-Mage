using UnityEngine;

namespace Mage
{
    /// <summary>무리 캡슐이 몬스터에게 시킨 일 (전초기지 밖 무리만. 파티를 알아채면 싸움이 먼저)</summary>
    public enum WildErrand
    {
        /// <summary>없음</summary>
        None,

        /// <summary>다른 몬스터를 쫓아가 뭄 (사냥, 다툼)</summary>
        Catch,

        /// <summary>시체를 먹음</summary>
        Eat,

        /// <summary>더 센 짐승에게 먹던 것을 내주고 물러나 기다림</summary>
        Yield,

        /// <summary>시체를 둥지로 가져감</summary>
        Haul,
    }

    // 시킨 일 (전초기지 밖 무리만): 무리 캡슐이 쫓을 몬스터나 먹을 시체를 알려 주면 사냥 기믹이, 둥지로 가져갈 시체를 알려 주면 물건 가져가기 기믹이 그대로 함
    public sealed partial class EnemyController
    {
        /// <summary>시킨 일</summary>
        public WildErrand Errand { get; private set; }

        /// <summary>쫓을 몬스터, 가져갈 시체 (다른 일이면 null)</summary>
        public EnemyController Quarry { get; private set; }

        /// <summary>먹을 시체가 있는 곳 (먹거나 물러나 기다리는 일일 때)</summary>
        public Vector3 Meal { get; private set; }

        #region Catch - 이 몬스터를 쫓아가 물게 함
        /// <param name="quarry">쫓을 몬스터</param>
        public void Catch(EnemyController quarry)
        {
            Errand = WildErrand.Catch;
            Quarry = quarry;
        }
        #endregion

        #region Eat - 이 시체를 먹게 함
        /// <param name="meal">시체가 있는 곳</param>
        public void Eat(Vector3 meal)
        {
            Errand = WildErrand.Eat;
            Quarry = null;
            Meal = meal;
        }
        #endregion

        #region Yield - 먹던 시체에서 물러나 기다리게 함
        /// <param name="meal">시체가 있는 곳</param>
        public void Yield(Vector3 meal)
        {
            Errand = WildErrand.Yield;
            Quarry = null;
            Meal = meal;
        }
        #endregion

        #region Haul - 이 시체를 둥지로 가져가게 함
        /// <param name="corpse">가져갈 시체</param>
        public void Haul(EnemyController corpse)
        {
            Errand = WildErrand.Haul;
            Quarry = corpse;
        }
        #endregion

        #region Dismiss - 시킨 일을 그만두고 있을 곳으로 돌아가게 함
        public void Dismiss()
        {
            Errand = WildErrand.None;
            Quarry = null;
            if (_state == EnemyState.Idle) Depart();
        }
        #endregion
    }
}
