using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    // 턱: 걸어가는 거리, 걸어서는 한참 돌아야 하는 곳인지, 턱 끝에서 뛰어내려 설 수 있는 자리
    public sealed partial class FieldService
    {
        /// <summary>곧은 거리의 이 배수에 이만큼(m)을 더한 것보다 길면 한참 도는 길. 나무 하나를 비껴가는 길은 1.6배 안쪽임</summary>
        const float LongWayScale = 2f;
        const float LongWaySlack = 5f;

        /// <summary>턱 끝을 찾아 나가 보는 거리 (m)</summary>
        const float LedgeReach = 4f;

        /// <summary>턱 끝에서 뛰어 닿는 가장 먼 거리와, 그 사이를 보는 간격 (m)</summary>
        const float LeapReach = 6f;
        const float LeapStep = 0.5f;

        /// <summary>내려설 땅 둘레에서 걸을 수 있는 땅을 찾는 거리 (m)</summary>
        const float LandingSlack = 0.6f;

        /// <summary>뛰어내리는 앞을 막는 것이 있는지 보는 높이 (m, 턱 끝에서)</summary>
        const float LeapSight = 1f;

        /// <summary>잰 길 (다시 씀. 처음 잴 때 만듦)</summary>
        static NavMeshPath _way;

        /// <summary>잰 길의 꺾이는 점 (다시 씀)</summary>
        static readonly Vector3[] Corners = new Vector3[64];

        #region WayLength - 걸어가는 거리 (m). 길이 안 이어져 있거나 꺾이는 점이 너무 많은 먼 길이면 무한대
        /// <param name="from">걷기 시작할 자리 (걸을 수 있는 땅)</param>
        /// <param name="to">갈 자리 (걸을 수 있는 땅)</param>
        public static float WayLength(Vector3 from, Vector3 to)
        {
            _way ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _way) || _way.status != NavMeshPathStatus.PathComplete) return float.PositiveInfinity;
            // 꺾이는 점 수, 걷는 거리
            int count = _way.GetCornersNonAlloc(Corners);
            float length = count == Corners.Length ? float.PositiveInfinity : 0f;
            for (int i = 1; i < count; i++) length += Vector3.Distance(Corners[i - 1], Corners[i]);
            return length;
        }
        #endregion

        #region IsLongWay - 걸어가면 곧은 거리보다 한참 도는지 (길이 안 이어져 있어도 true)
        /// <param name="from">걷기 시작할 자리 (걸을 수 있는 땅)</param>
        /// <param name="to">갈 자리 (걸을 수 있는 땅)</param>
        public static bool IsLongWay(Vector3 from, Vector3 to) => WayLength(from, to) > Vector3.Distance(from, to) * LongWayScale + LongWaySlack;
        #endregion

        #region FindLanding - from에서 턱을 내려간 쪽으로 곧게 걸어 나간 끝과, 거기서 뛰어내려 처음 설 수 있는 자리를 찾음 (턱 아래까지 금방 걸어갈 수 있는 데만). 5m 넘게 낮거나 설 데가 없거나 앞을 나무가 막으면 false
        /// <param name="from">걷기 시작할 자리 (턱 위의 걸을 수 있는 땅)</param>
        /// <param name="ledge">턱</param>
        /// <param name="self">뛰어내릴 몸 (이 몸 말고 누가 서 있는 자리는 뺌). 미리 보는 것이라 누가 서 있어도 되면 null</param>
        /// <param name="brink">걸어서 갈 수 있는 끝</param>
        /// <param name="landing">내려설 자리</param>
        public bool FindLanding(Vector3 from, LedgeSpec ledge, FieldUnitController self, out Vector3 brink, out Vector3 landing)
        {
            brink = landing = from;
            if (!NavMesh.Raycast(from, from + ledge.Way * LedgeReach, out NavMeshHit hit, NavMesh.AllAreas)) return false;
            brink = hit.position;
            for (float run = LeapStep; run <= LeapReach; run += LeapStep)
            {
                // 그만큼 나간 곳 바로 아래 땅
                Vector3 ground = Below(brink + ledge.Way * run);
                if (brink.y - ground.y >= FallCalculator.SafeHeight) return false;
                if (!NavMesh.SamplePosition(ground, out hit, LandingSlack, NavMesh.AllAreas) || !FallCalculator.IsJumpable(brink.y - hit.position.y)) continue;
                if ((self != null && IsOccupied(hit.position, self)) || IsLongWay(hit.position, ledge.Foot)) continue;
                landing = hit.position;
                return !IsBlocked(brink + Vector3.up * LeapSight, new Vector3(landing.x, brink.y + LeapSight, landing.z));
            }
            return false;
        }
        #endregion
    }
}
