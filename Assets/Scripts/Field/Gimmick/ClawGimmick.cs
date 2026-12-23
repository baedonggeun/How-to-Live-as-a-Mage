using UnityEngine;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>기믹 '할퀴기' (하피가 하늘에서 하는 기본 행동): 홀리지 않은 가장 가까운 사람에게 낮게 날아가 발톱으로 할퀴고 조금 물러남</summary>
    public sealed partial class ClawGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum ClawStep
        {
            /// <summary>날아가기</summary>
            Approach,

            /// <summary>발 들기 (준비)</summary>
            Ready,

            /// <summary>물러나기 (후딜)</summary>
            Back,
        }

        /// <summary>할퀼 사람을 찾는 거리 (m)</summary>
        const float SeekDistance = 40f;

        /// <summary>그 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>할퀼 때 닿는 거리보다 이만큼 더 멀어도 맞음 (m)</summary>
        const float MissMargin = 0.8f;

        /// <summary>나는 높이 (m, 그 사람 발밑에서). 사람 키 안이라 칼도 닿음</summary>
        [SerializeField, Min(0f)] float _height = 1.2f;

        /// <summary>발을 드는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _readySeconds = 0.5f;

        /// <summary>물러나는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _backSeconds = 0.8f;

        /// <summary>둘레 사람을 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _people = new();

        /// <summary>지금 단계</summary>
        ClawStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>할퀼 사람</summary>
        FieldUnitController _prey;

        /// <summary>물러날 자리</summary>
        Vector3 _away;

        #region CanStart - 하늘에 있고, 홀리지 않은 사람이 있는지
        public override bool CanStart() => Body.IsAloft && Body.Noticed != null && PickPrey() != null;
        #endregion

        #region PickPrey - 가장 가까운, 홀리지 않은 사람 (없으면 null)
        FieldUnitController PickPrey()
        {
            Field.FindInRadius(FieldTeam.Party, Body.transform.position, SeekDistance, _people);
            // 고른 사람과 거리
            FieldUnitController best = null;
            float bestDistance = float.MaxValue;
            foreach (FieldUnitController person in _people)
            {
                float distance = Body.FlatDistance(person.transform.position);
                if (distance >= bestDistance || person.IsCharmed) continue;
                best = person;
                bestDistance = distance;
            }
            return best;
        }
        #endregion

        #region Enter - 할퀼 사람을 정하고 날아가기부터
        public override void Enter()
        {
            _prey = PickPrey();
            Begin(ClawStep.Approach, EnemyPose.Stand, 0f);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">시작할 단계</param>
        /// <param name="pose">그 단계의 자세</param>
        /// <param name="seconds">그 단계의 시간 (초)</param>
        void Begin(ClawStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 날아가서 할퀴고 물러남. 다 물러났거나 할퀼 사람이 없으면 끝
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (!Body.IsAloft || _prey == null || !_prey.IsAlive || _prey.IsHeld) return false;
            _left -= dt * Body.Unit.AttackRate;
            // 그 사람 자리
            Vector3 at = _prey.transform.position;
            switch (_step)
            {
                case ClawStep.Approach:
                    if (Body.Sensing) _prey = PickPrey();
                    if (_prey == null) return false;
                    if (Body.DistanceTo(at) > Body.Reach(_prey)) Body.Fly(at + Vector3.up * _height, Body.Monster.Speed, dt);
                    else Begin(ClawStep.Ready, EnemyPose.Raise, _readySeconds);
                    return true;
                case ClawStep.Ready:
                    Body.Turn(at - Body.transform.position, TurnSpeed, dt);
                    if (_left <= 0f) Strike();
                    return true;
                default:
                    Body.Fly(_away, Body.Monster.Speed * 0.5f, dt);
                    Body.Turn(at - Body.transform.position, TurnSpeed, dt);
                    return _left > 0f;
            }
        }
        #endregion

        #region Strike - 아직 닿으면 할퀴고 뒤로 물러나기 시작
        void Strike()
        {
            if (Body.DistanceTo(_prey.transform.position) <= Body.Reach(_prey) + MissMargin) _prey.TakeDamage(Body.Monster.Damage, Body.Unit);
            _away = Body.transform.position - Body.transform.forward * 2f + Vector3.up * 1.2f;
            Begin(ClawStep.Back, EnemyPose.Warn, _backSeconds);
        }
        #endregion
    }
}
