using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '길목에 숨기' (고블린): 무리가 파티를 먼저 봤는데 수가 비슷하면, 파티가 가는 쪽 앞의 길목으로 멀리 돌아 달려가서 엎드려 숨음 (새 떼가 날아오름. 모험가는 못 알아챔). 누가 가까이 오거나 곁을 지나쳐 가면 다 같이 덮치고, 오래 안 오면 그만두고 돌아감</summary>
    public sealed partial class AmbushGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum AmbushStep
        {
            /// <summary>길목으로 달려가기</summary>
            Run,

            /// <summary>숨어 기다리기</summary>
            Hide,
        }

        /// <summary>숨어서 파티 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 180f;

        /// <summary>숨을 자리에 이만큼 다가가면 다 온 것 (m)</summary>
        const float ArriveDistance = 1.5f;

        /// <summary>달려가는 동안 파티에게 이보다 가까이 안 감 (m)</summary>
        const float AwayDistance = 22f;

        /// <summary>가장 가까웠을 때보다 이만큼 멀어지면 지나쳐 간 것 (m)</summary>
        const float PassedGap = 5f;

        /// <summary>길목으로 달려가는 빠르기 (제 속도 대비)</summary>
        [SerializeField, Min(0.1f)] float _runScale = 1.5f;

        /// <summary>이만큼 달려도 못 닿으면 그 자리에 숨음 (초)</summary>
        [SerializeField, Min(0f)] float _runSeconds = 12f;

        /// <summary>이만큼 가까이 오면 덮침 (m)</summary>
        [SerializeField, Min(0f)] float _springDistance = 9f;

        /// <summary>이 안까지 왔다가 멀어지면 등 뒤에서 덮침 (m)</summary>
        [SerializeField, Min(0f)] float _passDistance = 22f;

        /// <summary>이만큼 안 오면 그만둠 (초)</summary>
        [SerializeField, Min(0f)] float _waitSeconds = 40f;

        /// <summary>숨을 때 날아오르는 새 떼 (프리팹. 인스펙터에서만 연결)</summary>
        [SerializeField] BirdSequence _birds;

        /// <summary>지금 단계</summary>
        AmbushStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>숨은 뒤로 파티가 가장 가까웠던 거리 (m)</summary>
        float _nearest;

        /// <summary>파티와 싸우는 기믹이 아님 (덮칠 때부터 싸움)</summary>
        public override bool Fights => false;

        #region CanStart - 무리가 길목에 숨기로 했는지
        public override bool CanStart() => Body.Scheme == WildScheme.Ambush && Body.Noticed != null;
        #endregion

        #region Enter - 길목으로 달려가기부터
        public override void Enter()
        {
            _step = AmbushStep.Run;
            _left = _runSeconds;
            Body.BeginStep(EnemyPose.Stand);
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 무리가 다른 것을 하기로 했거나 파티를 놓쳤으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            // 알아챈 사람
            FieldUnitController person = Body.Noticed;
            if (person == null || Body.Scheme != WildScheme.Ambush) return false;
            _left -= dt;
            // 그 사람 자리와 거기까지 거리
            Vector3 at = person.transform.position;
            float gap = Body.DistanceTo(at);
            return _step == AmbushStep.Run ? Run(at, gap) : Hide(at, gap, dt);
        }
        #endregion

        #region Run - 파티를 멀리 돌아 숨을 자리로 달려감. 가다가 맞닥뜨리면 들킨 것
        /// <param name="at">알아챈 사람 자리</param>
        /// <param name="gap">거기까지 거리 (m)</param>
        bool Run(Vector3 at, float gap)
        {
            if (gap <= EnemyController.MeetDistance)
            {
                Field.Reveal(Body);
                return false;
            }
            if (_left <= 0f || Body.FlatDistance(Body.Hideaway) <= ArriveDistance)
            {
                Crouch();
                return true;
            }
            if (Body.WalkDue) Body.Walk(GimmickCalculator.Around(Body.transform.position, Body.Hideaway, at, AwayDistance), Body.Monster.Speed * _runScale);
            return true;
        }
        #endregion

        #region Crouch - 그 자리에 엎드려 숨음. 무리의 첫째가 숨을 때 새 떼가 날아오름
        void Crouch()
        {
            _step = AmbushStep.Hide;
            _left = _waitSeconds;
            _nearest = float.MaxValue;
            Body.SetCover(FieldCover.Unnoticed);
            Body.BeginStep(EnemyPose.Rest);
            if (_birds != null && Field.PackOf(Body).Rank == 0) Instantiate(_birds, Body.transform.position, Quaternion.identity);
        }
        #endregion

        #region Hide - 엎드려 기다림. 가까이 왔거나, 곁을 지나쳐 가면 다 같이 덮침. 오래 안 오면 그만둠
        /// <param name="at">알아챈 사람 자리</param>
        /// <param name="gap">거기까지 거리 (m)</param>
        /// <param name="dt">프레임 시간 (초)</param>
        bool Hide(Vector3 at, float gap, float dt)
        {
            _nearest = Mathf.Min(_nearest, gap);
            if (gap <= _springDistance || (_nearest <= _passDistance && gap > _nearest + PassedGap))
            {
                Field.Reveal(Body);
                return false;
            }
            if (_left <= 0f)
            {
                Body.Tire();
                return false;
            }
            Body.Halt();
            Body.Turn(at - Body.transform.position, TurnSpeed, dt);
            return true;
        }
        #endregion

        #region Exit - 드러남
        public override void Exit() => Body.SetCover(FieldCover.Open);
        #endregion
    }
}
