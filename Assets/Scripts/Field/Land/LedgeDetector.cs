using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>마법사가 턱을 내려갔는지 알아챔 (MonoBehaviour 아님. 용병 파티 캡슐이 매 프레임 자리를 넘김): 걸을 수 있는 땅을 벗어났다가 (뛰어내리거나, 너무 가팔라서 길이 아닌 비탈로 내려감) 더 낮은 땅에 다시 섰는데, 걸어서는 거기까지 한참 돌아야 하면 턱. 따라 뛰어도 안 다칠 높이인지는 뛰는 쪽이 제 앞에서 잼 (마법사는 턱을 내려가서 비탈을 더 미끄러질 수 있음)</summary>
    public sealed class LedgeDetector
    {
        /// <summary>발밑에서 걸을 수 있는 땅을 찾는 거리 (m). 벽이나 비탈에 바짝 붙어 서면 걸을 수 있는 땅의 끝에서 0.5m쯤 벗어남</summary>
        const float FootReach = 1f;

        /// <summary>마지막으로 선 자리에서 이보다 멀면 내려간 것이 아니라 옮겨진 것 (m. 던전 드나들기, 몬스터가 채 감)</summary>
        const float CarriedDistance = 12f;

        /// <summary>마지막으로 선, 걸을 수 있는 땅 (아직 없으면 null)</summary>
        Vector3? _stood;

        #region Watch - 지금 자리를 보고, 방금 턱을 내려왔으면 true (떠 있거나 못 걷는 비탈에 있는 동안은 마지막으로 선 자리를 그대로 둠)
        /// <param name="at">마법사 자리</param>
        /// <param name="ledge">내려온 턱 (true일 때만)</param>
        public bool Watch(Vector3 at, out LedgeSpec ledge)
        {
            ledge = default;
            if (!NavMesh.SamplePosition(at, out NavMeshHit hit, FootReach, NavMesh.AllAreas)) return false;
            // 지난번에 선 자리, 이번에 선 자리
            Vector3? last = _stood;
            Vector3 foot = hit.position;
            _stood = foot;
            if (last is not Vector3 top || top.y - foot.y <= FallCalculator.StepHeight || Vector3.Distance(top, foot) > CarriedDistance || !FieldService.IsLongWay(top, foot)) return false;
            ledge = new LedgeSpec(top, foot, Vector3.ProjectOnPlane(foot - top, Vector3.up).normalized);
            return true;
        }
        #endregion
    }
}
