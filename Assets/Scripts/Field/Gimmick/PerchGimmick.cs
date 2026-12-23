using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '제자리에서 기다리기' (거대 거미): 할 일이 없으면 태어난 자리로 돌아가 기다림. 그 자리가 나무 밑이면 나무 위로 올라가 숨고, 파티를 봐도 안 내려옴 (맞으면 떨어짐). 그 자리에서 너무 멀리 쫓아왔으면 그만두고 돌아감</summary>
    public sealed partial class PerchGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum PerchStep
        {
            /// <summary>제자리로 돌아가기</summary>
            Go,

            /// <summary>나무 위로 오르기</summary>
            Climb,

            /// <summary>기다리기</summary>
            Wait,

            /// <summary>나무에서 떨어지기 (맞음)</summary>
            Down,
        }

        /// <summary>제자리에 다 온 것으로 칠 거리 (m)</summary>
        const float ArriveDistance = 0.8f;

        /// <summary>멀리 쫓아왔다가 돌아갈 때, 제자리에서 이만큼(멀어진 것으로 칠 거리 대비)까지는 파티를 봐도 그냥 돌아감</summary>
        const float CalmRatio = 0.5f;

        /// <summary>올라가는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _height = 4.2f;

        /// <summary>오르는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _climbSpeed = 3f;

        /// <summary>제자리에서 이보다 멀면 쫓기를 그만두고 돌아감 (m)</summary>
        [SerializeField, Min(0f)] float _leash = 35f;

        /// <summary>지금 단계</summary>
        PerchStep _step;

        /// <summary>제자리 (태어난 자리)</summary>
        Vector3 _spot;

        /// <summary>제자리가 나무 밑인지</summary>
        bool _onTree;

        /// <summary>기다리기 시작할 때의 체력</summary>
        float _hp;

        /// <summary>기다리는 동안은 싸우는 것이 아님</summary>
        public override bool Fights => false;

        /// <summary>제자리에서 너무 멀리 왔는지</summary>
        bool Strayed => Body.FlatDistance(_spot) > _leash;

        #region Bind - 태어난 자리를 제자리로 삼고, 나무 밑인지 봄
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _spot = body.transform.position;
            _onTree = field.IsUnderTree(_spot);
        }
        #endregion

        #region CanStart - 파티를 못 알아챘거나, 제자리에서 너무 멀리 쫓아왔는지
        public override bool CanStart() => Body.Noticed == null || Strayed;
        #endregion

        #region Enter - 제자리로 돌아가기부터
        public override void Enter()
        {
            if (Strayed) Body.GiveUp();
            Begin(PerchStep.Go);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">시작할 단계</param>
        void Begin(PerchStep step)
        {
            _step = step;
            _hp = Body.Unit.Hp;
            Body.BeginStep(step == PerchStep.Wait ? EnemyPose.Low : EnemyPose.Stand);
        }
        #endregion

        #region Tick - 돌아가서, 나무 밑이면 올라가 숨어 기다림 (맞으면 떨어짐). 아니면 파티를 알아챌 때까지 기다림
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            switch (_step)
            {
                case PerchStep.Go:
                    if (Body.Noticed != null && Body.FlatDistance(_spot) < _leash * CalmRatio) return false;
                    if (Body.FlatDistance(_spot) > ArriveDistance) Body.Walk(_spot, Body.Monster.Speed);
                    else Settle();
                    return true;
                case PerchStep.Climb:
                    if (Body.Unit.Hp < _hp) Begin(PerchStep.Down);
                    else if (Body.Fly(_spot + Vector3.up * _height, _climbSpeed, dt)) Begin(PerchStep.Wait);
                    return true;
                case PerchStep.Wait:
                    Body.Halt();
                    if (!_onTree) return Body.Noticed == null;
                    if (Body.Unit.Hp < _hp) Begin(PerchStep.Down);
                    return true;
                default:
                    return !Body.Drop(dt);
            }
        }
        #endregion

        #region Settle - 제자리에 옴: 나무 밑이면 모험가가 못 알아채게 숨어서 오르고, 아니면 거기서 기다림
        void Settle()
        {
            if (_onTree) Body.SetCover(FieldCover.Unnoticed);
            Begin(_onTree ? PerchStep.Climb : PerchStep.Wait);
        }
        #endregion

        #region Exit - 드러남
        public override void Exit() => Body.SetCover(FieldCover.Open);
        #endregion
    }
}
