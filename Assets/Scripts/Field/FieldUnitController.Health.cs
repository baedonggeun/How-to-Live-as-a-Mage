using UnityEngine;

namespace Mage
{
    // 남은 체력: 전초기지 밖을 나갔다 들어와도 이어지게 비율로 내주고 받음
    public sealed partial class FieldUnitController
    {
        /// <summary>남은 체력 (전체 체력 대비, 0~1)</summary>
        public float HpRatio => MaxHp > 0f ? Hp / MaxHp : 0f;

        #region SetHpRatio - 지금 체력을 전체 체력 대비 비율로 정함 (다친 채로 들어올 때. 맞음·죽음 알림 없음)
        /// <param name="ratio">남은 체력 (0~1)</param>
        public void SetHpRatio(float ratio) => Hp = MaxHp * Mathf.Clamp01(ratio);
        #endregion
    }
}
