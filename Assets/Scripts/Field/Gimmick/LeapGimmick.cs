using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '뛰어올라 덮치기' (슬라임 퀸): 멀리 있는 사람 하나를 무작위로 골라 그 자리에 그림자를 드리우고, 움츠렸다가 뛰어올라 거기로 떨어지며 둘레의 사람을 모두 때리고 밀쳐 냄. 그다음 납작하게 퍼져서 빈틈이 됨. 떨어질 자리는 그림자가 질 때 정해져서, 그사이 걸어 나가면 안 맞음. 뛰어오른 다음부터 다 퍼질 때까지는 다른 기믹으로 안 넘어감. 사람을 삼킨 채로도 함</summary>
    public sealed partial class LeapGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum LeapStep
        {
            /// <summary>움츠리기 (준비)</summary>
            Crouch,

            /// <summary>뛰어올라 떨어지기</summary>
            Fly,

            /// <summary>납작하게 퍼지기 (후딜)</summary>
            Flat,
        }

        /// <summary>움츠리며 떨어질 자리 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 360f;

        /// <summary>떨어질 자리의 그림자 (몸에 붙은 표시. 인스펙터에서만 연결)</summary>
        [SerializeField] GroundMarkSequence _shadow;

        /// <summary>이보다 가까운 사람에게는 안 뜀 (m)</summary>
        [SerializeField, Min(0f)] float _minDistance = 7f;

        /// <summary>이보다 먼 사람에게는 안 뜀 (m)</summary>
        [SerializeField, Min(0f)] float _maxDistance = 22f;

        /// <summary>움츠리는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _crouchSeconds = 1f;

        /// <summary>떠 있는 시간 (초). 뛰어오른 다음에는 얼어도 안 멈춤</summary>
        [SerializeField, Min(0.1f)] float _flySeconds = 0.8f;

        /// <summary>뛰어오르는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _height = 5f;

        /// <summary>그림자의 반지름 (m). 떨어질 때 이 안의 사람이 맞음</summary>
        [SerializeField, Min(0f)] float _radius = 3.5f;

        /// <summary>떨어지며 주는 피해</summary>
        [SerializeField, Min(0f)] float _damage = 34f;

        /// <summary>맞은 사람을 밀쳐 내는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _pushDistance = 3f;

        /// <summary>퍼져 있는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _flatSeconds = 2.5f;

        /// <summary>다시 뛰기까지 쉬는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _restSeconds = 4f;

        /// <summary>둘레의 사람 (찾을 때마다 다시 씀)</summary>
        readonly List<FieldUnitController> _people = new();

        /// <summary>지금 단계</summary>
        LeapStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>다시 뛰기까지 (초)</summary>
        float _rest;

        /// <summary>뛰어오른 자리</summary>
        Vector3 _from;

        /// <summary>떨어질 자리</summary>
        Vector3 _to;

        /// <summary>뛰어오른 다음에는 다른 기믹으로 안 넘어감</summary>
        public override bool Locked => _step != LeapStep.Crouch;

        #region Bind - 바로 뛸 수 있는 몸으로 시작함
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _rest = 0f;
        }
        #endregion

        #region Flow - 다시 뛰기까지의 시간이 흐름 (상태 이상 공격 빠르기로)
        /// <param name="dt">프레임 시간 (초)</param>
        public override void Flow(float dt)
        {
            if (_rest > 0f) _rest -= dt * Body.Unit.AttackRate;
        }
        #endregion

        #region CanStart - 싸우는 중이고, 다 쉬었고, 움직일 수 있고, 멀리 있는 사람이 있는지
        public override bool CanStart() => _rest <= 0f && Body.Noticed != null && Body.Unit.MoveScale > 0f && FindFar();
        #endregion

        #region FindFar - 덮칠 만큼 멀리 있는 사람을 모음 (삼켜진 사람은 뺌). 한 명이라도 있으면 true
        bool FindFar()
        {
            Field.FindInRadius(FieldTeam.Party, Body.transform.position, _maxDistance, _people);
            for (int i = _people.Count - 1; i >= 0; i--)
                if (Body.DistanceTo(_people[i].transform.position) < _minDistance) _people.RemoveAt(i);
            return _people.Count > 0;
        }
        #endregion

        #region Enter - 멀리 있는 사람(할 수 있는지 볼 때 모은 것) 중 하나를 골라, 그 사람이 선 땅에 그림자를 드리우고 움츠림
        public override void Enter()
        {
            _to = FieldService.Landing(FieldService.Below(_people[Random.Range(0, _people.Count)].transform.position));
            _shadow.Show(_to, _radius);
            Begin(LeapStep.Crouch, EnemyPose.Crouch, _crouchSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(LeapStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 그림자 쪽을 보고 움츠렸다가 (묶여 있으면 풀릴 때까지) 뛰어올라 덮치고, 납작하게 퍼짐
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (_step == LeapStep.Fly)
            {
                Fly(dt);
                return true;
            }
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            if (_step == LeapStep.Flat) return _left > 0f;
            Body.Turn(_to - Body.transform.position, TurnSpeed, dt);
            if (_left > 0f || Body.Unit.MoveScale <= 0f) return true;
            _from = Body.transform.position;
            Begin(LeapStep.Fly, EnemyPose.Swell, _flySeconds);
            return true;
        }
        #endregion

        #region Fly - 그림자 진 자리 위까지 포물선으로 가서 떨어짐. 땅에 닿으면 덮침
        /// <param name="dt">프레임 시간 (초)</param>
        void Fly(float dt)
        {
            if (_left <= 0f)
            {
                if (Body.Drop(dt)) Crash();
                return;
            }
            _left -= dt;
            Body.Arc(_from, _to, _height, Mathf.Clamp01(1f - _left / _flySeconds));
        }
        #endregion

        #region Crash - 그림자 안의 사람을 모두 때리고 밀쳐 낸 다음 퍼짐 (사람을 삼키고 있으면 그 사람이 안 드러날 만큼만)
        void Crash()
        {
            _shadow.Hide();
            Field.FindInRadius(FieldTeam.Party, Body.transform.position, _radius, _people);
            foreach (FieldUnitController person in _people)
            {
                person.TakeDamage(_damage, Body.Unit);
                person.Push(Vector3.ProjectOnPlane(person.transform.position - Body.transform.position + Body.transform.forward * 0.1f, Vector3.up).normalized * _pushDistance);
            }
            Begin(LeapStep.Flat, Body.Held != null ? EnemyPose.Crouch : EnemyPose.Puddle, _flatSeconds);
        }
        #endregion

        #region Exit - 그림자를 거두고 쉼 (움츠리다가 다른 기믹으로 넘어갔거나 쓰러졌어도)
        public override void Exit()
        {
            _shadow.Hide();
            _rest = _restSeconds;
        }
        #endregion
    }
}
