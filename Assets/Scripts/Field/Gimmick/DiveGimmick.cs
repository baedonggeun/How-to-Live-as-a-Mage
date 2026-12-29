using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '내리꽂기' (와이번, 독수리): 하늘을 맴돌다가 날개를 접고(준비), 그때 사람이 서 있던 자리로 내리꽂아 둘레를 때리고 밀어낸 다음 천천히 솟아오름(후딜). 접은 다음에 자리를 옮기면 헛침. 나무 밑에 있는 사람에게는 못 내려옴. 무리에 둘이면 서로 반대쪽으로 맴돌다가 번갈아 내리꽂음</summary>
    public sealed partial class DiveGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum DiveStep
        {
            /// <summary>맴돌기</summary>
            Circle,

            /// <summary>날개 접기 (준비)</summary>
            Fold,

            /// <summary>내리꽂기 (때리기)</summary>
            Dive,

            /// <summary>솟아오르기 (후딜)</summary>
            Rise,
        }

        /// <summary>덮칠 사람을 찾는 거리 (m)</summary>
        const float SeekDistance = 40f;

        /// <summary>도는 원에서 앞서 보고 가는 각도 (도)</summary>
        const float Ahead = 30f;

        /// <summary>그 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>맴도는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _height = 12f;

        /// <summary>맴도는 반지름 (m)</summary>
        [SerializeField, Min(0f)] float _radius = 11f;

        /// <summary>맴도는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _circleSpeed = 10f;

        /// <summary>맴도는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _circleSeconds = 2.5f;

        /// <summary>날개를 접는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _foldSeconds = 1f;

        /// <summary>내리꽂는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _diveSpeed = 24f;

        /// <summary>내리꽂은 자리에서 이 안에 있으면 맞음 (m)</summary>
        [SerializeField, Min(0f)] float _hitRadius = 1.8f;

        /// <summary>내리꽂기 피해 (몬스터 데이터의 피해는 땅에서 무는 것)</summary>
        [SerializeField, Min(0f)] float _damage = 32f;

        /// <summary>맞은 사람을 밀어내는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _pushDistance = 3f;

        /// <summary>솟아오르는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0.1f)] float _riseSeconds = 2.5f;

        /// <summary>둘레 사람과 무리를 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _people = new();
        readonly List<EnemyController> _pack = new();

        /// <summary>지금 단계</summary>
        DiveStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>덮칠 사람</summary>
        FieldUnitController _prey;

        /// <summary>내리꽂을 자리, 솟아오를 자리</summary>
        Vector3 _goal;

        /// <summary>맴도는 쪽 (1이나 -1. 무리에서 하나 건너 반대쪽)</summary>
        float _side = 1f;

        /// <summary>날개를 접었거나 내리꽂는 중인지 (무리에서 하나씩 함)</summary>
        bool _diving;

        #region CanStart - 하늘에 있고, 덮칠 수 있는 사람이 있는지
        public override bool CanStart() => Body.IsAloft && Body.Noticed != null && PickPrey() != null;
        #endregion

        #region PickPrey - 가장 가까운, 나무 밑이 아닌 사람 (없으면 null)
        FieldUnitController PickPrey()
        {
            Field.FindInRadius(FieldTeam.Party, Body.transform.position, SeekDistance, _people);
            // 고른 사람과 거리
            FieldUnitController best = null;
            float bestDistance = float.MaxValue;
            foreach (FieldUnitController person in _people)
            {
                float distance = Body.FlatDistance(person.transform.position);
                if (distance >= bestDistance || Field.IsUnderTree(person.transform.position)) continue;
                best = person;
                bestDistance = distance;
            }
            return best;
        }
        #endregion

        #region Enter - 덮칠 사람과 맴도는 쪽을 정하고 맴돌기부터
        public override void Enter()
        {
            _prey = PickPrey();
            _side = Field.PackOf(Body).Rank % 2 == 0 ? 1f : -1f;
            Begin(DiveStep.Circle, EnemyPose.Stand, _circleSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">시작할 단계</param>
        /// <param name="pose">그 단계의 자세</param>
        /// <param name="seconds">그 단계의 시간 (초)</param>
        void Begin(DiveStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            _diving = step is DiveStep.Fold or DiveStep.Dive;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 다 솟아올랐으면 끝. 땅에 떨어졌거나 덮칠 사람이 없으면 끝
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (!Body.IsAloft) return false;
            _left -= dt * Body.Unit.AttackRate;
            switch (_step)
            {
                case DiveStep.Circle: return Circle(dt);
                case DiveStep.Fold:
                    if (_prey != null) Body.Turn(_prey.transform.position - Body.transform.position, TurnSpeed, dt);
                    if (_left > 0f) return true;
                    if (_prey == null || !_prey.IsAlive || _prey.IsHeld || Field.IsUnderTree(_prey.transform.position)) return false;
                    _goal = _prey.transform.position;
                    Begin(DiveStep.Dive, EnemyPose.Fold, 0f);
                    return true;
                case DiveStep.Dive:
                    if (Body.Fly(_goal, _diveSpeed, dt)) Hit();
                    return true;
                default:
                    Body.Fly(_goal, _height / _riseSeconds, dt);
                    return _left > 0f;
            }
        }
        #endregion

        #region Circle - 그 사람 위를 맴돎 (살필 차례마다 덮칠 사람을 다시 고름). 다 돌았고 무리에서 내리꽂는 것이 없으면 날개를 접음. 덮칠 사람이 없으면 false
        /// <param name="dt">이번 프레임 시간 (초)</param>
        bool Circle(float dt)
        {
            if (Body.Sensing) _prey = PickPrey();
            if (_prey == null) return false;
            Body.Fly(GimmickCalculator.Orbit(_prey.transform.position, Body.transform.position, _radius, Ahead * _side) + Vector3.up * _height, _circleSpeed, dt);
            if (_left <= 0f && !MateDives()) Begin(DiveStep.Fold, EnemyPose.Fold, _foldSeconds);
            return true;
        }
        #endregion

        #region MateDives - 무리의 다른 하나가 내리꽂는 중인지 (둘이면 번갈아 덮치게)
        bool MateDives()
        {
            Field.FindPack(Body, EnemyController.GiveUpDistance, _pack);
            foreach (EnemyController mate in _pack)
                if (mate.TryGetComponent(out DiveGimmick dive) && dive._diving) return true;
            return false;
        }
        #endregion

        #region Hit - 내리꽂은 자리 둘레의 사람을 다 때리고 밀어낸 다음 솟아오르기
        void Hit()
        {
            Field.FindInRadius(FieldTeam.Party, _goal, _hitRadius, _people);
            foreach (FieldUnitController person in _people)
            {
                person.TakeDamage(_damage, Body.Unit);
                person.Push(Vector3.ProjectOnPlane(person.transform.position - Body.transform.position + Body.transform.forward * 0.1f, Vector3.up).normalized * _pushDistance);
            }
            _goal += Vector3.up * _height;
            Begin(DiveStep.Rise, EnemyPose.Warn, _riseSeconds);
        }
        #endregion

        #region Exit - 내리꽂다가 끊겼으면 차례를 넘김
        public override void Exit() => _diving = false;
        #endregion
    }
}
