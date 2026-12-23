using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '길 막기' (거대 거미): 무리의 다른 거미가 사람을 끌고 가는 동안 굴 어귀에 나란히 서서, 구하러 다가오는 사람을 묾. 쫓아가지는 않음</summary>
    public sealed partial class GuardGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum GuardStep
        {
            /// <summary>굴로 가는 길에 서기</summary>
            Post,

            /// <summary>몸을 들기 (준비)</summary>
            Ready,

            /// <summary>물고 난 빈틈 (후딜)</summary>
            Recover,
        }

        /// <summary>한 줄에 서는 수 (어귀 양쪽. 가운데는 끌고 들어가는 거미가 지나감)</summary>
        const int LaneCount = 2;

        /// <summary>어귀 가운데에서 옆으로 떨어진 거리 (m)</summary>
        const float LaneGap = 1.6f;

        /// <summary>뒷줄이 앞줄보다 나와 선 거리 (m)</summary>
        const float RowGap = 2f;

        /// <summary>설 자리에 다 온 것으로 칠 거리 (m)</summary>
        const float ArriveDistance = 0.7f;

        /// <summary>다가오는 사람을 보는 거리 (m)</summary>
        const float WatchDistance = 14f;

        /// <summary>그 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 360f;

        /// <summary>물려고 몸을 드는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _readySeconds = 0.45f;

        /// <summary>물 때 닿는 거리보다 더 내미는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _lunge = 0.4f;

        /// <summary>물고 난 빈틈 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 0.7f;

        /// <summary>무리를 담는 목록 (다시 씀)</summary>
        readonly List<EnemyController> _pack = new();

        /// <summary>지금 단계</summary>
        GuardStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>사는 굴</summary>
        DenView _den;

        /// <summary>설 자리</summary>
        Vector3 _post;

        /// <summary>무는 사람</summary>
        FieldUnitController _prey;

        #region Bind - 사는 굴을 찾음 (태어난 자리에서 가장 가까운 굴)
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _den = field.NearestDen(body.transform.position);
        }
        #endregion

        #region CanStart - 무리의 다른 거미가 사람을 끌고 가는 중인지
        public override bool CanStart() => _den != null && FindPost();
        #endregion

        #region FindPost - 끌고 가는 거미가 있으면 어귀에 나란히 설 자리를 정함 (번호가 앞선 무리 수가 이 거미의 차례). 없으면 false
        bool FindPost()
        {
            Field.FindPack(Body, EnemyController.GiveUpDistance, _pack);
            // 끌고 가는 거미가 있는지, 이 거미 앞에 설 수
            bool hauling = false;
            int turn = 0;
            foreach (EnemyController mate in _pack)
            {
                if (mate == Body) continue;
                if (mate.TryGetComponent(out DragGimmick drag) && drag.IsHauling) hauling = true;
                else if (mate.GetInstanceID() < Body.GetInstanceID()) turn++;
            }
            // 어귀 (굴 밖을 봄)
            Transform mouth = _den.Mouth;
            _post = mouth.position + mouth.right * (turn % LaneCount == 0 ? LaneGap : -LaneGap) + mouth.forward * (turn / LaneCount * RowGap);
            return hauling;
        }
        #endregion

        #region Enter - 설 자리로 가기부터
        public override void Enter() => Begin(GuardStep.Post, EnemyPose.Stand, 0f);
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">시작할 단계</param>
        /// <param name="pose">그 단계의 자세</param>
        /// <param name="seconds">그 단계의 시간 (초)</param>
        void Begin(GuardStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 나무 위였으면 내려와서, 어귀에 서 있다가 닿는 사람을 묾. 끌고 가는 거미가 없어졌으면 끝 (무는 중이면 마저 함)
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (!Body.Drop(dt)) return true;
            _left -= dt * Body.Unit.AttackRate;
            switch (_step)
            {
                case GuardStep.Post:
                    return Stand(dt);
                case GuardStep.Ready:
                    Body.Halt();
                    if (_left > 0f) return true;
                    if (_prey != null && _prey.IsAlive && !_prey.IsHeld && Body.DistanceTo(_prey.transform.position) <= Body.Reach(_prey) + _lunge) _prey.TakeDamage(Body.Monster.Damage, Body.Unit);
                    Begin(GuardStep.Recover, EnemyPose.Strike, _recoverSeconds);
                    return true;
                default:
                    Body.Halt();
                    if (_left <= 0f) Begin(GuardStep.Post, EnemyPose.Stand, 0f);
                    return true;
            }
        }
        #endregion

        #region Stand - 설 자리로 가서 다가오는 사람을 봄. 닿으면 물기 시작. 끌고 가는 거미가 없어졌으면 false
        /// <param name="dt">이번 프레임 시간 (초)</param>
        bool Stand(float dt)
        {
            if (Body.Sensing)
            {
                if (!FindPost()) return false;
                _prey = Field.Nearest(FieldTeam.Party, Body.transform.position, WatchDistance);
            }
            if (_prey != null && Body.DistanceTo(_prey.transform.position) <= Body.Reach(_prey))
            {
                Begin(GuardStep.Ready, EnemyPose.Raise, _readySeconds);
                return true;
            }
            if (Body.FlatDistance(_post) > ArriveDistance)
            {
                Body.Walk(_post, Body.Monster.Speed);
                return true;
            }
            Body.Halt();
            Body.Turn(_prey != null ? _prey.transform.position - Body.transform.position : _den.Mouth.forward, TurnSpeed, dt);
            return true;
        }
        #endregion
    }
}
