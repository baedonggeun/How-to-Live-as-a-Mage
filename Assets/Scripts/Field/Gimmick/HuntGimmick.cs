using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '사냥' (늑대·아울베어·고블린·오크. 전초기지 밖 무리만): 무리 캡슐이 사냥감이나 다투는 상대를 알려 주면 쫓아가서 뭄. 사냥감이 쓰러지면 둘러서서 먹고, 더 센 짐승이 오면 물러나 기다림. 파티를 알아채면 그만두고 싸움</summary>
    public sealed partial class HuntGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum HuntStep
        {
            /// <summary>쫓아가기</summary>
            Chase,

            /// <summary>물 준비</summary>
            Ready,

            /// <summary>문 뒤 숨 고르기</summary>
            Rest,

            /// <summary>먹기</summary>
            Eat,

            /// <summary>물러나 기다리기</summary>
            Yield,
        }

        /// <summary>볼 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>무는 순간 이만큼 더 멀어져 있어도 맞음 (m)</summary>
        const float BiteMargin = 0.8f;

        /// <summary>시체 둘레에 서는 거리 (m, 자기 반지름에 더함)</summary>
        const float EatDistance = 0.9f;

        /// <summary>서려던 자리에 이만큼 다가가면 다 온 것 (m)</summary>
        const float ArriveDistance = 0.5f;

        /// <summary>물러나 기다리는 거리 (m)</summary>
        const float YieldDistance = 16f;

        /// <summary>서려던 자리로 가는 가장 긴 시간 (초. 막혀서 못 가면 그 자리에 섬)</summary>
        const float ApproachSeconds = 5f;

        /// <summary>물 준비를 하는 동안 닿는 거리의 이만큼까지는 바짝 따라붙음 (달아나는 사냥감을 안 놓치게)</summary>
        const float CloseRatio = 0.7f;

        /// <summary>물 준비를 하는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _readySeconds = 0.4f;

        /// <summary>지금 하는 일 (바뀌면 단계를 처음부터)</summary>
        WildErrand _errand;

        /// <summary>지금 단계</summary>
        HuntStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>먹거나 기다리러 설 자리</summary>
        Vector3 _spot;

        /// <summary>파티와 싸우는 것이 아님</summary>
        public override bool Fights => false;

        #region CanStart - 무리 캡슐이 시킨 일이 있고, 알아챈 사람이 없고, 겁먹지 않았는지
        public override bool CanStart() => Body.Errand != WildErrand.None && Body.Threat == null;
        #endregion

        #region Enter - 시킨 일을 처음부터
        public override void Enter() => Obey();
        #endregion

        #region Obey - 시킨 일의 첫 단계로: 쫓아가기, 시체 둘레의 제자리로 가서 먹기, 지금 선 쪽으로 물러나기
        void Obey()
        {
            _errand = Body.Errand;
            switch (_errand)
            {
                case WildErrand.Catch:
                    Begin(HuntStep.Chase, EnemyPose.Stand, 0f);
                    break;
                case WildErrand.Eat:
                    // 무리의 지금 모습 (저마다 둘레의 한 자리를 맡음)
                    PackSpec pack = Field.PackOf(Body);
                    _spot = GimmickCalculator.OnRing(Body.Meal, GimmickCalculator.RingSlot(GimmickCalculator.AngleOf(pack.Center - Body.Meal), pack.Rank, pack.Alive), Body.Unit.Radius + EatDistance);
                    Begin(HuntStep.Eat, EnemyPose.Stand, ApproachSeconds);
                    break;
                default:
                    // 시체에서 지금 선 쪽
                    Vector3 away = Vector3.ProjectOnPlane(Body.transform.position - Body.Meal, Vector3.up);
                    _spot = Body.Meal + (away.sqrMagnitude > 0.01f ? away.normalized : -Body.transform.forward) * YieldDistance;
                    Begin(HuntStep.Yield, EnemyPose.Stand, ApproachSeconds);
                    break;
            }
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(HuntStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 시킨 일을 돌림. 일이 없어졌거나 사람을 알아챘거나 겁먹었으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (!CanStart()) return false;
            if (_errand != Body.Errand) Obey();
            _left -= dt * Body.Unit.AttackRate;
            if (_errand == WildErrand.Catch) Catch(dt);
            else Stay(_errand == WildErrand.Eat ? EnemyPose.Feed : EnemyPose.Low, dt);
            return true;
        }
        #endregion

        #region Catch - 쫓아가서, 닿으면 따라붙으며 준비했다가 물고, 숨을 고른 다음 다시. 쓰러졌으면 다음에 시킬 일을 서서 기다림
        /// <param name="dt">프레임 시간 (초)</param>
        void Catch(float dt)
        {
            // 쫓는 몬스터
            EnemyController quarry = Body.Quarry;
            if (quarry == null || !quarry.Unit.IsAlive)
            {
                Body.Halt();
                return;
            }
            // 그 몬스터의 자리와 거기까지 거리, 닿는 거리
            Vector3 at = quarry.transform.position;
            float distance = Body.DistanceTo(at);
            float reach = Body.Reach(quarry.Unit);
            if (_step == HuntStep.Chase && distance <= reach) Begin(HuntStep.Ready, EnemyPose.Ready, _readySeconds);
            if (_step != HuntStep.Rest && distance > reach * CloseRatio) Body.Walk(at, Body.Monster.Speed);
            else
            {
                Body.Halt();
                Body.Turn(at - Body.transform.position, TurnSpeed, dt);
            }
            if (_step == HuntStep.Chase || _left > 0f) return;
            if (_step == HuntStep.Rest)
            {
                Begin(HuntStep.Chase, EnemyPose.Stand, 0f);
                return;
            }
            if (distance <= reach + BiteMargin) quarry.Unit.TakeDamage(Body.Monster.Damage, Body.Unit);
            Begin(HuntStep.Rest, EnemyPose.Strike, Body.Monster.AttackInterval);
        }
        #endregion

        #region Stay - 맡은 자리로 가서 시체를 보고 그 자세로 있음
        /// <param name="pose">다 와서 지을 자세</param>
        /// <param name="dt">프레임 시간 (초)</param>
        void Stay(EnemyPose pose, float dt)
        {
            if (_left > 0f && Body.FlatDistance(_spot) > ArriveDistance)
            {
                Body.Walk(_spot, Body.Monster.Speed);
                return;
            }
            _left = 0f;
            Body.Halt();
            Body.Turn(Body.Meal - Body.transform.position, TurnSpeed, dt);
            Body.BeginStep(pose);
        }
        #endregion
    }
}
