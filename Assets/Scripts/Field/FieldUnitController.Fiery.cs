using UnityEngine;

namespace Mage
{
    // 불의 몸 (샐러맨더): 불 주문은 거의 안 아프고 화상에 안 걸림. 물 주문에 맞으면 식어서 느려짐 (주문에 딸린 상태 이상이 있으면 그것부터)
    public sealed partial class FieldUnitController
    {
        /// <summary>불의 몸이 불 주문에서 받는 피해 배율 (임시)</summary>
        const float FireResist = 0.25f;

        /// <summary>불의 몸인지</summary>
        [SerializeField] bool _fiery;

        #region Temper - 불의 몸이면 맞은 주문을 바꿈: 불은 피해가 줄고 화상이 안 걸림, 물은 식음이 걸림
        /// <param name="element">주문 원소</param>
        /// <param name="damage">바꿀 피해</param>
        /// <param name="status">바꿀 상태 이상</param>
        void Temper(SpellElement element, ref float damage, ref FieldStatus status)
        {
            if (!_fiery) return;
            if ((element & SpellElement.Fire) != 0)
            {
                damage *= FireResist;
                if (status == FieldStatus.Burn) status = FieldStatus.None;
            }
            if ((element & SpellElement.Water) != 0 && status == FieldStatus.None) status = FieldStatus.Chill;
        }
        #endregion
    }
}
