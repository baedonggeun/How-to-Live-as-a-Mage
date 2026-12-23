using UnityEngine;

namespace Mage
{
    // 금화 나르기 (줍는 몬스터): 같은 층에 떨어진 금화로 가서 줍고, 같은 층의 보관 장소로 가져감
    public sealed partial class EnemyController
    {
        /// <summary>떨어진 금화를 주웠다고 칠 거리 (m)</summary>
        const float PickupDistance = 1.5f;

        /// <summary>보관 장소에 닿았다고 칠 거리 (m)</summary>
        const float StoreDistance = 3f;

        /// <summary>주울 떨어진 금화 지점 (없거나 다른 층이면 null. 숲 위에 띄운 평지나 숲 밑 던전에서 숲의 금화를 안 줍게)</summary>
        Transform Loot => OnLevel(_service.Loot);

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
            if (FlatDistance(loot.position) <= PickupDistance)
            {
                CarriedGold += _service.TakeLoot();
                _state = CarriedGold > 0 && Stash != null ? EnemyState.Carry : EnemyState.Idle;
                _repath = 0f;
                return;
            }
            if (_repath > 0f) return;
            _repath = RepathSeconds;
            MoveTo(loot.position, Monster.Speed);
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
            if (FlatDistance(stash.position) <= StoreDistance)
            {
                _service.StoreLoot(CarriedGold);
                CarriedGold = 0;
                _state = EnemyState.Idle;
                MoveTo(_home, Monster.Speed * WanderSpeedScale);
                return;
            }
            if (_repath > 0f) return;
            _repath = RepathSeconds;
            MoveTo(stash.position, Monster.Speed);
        }
        #endregion

        #region OnLevel - 이 적과 같은 층에 있는 곳이면 그대로, 없거나 다른 층이면 null
        /// <param name="point">볼 곳 (없으면 null)</param>
        Transform OnLevel(Transform point) => point != null && FieldService.SameLevel(point.position, transform.position) ? point : null;
        #endregion
    }
}
