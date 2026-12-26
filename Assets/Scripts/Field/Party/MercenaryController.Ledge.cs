using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    // 턱: 마법사가 뛰어내린 턱을 기억했다가, 그 아래로 갈 일이 있으면 (따라가기, 싸우기, 감긴 사람 풀어 주기) 걸어서 돌아가는 것보다 가까울 때 턱 끝으로 가서 뛰어내림. 5m가 넘는 벼랑은 길로 돌아감
    public sealed partial class MercenaryController
    {
        /// <summary>기억하는 턱 수 (넘으면 가장 오래된 것을 잊음)</summary>
        const int LedgeMemory = 8;

        /// <summary>대형 자리의 옆 간격에 곱해 뛰어내릴 줄을 정하는 값 (셋이 나란히 뛰게)</summary>
        const float LaneScale = 0.5f;

        /// <summary>줄을 옆으로 옮기기 전에 턱 끝에서 물러서는 거리 (m)</summary>
        const float LaneSetback = 1f;

        /// <summary>뛰어내려 가는 게 걸어가는 것보다 이만큼 넘게 가까울 때만 뜀 (m)</summary>
        const float ShortcutGain = 5f;

        /// <summary>갈 곳이나 마법사 둘레에서 걸을 수 있는 땅을 찾는 거리 (m). 없으면 떠 있는 것</summary>
        const float GoalReach = 1f;

        /// <summary>대형 자리까지 막혀 있을 때 그 둘레에서 걸을 수 있는 땅을 찾는 거리 (m)</summary>
        const float SlotReach = 2f;

        /// <summary>뛰어오르는 속도 (m/s. 0.2m쯤 떴다가 떨어짐)</summary>
        const float LeapSpeed = 3f;

        /// <summary>마법사가 뛰어내렸고 아직 안 따라 내려간 턱 (뛰어내린 차례. 위는 이 용병이 뛸 끝)</summary>
        readonly List<LedgeSpec> _ledges = new(LedgeMemory);

        /// <summary>첫 턱으로 뛰어내리러 가는 중인지 (길을 다시 구할 때마다 따짐)</summary>
        bool _toLedge;

        /// <summary>뛰어내린 자리</summary>
        Vector3 _leapFrom;

        /// <summary>내려설 자리</summary>
        Vector3 _leapTo;

        /// <summary>뛰고 나서 지난 시간 (초)</summary>
        float _leapTime;

        /// <summary>땅에 닿을 때까지 걸리는 시간 (초). 뛰어내리는 중이 아니면 0</summary>
        float _leapSeconds;

        #region AddLedge - 마법사가 이 턱을 내려감 (파티 캡슐이 부름): 대형 자리만큼 옆으로 비킨 줄에서 뛸 수 있으면 그 줄로, 아니면 마법사가 내려간 줄로 기억함. 어느 쪽도 안 되면 (5m가 넘거나 설 데가 없음) 안 기억함
        /// <param name="ledge">내려간 턱</param>
        public void AddLedge(LedgeSpec ledge)
        {
            if (_dead || _unit.IsHeld) return;
            // 턱 끝에서 조금 물러선 자리, 거기서 옆으로 비킨 자리
            Vector3 back = Along(ledge.Top, -ledge.Way * LaneSetback);
            Vector3 lane = Along(back, Vector3.Cross(Vector3.up, ledge.Way) * (_offset.x * LaneScale));
            if (!_service.FindLanding(lane, ledge, null, out Vector3 brink, out _) && !_service.FindLanding(back, ledge, null, out brink, out _)) return;
            if (_ledges.Count == LedgeMemory) _ledges.RemoveAt(0);
            _ledges.Add(new LedgeSpec(brink, ledge.Foot, ledge.Way));
        }
        #endregion

        #region Along - 걸을 수 있는 땅에서 그만큼 곧게 걸어간 자리 (막히면 그 앞까지)
        /// <param name="from">걷기 시작할 자리 (걸을 수 있는 땅)</param>
        /// <param name="step">걸을 거리·방향</param>
        static Vector3 Along(Vector3 from, Vector3 step)
        {
            NavMesh.Raycast(from, from + step, out NavMeshHit hit, NavMesh.AllAreas);
            return float.IsInfinity(hit.position.x) ? from : hit.position;
        }
        #endregion

        #region Slot - 대형 자리 (월드). 거기까지 곧게 못 걸어가고 둘레가 다른 높이면 막힌 데 앞까지만 (마법사가 턱 바로 밑에 서면 등 뒤가 턱 위라, 뛰어내린 용병이 도로 빙 돌아 올라감)
        Vector3 Slot()
        {
            // 마법사 기준 대형 자리
            Vector3 slot = _leader.position + _leader.rotation * _offset;
            if (!NavMesh.SamplePosition(_leader.position, out NavMeshHit stand, GoalReach, NavMesh.AllAreas) || !NavMesh.Raycast(stand.position, slot, out NavMeshHit edge, NavMesh.AllAreas)) return slot;
            return NavMesh.SamplePosition(slot, out NavMeshHit near, SlotReach, NavMesh.AllAreas) && Mathf.Abs(near.position.y - stand.position.y) <= FallCalculator.StepHeight ? near.position : edge.position;
        }
        #endregion

        #region JumpAfter - 그곳까지 마법사를 따라 뛰어내려 가는 게 가까우면 턱 끝으로 가서 뛰어내림 (내려설 데에 누가 서 있으면 끝에서 기다림). 그러는 중이면 true. 싸우는 중이 아닌데 두 번 따져서 다 걸어가는 게 나으면 기억한 턱을 잊음 (한 번으로는 마법사가 방금 또 내려간 턱을 아직 모를 수 있음)
        /// <param name="point">갈 곳</param>
        bool JumpAfter(Vector3 point)
        {
            if (_ledges.Count == 0 || _unit.MoveScale <= 0f) return false;
            if (_repath <= 0f && NavMesh.SamplePosition(point, out NavMeshHit goal, GoalReach, NavMesh.AllAreas))
            {
                // 이번에 따진 것
                bool shortcut = FindShortcut(goal.position);
                if (!shortcut && !_toLedge && _foe == null) _ledges.Clear();
                _toLedge = shortcut;
            }
            if (!_toLedge) return false;
            _settled = false;
            // 뛰어내릴 턱, 그 끝까지 평면 벡터
            LedgeSpec ledge = _ledges[0];
            Vector3 to = Vector3.ProjectOnPlane(ledge.Top - transform.position, Vector3.up);
            if (to.sqrMagnitude > BrinkDistance * BrinkDistance || !_service.FindLanding(ledge.Top, ledge, _unit, out _, out Vector3 landing))
            {
                MoveTo(ledge.Top, _walkSpeed * CatchUpScale);
                return true;
            }
            _toLedge = false;
            _ledges.RemoveAt(0);
            Leap(landing);
            return true;
        }
        #endregion

        #region FindShortcut - 기억한 턱 가운데 하나부터 뛰어내려 따라가는 게 걸어가는 것보다 5m 넘게 가까운지. 그러면 그 앞의 턱은 잊음 (벌써 지나온 턱)
        /// <param name="goal">갈 곳 (걸을 수 있는 땅)</param>
        bool FindShortcut(Vector3 goal)
        {
            // 이보다 가까워야 하는 거리, 가장 가까운 턱
            float best = FieldService.WayLength(transform.position, goal) - ShortcutGain;
            int first = -1;
            // 보는 턱부터 뛰어내려 그곳까지 가는 거리, 그다음에 갈 데
            float trail = 0f;
            Vector3 next = goal;
            for (int i = _ledges.Count - 1; i >= 0; i--)
            {
                // 보는 턱
                LedgeSpec ledge = _ledges[i];
                trail += Vector3.Distance(ledge.Top, ledge.Foot) + FieldService.WayLength(ledge.Foot, next);
                if (trail >= best) break;
                next = ledge.Top;
                // 그 턱 끝까지 걸어가서 따라가는 거리
                float way = FieldService.WayLength(transform.position, ledge.Top) + trail;
                if (way >= best) continue;
                best = way;
                first = i;
            }
            if (first > 0) _ledges.RemoveRange(0, first);
            return first >= 0;
        }
        #endregion

        #region Leap - 내려설 자리를 보고 뛰어내리기 시작함
        /// <param name="landing">내려설 자리 (걸을 수 있는 땅)</param>
        void Leap(Vector3 landing)
        {
            _agent.enabled = false;
            _leapFrom = transform.position;
            _leapTo = landing;
            _leapTime = 0f;
            _leapSeconds = FallCalculator.AirSeconds(LeapSpeed, _leapFrom.y - landing.y, FallGravity);
            // 뛰는 쪽 (평면)
            Vector3 way = Vector3.ProjectOnPlane(landing - _leapFrom, Vector3.up);
            if (way != Vector3.zero) transform.rotation = Quaternion.LookRotation(way);
        }
        #endregion

        #region UpdateLeap - 뛰어내리는 한 프레임: 포물선으로 가다가 다 왔으면 서서 다시 걸음 (5m가 안 돼서 안 다침)
        /// <param name="dt">이번 프레임 시간 (초)</param>
        void UpdateLeap(float dt)
        {
            _leapTime = Mathf.Min(_leapTime + dt, _leapSeconds);
            // 지금 자리 (평면으로는 고르게, 높이는 중력대로)
            Vector3 at = Vector3.Lerp(_leapFrom, _leapTo, _leapTime / _leapSeconds);
            at.y = _leapFrom.y + LeapSpeed * _leapTime - FallGravity * 0.5f * _leapTime * _leapTime;
            transform.position = at;
            if (_leapTime < _leapSeconds) return;
            StandUp();
            _repath = 0f;
        }
        #endregion
    }
}
