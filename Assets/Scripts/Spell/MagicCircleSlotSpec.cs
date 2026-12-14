using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>마법진 칸 하나 (룬 그림 하나를 그리는 자리. 결합 룬은 재료마다 한 칸): 그릴 룬, 자리·배율, 넘으면 안 되는 틀(원판 또는 고리), 마법진 단위로 옮긴 룬 그림 획</summary>
    public readonly struct MagicCircleSlotSpec
    {
        /// <summary>이 칸에 그릴 룬 (결합 룬이면 그 재료 룬)</summary>
        public RuneSO Rune { get; }

        /// <summary>칸 가운데 (마법진 단위, y 위가 +)</summary>
        public Vector2 Center { get; }

        /// <summary>룬 그림 배율 (룬 그림 좌표 1 = 마법진 단위 이만큼)</summary>
        public float Scale { get; }

        /// <summary>틀 가운데 (마법진 단위)</summary>
        public Vector2 FrameCenter { get; }

        /// <summary>틀 안쪽 반지름 (0이면 원판, 아니면 고리)</summary>
        public float FrameInner { get; }

        /// <summary>틀 바깥 반지름</summary>
        public float FrameOuter { get; }

        /// <summary>따라 그릴 룬 그림 획 (마법진 단위, 빈 획 없음)</summary>
        public IReadOnlyList<Vector2[]> Template { get; }

        #region MagicCircleSlotSpec - 값을 받아 만듦
        /// <param name="rune">그릴 룬</param>
        /// <param name="center">칸 가운데</param>
        /// <param name="scale">룬 그림 배율</param>
        /// <param name="frameCenter">틀 가운데</param>
        /// <param name="frameInner">틀 안쪽 반지름</param>
        /// <param name="frameOuter">틀 바깥 반지름</param>
        /// <param name="template">따라 그릴 룬 그림 획</param>
        public MagicCircleSlotSpec(RuneSO rune, Vector2 center, float scale, Vector2 frameCenter, float frameInner, float frameOuter, IReadOnlyList<Vector2[]> template)
        {
            Rune = rune;
            Center = center;
            Scale = scale;
            FrameCenter = frameCenter;
            FrameInner = frameInner;
            FrameOuter = frameOuter;
            Template = template ?? Array.Empty<Vector2[]>();
        }
        #endregion

        #region IsInside - 점이 틀 안인지 (여유만큼 넓혀 봄)
        /// <param name="point">볼 점 (마법진 단위)</param>
        /// <param name="slack">틀 여유 (마법진 단위)</param>
        public bool IsInside(Vector2 point, float slack)
        {
            // 틀 가운데에서 떨어진 거리
            float distance = Vector2.Distance(point, FrameCenter);
            return distance <= FrameOuter + slack && distance >= FrameInner - slack;
        }
        #endregion
    }
}