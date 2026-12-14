using System;
using UnityEngine;

namespace Mage
{
    /// <summary>마나 캡슐 (MonoBehaviour 아님. 상태가 만들어 현장 시전·메모라이즈 칸에 넘김): 마나 판 데이터를 받아 쓰고 채움. 저절로 안 참 (자고 일어나거나 죽었다 깨어나면 가득은 상태가, 마나 회복 주문은 현장 시전이 부름). 씬을 나갔다 들어와도, 숲에서 밤을 넘겨도 그대로</summary>
    public sealed partial class ManaService
    {
        /// <summary>마나 판 데이터</summary>
        readonly ManaEntry _data;

        /// <summary>지금 마나</summary>
        public float Value => _data.Value;

        /// <summary>최대 마나</summary>
        public float Max => ManaEntry.Max;

        /// <summary>가득 찼는지</summary>
        public bool IsFull => _data.Value >= ManaEntry.Max;

        #region ManaService - 마나 판 데이터를 받음
        /// <param name="data">마나 판 데이터</param>
        public ManaService(ManaEntry data) => _data = data ?? throw new ArgumentNullException(nameof(data));
        #endregion

        #region CanAfford - 이만큼 쓸 수 있는지 (0 이하면 늘 됨: 마나 회복은 마나가 0이어도 뜸)
        /// <param name="cost">쓸 마나</param>
        public bool CanAfford(float cost) => cost <= 0f || _data.Value >= cost;
        #endregion

        #region Spend - 마나를 씀 (0 밑으로는 안 내려감)
        /// <param name="cost">쓸 마나</param>
        public void Spend(float cost) => _data.Value = Mathf.Max(0f, _data.Value - Mathf.Max(0f, cost));
        #endregion

        #region Gain - 마나를 채움 (최대까지)
        /// <param name="amount">채울 마나</param>
        public void Gain(float amount) => _data.Value = Mathf.Min(ManaEntry.Max, _data.Value + Mathf.Max(0f, amount));
        #endregion

        #region Refill - 마나를 가득 채움 (침대에서 자고 일어남·죽었다가 깨어남)
        public void Refill() => _data.Value = ManaEntry.Max;
        #endregion
    }
}
