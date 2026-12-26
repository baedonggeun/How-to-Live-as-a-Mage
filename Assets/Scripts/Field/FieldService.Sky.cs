using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    // 하늘과 땅: 떠 있는 몸 바로 아래의 땅, 머리 위를 가리는 나무, 걸어서 떨어질 수 있는 벼랑 끝
    public sealed partial class FieldService
    {
        /// <summary>땅을 찾기 시작하는 높이 (m, 그 자리 위로)</summary>
        const float ProbeLift = 0.5f;

        /// <summary>아래로 땅을 찾는 거리 (m)</summary>
        const float ProbeDepth = 80f;

        /// <summary>바깥에서 가장 높은 봉우리(471m)보다 높은 곳 (m). 여기서 내려다보면 어디든 땅이 보임</summary>
        const float AbovePeaks = 520f;

        /// <summary>벼랑 끝을 찾는 쪽의 수 (둘레를 이만큼 나눔)</summary>
        const int BrinkDirections = 16;

        /// <summary>걸을 수 있는 끝에서 이만큼 더 나간 곳의 땅을 봄 (m. 끝은 벼랑에서 몸 반지름만큼 안쪽)</summary>
        const float BrinkStep = 1.5f;

        /// <summary>이만큼 낮으면 벼랑 (m)</summary>
        const float BrinkDrop = 4f;

        /// <summary>아래로 찾을 때 걸린 것 (다시 씀)</summary>
        static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>떨어진 곳이 못 걷는 데(물 위)일 때 걸을 수 있는 땅을 찾는 거리 (m)</summary>
        const float LandingReach = 60f;

        /// <summary>나무</summary>
        readonly List<TreeView> _trees = new();

        /// <summary>지형에 심긴 나무가 그 자리 위를 가리는지 (FieldState가 이음)</summary>
        public Func<Vector3, bool> ShadeSource { get; set; } = _ => false;

        #region Below - 그 자리 바로 아래 땅 (사람과 몬스터는 안 셈). 못 찾으면 그 자리
        /// <param name="point">떠 있는 자리</param>
        public static Vector3 Below(Vector3 point) => LookDown(point, point.y + ProbeLift, ProbeLift + ProbeDepth);
        #endregion

        #region GroundAt - 그 자리의 땅 (바깥만. 높이를 모르는 먼 자리를 하늘에서 내려다봄). 못 찾으면 그 자리
        /// <param name="point">볼 자리 (높이는 안 봄)</param>
        public static Vector3 GroundAt(Vector3 point) => LookDown(point, AbovePeaks, AbovePeaks - DungeonTop);
        #endregion

        #region LookDown - 그 높이에서 곧게 내려다봐서 가장 위에 있는 땅 (사람과 몬스터는 안 셈). 못 찾으면 그 자리
        /// <param name="point">볼 자리</param>
        /// <param name="from">내려다보기 시작하는 높이 (m)</param>
        /// <param name="depth">내려다보는 거리 (m)</param>
        static Vector3 LookDown(Vector3 point, float from, float depth)
        {
            int count = Physics.RaycastNonAlloc(new Vector3(point.x, from, point.z), Vector3.down, Hits, depth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            // 가장 위의 땅
            float top = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
                if (Hits[i].point.y > top && !Hits[i].collider.TryGetComponent(out FieldUnitController _)) top = Hits[i].point.y;
            return top > float.NegativeInfinity ? new Vector3(point.x, top, point.z) : point;
        }
        #endregion

        #region Landing - 하늘에서 떨어진 몸이 설 자리: 가까운 걸을 수 있는 땅 (물에 떨어지면 가까운 물가)
        /// <param name="ground">바로 아래 땅</param>
        public static Vector3 Landing(Vector3 ground) =>
            NavMesh.SamplePosition(ground, out NavMeshHit near, SampleDistance, NavMesh.AllAreas) || NavMesh.SamplePosition(ground, out near, LandingReach, NavMesh.AllAreas) ? near.position : ground;
        #endregion

        #region RegisterTree - 나무를 등록함
        /// <param name="tree">나무</param>
        public void RegisterTree(TreeView tree)
        {
            if (tree == null) throw new ArgumentNullException(nameof(tree));
            if (!_trees.Contains(tree)) _trees.Add(tree);
        }
        #endregion

        #region IsUnderTree - 그 자리 위를 나뭇가지가 가리는지 (하늘에서 못 내려옴)
        /// <param name="point">볼 자리</param>
        public bool IsUnderTree(Vector3 point)
        {
            foreach (TreeView tree in _trees)
                if (tree != null && tree.isActiveAndEnabled && SameLevel(tree.transform.position, point) && Flat(tree.transform.position - point).sqrMagnitude <= tree.Shade * tree.Shade) return true;
            return ShadeSource(point);
        }
        #endregion

        #region FindBrink - 그 자리에서 곧게 걸어가 떨어질 수 있는 가장 가까운 벼랑 끝을 찾음. 없으면 false
        /// <param name="from">걷기 시작할 자리 (걸을 수 있는 땅)</param>
        /// <param name="maxDistance">찾는 거리 (m)</param>
        /// <param name="brink">걸어서 갈 수 있는 끝</param>
        /// <param name="outward">거기서 벼랑 밖을 보는 쪽 (평면)</param>
        public static bool FindBrink(Vector3 from, float maxDistance, out Vector3 brink, out Vector3 outward)
        {
            brink = from;
            outward = Vector3.zero;
            // 찾은 끝까지 거리
            float best = maxDistance;
            for (int i = 0; i < BrinkDirections; i++)
            {
                // 보는 쪽
                Vector3 way = Quaternion.AngleAxis(360f / BrinkDirections * i, Vector3.up) * Vector3.forward;
                if (!NavMesh.Raycast(from, from + way * maxDistance, out NavMeshHit hit, NavMesh.AllAreas) || hit.distance >= best) continue;
                // 끝에서 한 걸음 더 나간 곳 바로 아래
                Vector3 beyond = hit.position + way * BrinkStep;
                if (hit.position.y - Below(beyond).y < BrinkDrop) continue;
                best = hit.distance;
                brink = hit.position;
                outward = way;
            }
            return outward != Vector3.zero;
        }
        #endregion
    }
}
