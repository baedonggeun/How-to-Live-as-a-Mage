using System;
using UnityEngine;

namespace Mage
{
    // 물가: 걸어서는 못 들어가는 자리(깊은 물) 앞에서 멈추고, 비스듬히 걸으면 물가를 따라감. 떨어지거나 밀려나서는 들어감
    public sealed partial class PlayerController
    {
        /// <summary>걸어서 못 들어가는 자리인지 묻는 법 (숲 상태가 넣음: 깊은 물. 없으면 어디든 걸어 들어감)</summary>
        public Func<Vector3, bool> ShoreSource { get; set; }

        #region KeepOut - 못 들어가는 자리로 가는 걸음이면 동서와 남북 가운데 갈 수 있는 쪽만 남김 (땅 지도가 네모 칸이라 물가를 따라 걷게 됨). 둘 다 되면 큰 쪽, 둘 다 안 되면 안 움직임
        /// <param name="at">지금 자리</param>
        /// <param name="step">이번 걸음 (평면)</param>
        /// <param name="blocked">못 들어가는 자리인지</param>
        public static Vector3 KeepOut(Vector3 at, Vector3 step, Func<Vector3, bool> blocked)
        {
            if (blocked == null || step == Vector3.zero || !blocked(at + step)) return step;
            // 동서로만, 남북으로만 가는 걸음 (큰 쪽부터 봄)
            Vector3 first = new(step.x, 0f, 0f);
            Vector3 second = new(0f, 0f, step.z);
            if (Mathf.Abs(step.z) > Mathf.Abs(step.x)) (first, second) = (second, first);
            if (!blocked(at + first)) return first;
            return blocked(at + second) ? Vector3.zero : second;
        }
        #endregion
    }
}
