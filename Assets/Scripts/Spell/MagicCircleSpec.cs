using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>주문 하나의 마법진 배치 (MagicCircleLayoutCalculator.Build가 만듦): 룬 그림을 그릴 칸들(핵심 먼저, 확장 띠는 시계 방향 차례)과 미리 그려진 바탕 획(가운데 겹원·안쪽 원·겹줄 살·홑줄·점·재료 원). 장식은 주문과 상관없어 따로 (Decoration)</summary>
    public readonly struct MagicCircleSpec
    {
        /// <summary>칸 (없으면 null)</summary>
        readonly MagicCircleSlotSpec[] _slots;

        /// <summary>바탕 획 (없으면 null)</summary>
        readonly Vector2[][] _frame;

        /// <summary>룬 그림을 그릴 칸 (핵심 먼저. 빈 배치면 빔)</summary>
        public IReadOnlyList<MagicCircleSlotSpec> Slots => _slots ?? Array.Empty<MagicCircleSlotSpec>();

        /// <summary>바탕 획 (마법진 단위. 빈 배치면 빔)</summary>
        public IReadOnlyList<Vector2[]> Frame => _frame ?? Array.Empty<Vector2[]>();

        #region MagicCircleSpec - 칸·바탕 획을 받아 만듦
        /// <param name="slots">칸</param>
        /// <param name="frame">바탕 획</param>
        public MagicCircleSpec(MagicCircleSlotSpec[] slots, Vector2[][] frame)
        {
            _slots = slots;
            _frame = frame;
        }
        #endregion
    }
}
