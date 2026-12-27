using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '뒤밟기' (고블린): 무리가 파티를 먼저 봤는데 파티보다 적으면, 떨어져서 따라감. 무리의 맨 끝 하나는 굴로 달려가 알림 (굴에 있던 조가 옴). 가까워지거나 맞으면 들켜서 다 같이 싸우고, 한동안 따라가도 그대로면 그만두고 돌아감</summary>
    public sealed partial class TailGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum TailStep
        {
            /// <summary>떨어져서 따라가기</summary>
            Follow,

            /// <summary>굴에 알리러 가기</summary>
            Tell,
        }

        /// <summary>서서 파티 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 360f;

        /// <summary>굴에 이만큼 다가가면 알린 것 (m)</summary>
        const float TellDistance = 4f;

        /// <summary>파티에게서 이보다 가까우면 물러남 (m)</summary>
        [SerializeField, Min(0f)] float _near = 25f;

        /// <summary>파티에게서 이보다 멀면 따라감 (m)</summary>
        [SerializeField, Min(0f)] float _far = 35f;

        /// <summary>따라가는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _speed = 6.2f;

        /// <summary>이만큼 따라가도 그대로면 그만둠 (초)</summary>
        [SerializeField, Min(0f)] float _seconds = 90f;

        /// <summary>굴로 달려가는 빠르기 (제 속도 대비)</summary>
        [SerializeField, Min(0.1f)] float _runScale = 1.4f;

        /// <summary>한 번 알리고 나서 다시 알리러 가기까지 (초)</summary>
        [SerializeField, Min(0f)] float _tellRest = 120f;

        /// <summary>지금 단계</summary>
        TailStep _step;

        /// <summary>그만둘 때까지 남은 시간 (초)</summary>
        float _left;

        /// <summary>다시 알리러 갈 수 있을 때까지 남은 시간 (초)</summary>
        float _rest;

        /// <summary>파티 쪽으로 다가가는 중인지</summary>
        bool _closing;

        /// <summary>파티와 싸우는 기믹이 아님</summary>
        public override bool Fights => false;

        #region Flow - 다시 알리러 갈 때까지의 시간이 흐름
        /// <param name="dt">프레임 시간 (초)</param>
        public override void Flow(float dt) => _rest -= dt;
        #endregion

        #region CanStart - 무리가 뒤를 밟기로 했는지
        public override bool CanStart() => Body.Scheme == WildScheme.Tail && Body.Noticed != null;
        #endregion

        #region Enter - 무리의 맨 끝 하나는 굴에 알리러, 나머지는 따라가기 (하나뿐이면 알리러)
        public override void Enter()
        {
            // 무리의 지금 모습
            PackSpec pack = Field.PackOf(Body);
            _step = _rest <= 0f && pack.Rank == pack.Alive - 1 ? TailStep.Tell : TailStep.Follow;
            _left = _seconds;
            _closing = false;
            Body.BeginStep(_step == TailStep.Tell ? EnemyPose.Stand : EnemyPose.Low);
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 무리가 다른 것을 하기로 했으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt) => _step == TailStep.Tell ? Tell() : Follow(dt);
        #endregion

        #region Tell - 굴로 달려감. 닿으면 알리고 끝. 파티에게서 멀어져 쫓기를 그만둔 뒤에도 끝까지 가고, 가다가 맞으면 끝 (싸움)
        bool Tell()
        {
            if (Body.Noticed != null && Body.Scheme != WildScheme.Tail) return false;
            if (Body.FlatDistance(Body.Lair) > TellDistance)
            {
                Body.Walk(Body.Lair, Body.Monster.Speed * _runScale);
                return true;
            }
            _rest = _tellRest;
            Field.ReportAlarm(Body, false);
            return false;
        }
        #endregion

        #region Follow - 가까운 거리와 먼 거리 사이를 지키며 따라감. 맞닥뜨리면 들킨 것
        /// <param name="dt">프레임 시간 (초)</param>
        bool Follow(float dt)
        {
            // 따라가는 사람
            FieldUnitController person = Body.Noticed;
            if (person == null || Body.Scheme != WildScheme.Tail) return false;
            // 그 사람 자리와 거기까지 거리
            Vector3 at = person.transform.position;
            float gap = Body.DistanceTo(at);
            if (gap <= EnemyController.MeetDistance)
            {
                Field.Reveal(Body);
                return false;
            }
            _left -= dt;
            if (_left <= 0f)
            {
                Body.Tire();
                return false;
            }
            if (gap > _far) _closing = true;
            else if (gap < (_near + _far) * 0.5f) _closing = false;
            if (_closing)
            {
                Body.Walk(at, _speed);
                return true;
            }
            if (gap < _near)
            {
                if (Body.WalkDue) Body.Walk(Body.Escape(at, Body.transform.position - at), _speed);
                return true;
            }
            Body.Halt();
            Body.Turn(at - Body.transform.position, TurnSpeed, dt);
            return true;
        }
        #endregion
    }
}
