#if UNITY_EDITOR
using System;
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>밟은 땅 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 지금 바닥·이동 빠르기 값 줄, 어디서나 그 바닥인 것처럼, 어디서나 산인 것처럼</summary>
    public sealed partial class GroundService
    {
        /// <summary>디버그 패널에서 정한 바닥 (단단한 땅이면 진짜 바닥을 봄)</summary>
        GroundKind _debugKind;

        #region DebugStatus - 마법사가 선 바닥, 이동 빠르기 배율
        [DebugControl("땅", "지금 바닥")]
        string DebugStatus => _walkers[0] == null ? "-" : string.Format(CultureInfo.InvariantCulture, "{0} · 이동 {1:F2}배", DebugName(KindAt(_walkers[0].transform.position)), _walkers[0].MoveScale);
        #endregion

        #region DebugKind - 어디서나 이 바닥인 것처럼 (0 진짜 바닥, 1 진흙, 2 뜨거운 땅, 3 깊은 물, 4 용암, 5 얕은 물)
        [DebugControl("땅", "바닥 바꾸기 (0 그대로 1 진흙 2 뜨거움 3 깊은 물 4 용암)")]
        int DebugKind
        {
            get => (int)_debugKind;
            set => _debugKind = (GroundKind)Mathf.Clamp(value, 0, Enum.GetValues(typeof(GroundKind)).Length - 1);
        }
        #endregion

        #region DebugMountain - 어디서나 산인 것처럼 (오르막에서 느려짐)
        [DebugControl("땅", "산인 것처럼")]
        bool DebugMountain { get; set; }
        #endregion

        #region DebugName - 바닥 이름 (패널 글)
        /// <param name="kind">바닥</param>
        static string DebugName(GroundKind kind) => kind switch
        {
            GroundKind.Mud => "진흙",
            GroundKind.Hot => "뜨거운 땅",
            GroundKind.DeepWater => "깊은 물",
            GroundKind.Lava => "용암",
            GroundKind.ShallowWater => "얕은 물",
            _ => "단단한 땅",
        };
        #endregion
    }
}
#endif
