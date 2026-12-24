using System;
using UnityEngine;

namespace Mage
{
    /// <summary>남은 체력 캡슐 (MonoBehaviour 아님. 상태가 만듦): 남은 체력 판 데이터를 받아, 전초기지 밖에서 나갈 때 마법사와 모험가의 남은 체력을 적어 두고 다음에 나갈 때 돌려줌. 자고 일어나거나 죽었다 깨어나면 모두 가득 (상태가 부름). 밖에 있는 동안의 체력은 몸(FieldUnitController)이 맡음</summary>
    public sealed partial class HealthService
    {
        /// <summary>남은 체력 판 데이터</summary>
        readonly HealthEntry _data;

        /// <summary>마법사의 남은 체력 (0~1)</summary>
        public float Player => _data.Player;

        #region HealthService - 남은 체력 판 데이터를 받음
        /// <param name="data">남은 체력 판 데이터</param>
        public HealthService(HealthEntry data) => _data = data ?? throw new ArgumentNullException(nameof(data));
        #endregion

        #region Of - 모험가의 남은 체력 (0~1. 적어 둔 것이 없으면 가득)
        /// <param name="member">모험가</param>
        public float Of(MercenaryEntry member) => _data.Members.TryGetValue(member, out float ratio) ? ratio : 1f;
        #endregion

        #region KeepPlayer - 마법사의 남은 체력을 적어 둠
        /// <param name="ratio">남은 체력 (0~1)</param>
        public void KeepPlayer(float ratio) => _data.Player = Mathf.Clamp01(ratio);
        #endregion

        #region KeepMember - 모험가의 남은 체력을 적어 둠
        /// <param name="member">모험가</param>
        /// <param name="ratio">남은 체력 (0~1)</param>
        public void KeepMember(MercenaryEntry member, float ratio) => _data.Members[member] = Mathf.Clamp01(ratio);
        #endregion

        #region Refill - 모두 가득 채움 (침대에서 자고 일어남·죽었다가 깨어남)
        public void Refill()
        {
            _data.Player = 1f;
            _data.Members.Clear();
        }
        #endregion
    }
}
