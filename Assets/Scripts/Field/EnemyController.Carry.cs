using UnityEngine;

namespace Mage
{
    // 금화 나르기 (줍는 몬스터): 같은 층에 떨어진 금화로 가서 줍고, 같은 층의 보관 장소로 가져감. 날아서 둥지로 가져가는 종은 그 기믹이 여기의 줍기와 내려놓기를 씀
    public sealed partial class EnemyController
    {
        /// <summary>떨어진 금화를 주웠다고 칠 거리 (m)</summary>
        const float PickupDistance = 1.5f;

        /// <summary>보관 장소에 닿았다고 칠 거리 (m)</summary>
        const float StoreDistance = 3f;

        /// <summary>주울 떨어진 금화 지점 (없거나 다른 층이면 null. 숲 위에 띄운 평지나 숲 밑 던전에서 숲의 금화를 안 줍게)</summary>
        public Transform Loot => OnLevel(_service.Loot);

        /// <summary>금화를 가져갈 보관 장소 (없거나 다른 층이면 null: 들고만 다님)</summary>
        Transform Stash => OnLevel(_service.StashPoint);

        #region UpdateFetch - 떨어진 금화로 감. 닿으면 다 주워 가져가기 (보관 장소가 없으면 쉼). 금화가 없어졌으면 쉼
        void UpdateFetch()
        {
            if (TryNotice()) return;
            // 떨어진 금화 지점
            Transform loot = Loot;
            if (loot == null)
            {
                _state = EnemyState.Idle;
                return;
            }
            if (DistanceTo(loot.position) <= PickupDistance)
            {
                PickLoot();
                _state = CarriedGold > 0 && Stash != null ? EnemyState.Carry : EnemyState.Idle;
                _repath = 0f;
                return;
            }
            if (_repath > 0f) return;
            _repath = RepathSeconds;
            MoveTo(loot.position, Speed);
        }
        #endregion

        #region UpdateCarry - 보관 장소로 감. 닿으면 보관하고 집으로 돌아가며 쉼
        void UpdateCarry()
        {
            if (TryNotice()) return;
            // 보관 장소
            Transform stash = Stash;
            if (stash == null)
            {
                _state = EnemyState.Idle;
                return;
            }
            if (DistanceTo(stash.position) <= StoreDistance)
            {
                _service.StoreLoot(CarriedGold);
                CarriedGold = 0;
                _state = EnemyState.Idle;
                MoveTo(_home, Speed * WanderSpeedScale);
                return;
            }
            if (_repath > 0f) return;
            _repath = RepathSeconds;
            MoveTo(stash.position, Speed);
        }
        #endregion

        #region PickLoot - 떨어진 금화를 다 주워 듦
        public void PickLoot() => CarriedGold += _service.TakeLoot();
        #endregion

        #region LayLoot - 들고 있는 금화를 그 자리에 내려놓음 (하늘이면 바로 아래 땅에. 안 들고 있으면 아무 일 없음)
        public void LayLoot()
        {
            if (CarriedGold <= 0) return;
            _service.DropLoot(IsAloft ? FieldService.Below(transform.position) : transform.position, CarriedGold);
            CarriedGold = 0;
        }
        #endregion

        #region OnLevel - 이 적과 같은 층에 있는 곳이면 그대로, 없거나 다른 층이면 null
        /// <param name="point">볼 곳 (없으면 null)</param>
        Transform OnLevel(Transform point) => point != null && FieldService.SameLevel(point.position, transform.position) ? point : null;
        #endregion
    }
}
