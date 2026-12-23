using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '달아나기' (늑대·멧돼지 새끼·표범·고블린·오크): 무리가 절반으로 줄거나, 어른이 다 쓰러지거나, 자기 체력이 정한 비율까지 줄면, 알아챈 사람에게서 돌아서서 달아남. 수만 줄었으면 무리가 한쪽으로 같이 가고, 어른이 다 쓰러졌으면 저마다 흩어짐. 46m 벌어지면 몸이 쫓기를 그만둬서 끝남 (그 둘레를 돌아다니다가 파티를 다시 알아채면 또 달아남). 북의 효과가 남은 동안은 안 달아나고, 달아나던 중에 북소리를 들어도 돌아서서 다시 싸움</summary>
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

        /// <summary>돌아서는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>흩어질 때 저마다 비트는 각도의 끝 (도)</summary>
        const float ScatterAngle = 50f;

        /// <summary>무리가 절반으로 줄면 달아나는지</summary>
        [SerializeField] bool _whenHalved;

        /// <summary>어른이 다 쓰러지면 달아나는지 (이때는 저마다 흩어짐)</summary>
        [SerializeField] bool _whenLeadersDown = true;

        /// <summary>자기 체력이 이 비율까지 줄면 달아남 (0~1, 최대 체력 대비. 0이면 체력을 안 봄)</summary>
        [SerializeField, Range(0f, 1f)] float _whenHpBelow;

        /// <summary>지금 단계</summary>
        FleeStep _step;

        /// <summary>달아날 곳</summary>
        Vector3 _goal;

        /// <summary>흩어질 때 이 적이 비트는 각도 (도)</summary>
        float _scatter;

        /// <summary>싸우지 않음 (전투 상황과 노리는 적에 안 셈)</summary>
        public override bool Fights => false;

        #region CanStart - 파티를 알아챘고, 북의 효과가 없고, 체력이 줄었거나 무리가 절반으로 줄었거나 어른이 다 쓰러졌는지 (이 종이 보는 것만)
        public override bool CanStart()
        {
            if (Body.Noticed == null || Body.Unit.HearsDrum) return false;
            if (Body.Unit.Hp <= Body.Unit.MaxHp * _whenHpBelow) return true;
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

        #region Tick - 제자리에서 돌아선 다음, 갈 곳을 다시 정해 가며 달아남. 피할 사람이 없거나(46m 벌어짐) 북소리를 들으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (Body.Noticed == null || Body.Unit.HearsDrum) return false;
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

        #region PickGoal - 피할 사람에게서 멀어지는 쪽의 갈 곳 (흩어지면 저마다 비튼 쪽, 아니면 무리 가운데에서 본 한쪽)
        Vector3 PickGoal()
        {
            // 피할 사람 자리
            Vector3 threat = Body.Noticed.transform.position;
            // 무리의 지금 모습
            PackSpec pack = Field.PackOf(Body);
            return Body.Escape(threat, _whenLeadersDown && pack.LostLeaders ? Quaternion.AngleAxis(_scatter, Vector3.up) * (Body.transform.position - threat) : pack.Center - threat);
        }
        #endregion
    }
}
