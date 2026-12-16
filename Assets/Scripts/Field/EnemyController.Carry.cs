using UnityEngine;

namespace Mage
{
    // 금화 나르기 (줍는 몬스터): 떨어진 금화로 가서 줍고 보관 장소로 가져감
    public sealed partial class EnemyController
    {
        /// <summary>떨어진 금화를 주웠다고 칠 거리 (m)</summary>
        const float PickupDistance = 1.5f;

        /// <summary>보관 장소에 닿았다고 칠 거리 (m)</summary>
        const float StoreDistance = 3f;

        #region UpdateFetch - 떨어진 금화로 감. 닿으면 다 주워 가져가기 (보관 장소가 없으면 쉼). 금화가 없어졌으면 쉼
        void UpdateFetch()
        {
            if (TryNotice()) return;
            // 떨어진 금화 지점
            Transform loot = _service.Loot;
            if (loot == null)
            {
                _state = EnemyState.Idle;
                return;
            }
            if (FlatDistance(loot.position) <= PickupDistance)
            {
                CarriedGold += _service.TakeLoot();
                _state = CarriedGold > 0 && _service.StashPoint != null ? EnemyState.Carry : EnemyState.Idle;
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
            Transform stash = _service.StashPoint;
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
    }
}
