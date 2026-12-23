using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>밟은 땅 캡슐 (MonoBehaviour 아님. FieldState가 만들고 숲 세계 하위 상태가 0.25초마다 부름): 파티(마법사·용병)가 선 바닥을 보고 진흙이면 진흙, 뜨거운 땅이면 화상을 걸고(주문이 거는 것과 같은 상태 이상), 산에서는 오르막일수록 느려지게 함. 마법사가 깊은 물이나 용암에 들어가면 마지막으로 서 있던 땅을 알림 (용암이면 화상도). 몬스터는 제가 사는 땅이라 안 봄. 어느 바닥인지와 산인지는 받은 함수에 물음</summary>
    public sealed partial class GroundService
    {
        /// <summary>밟은 땅을 보는 간격 (초, 게임 시간)</summary>
        public const float CheckSeconds = 0.25f;

        /// <summary>가장 느려지는 오르막 (도, 임시)</summary>
        const float SteepClimb = 35f;

        /// <summary>그 오르막에서 이동 빠르기 배율 (임시)</summary>
        const float SteepScale = 0.5f;

        /// <summary>한 번 볼 때 이동 빠르기 배율이 바뀌는 만큼 (갑자기 안 바뀌게)</summary>
        const float ScaleStep = 0.25f;

        /// <summary>한 번 보는 사이 이보다 덜 움직였으면 서 있는 것 (m)</summary>
        const float StillDistance = 0.1f;

        /// <summary>한 번 보는 사이 이보다 멀리 움직였으면 옮겨진 것 (m. 순간이동, 던전 드나들기)</summary>
        const float CarriedDistance = 10f;

        /// <summary>발밑에 땅이 닿아 있는지 볼 때 위아래로 보는 거리 (m)</summary>
        const float TouchDistance = 0.5f;

        /// <summary>바닥이 발밑에서 이만큼 안에 있는 깊은 물은 물가에서 이어진 물 (m). 더 낮으면 벼랑 아래 물이라 뛰어내릴 수 있음</summary>
        const float ShoreDepth = 2f;

        /// <summary>서 있던 땅을 기억할 때 걸을 수 있는 땅을 찾는 거리 (m)</summary>
        const float StandDistance = 1f;

        /// <summary>그 자리가 어느 바닥인지</summary>
        readonly Func<Vector3, GroundKind> _groundAt;

        /// <summary>그 자리가 오르막에서 느려지는 산인지</summary>
        readonly Func<Vector3, bool> _isMountain;

        /// <summary>볼 몸 (첫째가 마법사)</summary>
        readonly List<FieldUnitController> _walkers = new();

        /// <summary>볼 몸마다 지난번 자리</summary>
        readonly List<Vector3> _last = new();

        /// <summary>마법사가 마지막으로 서 있던, 걸을 수 있는 땅</summary>
        Vector3 _stood;

        /// <summary>마법사가 깊은 물이나 용암에 들어감 (돌아갈 땅)</summary>
        public event Action<Vector3> Sank;

        #region GroundService - 마법사 몸과, 바닥·산을 물을 함수를 받음
        /// <param name="player">마법사 몸 (지금 자리가 처음 서 있던 땅)</param>
        /// <param name="groundAt">그 자리가 어느 바닥인지</param>
        /// <param name="isMountain">그 자리가 오르막에서 느려지는 산인지</param>
        public GroundService(FieldUnitController player, Func<Vector3, GroundKind> groundAt, Func<Vector3, bool> isMountain)
        {
            _groundAt = groundAt ?? throw new ArgumentNullException(nameof(groundAt));
            _isMountain = isMountain ?? throw new ArgumentNullException(nameof(isMountain));
            Add(player);
            _stood = player.transform.position;
        }
        #endregion

        #region Add - 볼 몸을 더함 (용병)
        /// <param name="unit">몸</param>
        public void Add(FieldUnitController unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            _walkers.Add(unit);
            _last.Add(unit.transform.position);
        }
        #endregion

        #region Check - 산 몸마다 선 바닥의 상태 이상을 걸고(서 있는 동안 계속), 산 오르막 배율을 맞춤. 마법사는 물·용암에 들어갔는지도 봄
        public void Check()
        {
            for (int i = 0; i < _walkers.Count; i++)
            {
                // 이 몸, 지금 자리, 지난번 자리에서 움직인 만큼
                FieldUnitController unit = _walkers[i];
                if (unit == null || !unit.IsAlive) continue;
                Vector3 at = unit.transform.position;
                Vector3 moved = at - _last[i];
                _last[i] = at;
                // 몬스터에게 잡혀 있으면 땅을 안 밟고 있음
                if (unit.IsHeld) continue;
                // 선 바닥
                GroundKind kind = KindAt(at);
                unit.ApplyStatus(StatusOf(kind), null);
                unit.GroundScale = Mathf.MoveTowards(unit.GroundScale, IsMountain(at) ? ClimbScale(moved) : 1f, ScaleStep);
                if (i == 0) CheckSink(at, kind);
            }
        }
        #endregion

        #region IsWater - 떨어져도 안 다치는 깊은 물인지
        /// <param name="at">자리</param>
        public bool IsWater(Vector3 at) => KindAt(at) == GroundKind.DeepWater;
        #endregion

        #region IsShore - 걸어서는 못 들어가는, 물가에서 이어진 깊은 물인지 (벼랑 아래 물이면 아님)
        /// <param name="at">걸어갈 자리 (지금 발 높이)</param>
        public bool IsShore(Vector3 at) => IsWater(at) && Physics.Raycast(at + Vector3.up * TouchDistance, Vector3.down, TouchDistance + ShoreDepth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        #endregion

        #region CheckSink - 마법사 발이 깊은 물이나 용암 바닥에 닿았으면 알림 (위로 지나가기만 하면 아님). 다른 땅이면 서 있던 땅으로 기억함 (걸을 수 있는 땅만. 미끄러지던 벼랑으로 안 돌아가게)
        /// <param name="at">마법사 자리</param>
        /// <param name="kind">선 바닥</param>
        void CheckSink(Vector3 at, GroundKind kind)
        {
            if (kind != GroundKind.DeepWater && kind != GroundKind.Lava)
            {
                if (NavMesh.SamplePosition(at, out NavMeshHit hit, StandDistance, NavMesh.AllAreas)) _stood = hit.position;
                return;
            }
            if (Physics.Raycast(at + Vector3.up * TouchDistance, Vector3.down, TouchDistance * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) Sank?.Invoke(_stood);
        }
        #endregion

        #region KindAt - 그 자리의 바닥 (던전 안과 시험용 평지는 단단한 땅)
        /// <param name="at">자리</param>
        GroundKind KindAt(Vector3 at)
        {
#if UNITY_EDITOR
            // 디버그 패널에서 정한 바닥 (에디터 전용)
            if (_debugKind != GroundKind.Solid) return _debugKind;
#endif
            return FieldService.IsOutside(at) ? _groundAt(at) : GroundKind.Solid;
        }
        #endregion

        #region IsMountain - 그 자리가 오르막에서 느려지는 산인지 (던전 안과 시험용 평지는 아님)
        /// <param name="at">자리</param>
        bool IsMountain(Vector3 at)
        {
#if UNITY_EDITOR
            // 디버그 패널에서 켠 산 (에디터 전용)
            if (DebugMountain) return true;
#endif
            return FieldService.IsOutside(at) && _isMountain(at);
        }
        #endregion

        #region StatusOf - 바닥이 거는 상태 이상 (진흙 = 진흙, 뜨거운 땅·용암 = 화상, 나머지는 없음)
        /// <param name="kind">바닥</param>
        static FieldStatus StatusOf(GroundKind kind) => kind switch
        {
            GroundKind.Mud => FieldStatus.Mud,
            GroundKind.Hot => FieldStatus.Burn,
            GroundKind.Lava => FieldStatus.Burn,
            _ => FieldStatus.None,
        };
        #endregion

        #region ClimbScale - 오른 만큼 느려지는 배율 (35도에서 0.5). 서 있었거나 내려갔거나 옮겨졌으면 1
        /// <param name="moved">지난번에서 움직인 만큼</param>
        public static float ClimbScale(Vector3 moved)
        {
            // 평면으로 움직인 거리
            float flat = new Vector2(moved.x, moved.z).magnitude;
            if (flat < StillDistance || flat > CarriedDistance) return 1f;
            return Mathf.Lerp(1f, SteepScale, moved.y / flat / Mathf.Tan(SteepClimb * Mathf.Deg2Rad));
        }
        #endregion
    }
}
