using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>기믹 '달아나기' (늑대·멧돼지 새끼): 무리가 절반으로 줄거나 어른이 다 쓰러지면, 알아챈 사람에게서 돌아서서 달아남. 수만 줄었으면 무리가 한쪽으로 같이 가고, 어른이 다 쓰러졌으면 저마다 흩어짐. 46m 벌어지면 몸이 쫓기를 그만둬서 끝남 (그 둘레를 돌아다니다가 파티를 다시 알아채면 또 달아남)</summary>
    public sealed partial class FleeGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum FleeStep
        {
            /// <summary>돌아서기</summary>
            Turn,

            /// <summary>달아나기</summary>
            Run,
        }

        /// <summary>한 번에 내다보는 거리 (m)</summary>
        const float LookAhead = 12f;

        /// <summary>갈 곳을 길찾기 바닥에 붙일 때 찾는 거리 (m)</summary>
        const float SampleDistance = 3f;

        /// <summary>이만큼 멀어지는 쪽이 있으면 더 안 찾고 그쪽으로 감 (내다보는 거리 대비)</summary>
        const float EnoughRatio = 0.5f;

        /// <summary>돌아서는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>흩어질 때 저마다 비트는 각도의 끝 (도)</summary>
        const float ScatterAngle = 50f;

        /// <summary>달아날 쪽을 찾는 차례 (도. 곧게 멀어지는 쪽부터, 막혔으면 옆)</summary>
        static readonly float[] Angles = { 0f, 45f, -45f, 90f, -90f, 135f, -135f };

        /// <summary>무리가 절반으로 줄면 달아나는지</summary>
        [SerializeField] bool _whenHalved;

        /// <summary>어른이 다 쓰러지면 달아나는지 (이때는 저마다 흩어짐)</summary>
        [SerializeField] bool _whenLeadersDown = true;

        /// <summary>지금 단계</summary>
        FleeStep _step;

        /// <summary>달아날 곳</summary>
        Vector3 _goal;

        /// <summary>흩어질 때 이 적이 비트는 각도 (도)</summary>
        float _scatter;

        /// <summary>싸우지 않음 (전투 상황과 노리는 적에 안 셈)</summary>
        public override bool Fights => false;

        #region CanStart - 파티를 알아챘고, 무리가 절반으로 줄었거나 어른이 다 쓰러졌는지 (둘 중 이 종이 보는 것만)
        public override bool CanStart()
        {
            if (Body.Noticed == null) return false;
            // 무리의 지금 모습
            PackSpec pack = Field.PackOf(Body);
            return (_whenHalved && pack.IsHalved) || (_whenLeadersDown && pack.LostLeaders);
        }
        #endregion

        #region Enter - 달아날 곳을 정하고 돌아서기
        public override void Enter()
        {
            _step = FleeStep.Turn;
            _scatter = Random.Range(-ScatterAngle, ScatterAngle);
            _goal = PickGoal();
            Body.BeginStep(EnemyPose.Stand);
        }
        #endregion

        #region Tick - 제자리에서 돌아선 다음, 갈 곳을 다시 정해 가며 달아남. 피할 사람이 없으면(46m 벌어짐) 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (Body.Noticed == null) return false;
            if (_step == FleeStep.Turn)
            {
                Body.Halt();
                if (!Body.Turn(_goal - Body.transform.position, TurnSpeed, dt)) return true;
                _step = FleeStep.Run;
                Body.BeginStep(EnemyPose.Stand);
            }
            if (Body.WalkDue) _goal = PickGoal();
            Body.Walk(_goal, Body.Monster.Speed);
            return true;
        }
        #endregion

        #region PickGoal - 피할 사람에게서 멀어지는 쪽의 갈 곳. 곧게 멀어지는 쪽부터 보고, 막혔으면 옆을 보고, 다 막혔으면 그중 가장 멀어지는 곳
        Vector3 PickGoal()
        {
            // 이 적·피할 사람 자리
            Vector3 from = Body.transform.position;
            Vector3 threat = Body.Noticed.transform.position;
            // 무리의 지금 모습
            PackSpec pack = Field.PackOf(Body);
            // 멀어지는 방향 (흩어지면 저마다 비튼 쪽, 아니면 무리 가운데에서 본 한쪽)
            Vector3 away = _whenLeadersDown && pack.LostLeaders ? Quaternion.AngleAxis(_scatter, Vector3.up) * (from - threat) : pack.Center - threat;
            away.y = 0f;
            away = away.sqrMagnitude > 0f ? away.normalized : -Body.transform.forward;
            // 지금 벌어진 거리에 더해 이만큼이면 넉넉함
            float enough = Body.FlatDistance(threat) + LookAhead * EnoughRatio;
            // 고른 곳과 그때 벌어지는 거리
            Vector3 best = from;
            float bestGap = 0f;
            foreach (float angle in Angles)
            {
                if (!NavMesh.SamplePosition(from + Quaternion.AngleAxis(angle, Vector3.up) * away * LookAhead, out NavMeshHit hit, SampleDistance, NavMesh.AllAreas)) continue;
                // 그 곳으로 가면 벌어지는 거리
                float gap = Vector3.ProjectOnPlane(hit.position - threat, Vector3.up).magnitude;
                if (gap <= bestGap) continue;
                best = hit.position;
                bestGap = gap;
                if (gap >= enough) break;
            }
            return best;
        }
        #endregion
    }
}
