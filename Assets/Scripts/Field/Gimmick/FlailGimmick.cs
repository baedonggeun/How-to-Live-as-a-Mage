using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '철퇴 돌리기' (오크 광전사): 파티를 알아채면 사슬 풀기(준비) → 철퇴를 돌리며 그 사람에게 걸어가기(때리기). 쇠공이 지나간 쪽에 있는 사람은 다 맞아서, 한 바퀴마다 둘레의 모두가 한 번씩 맞음. 맞아서 체력이 줄수록 걸음과 철퇴가 빨라짐. 발이 묶이면(구속·빙결) 쇠공이 땅에 떨어져 멎고(후딜), 풀려나면 다시 사슬 풀기부터</summary>
    public sealed partial class FlailGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum FlailStep
        {
            /// <summary>사슬 풀기 (준비)</summary>
            Unwind,

            /// <summary>돌리며 걸어가기 (때리기)</summary>
            Spin,

            /// <summary>멎기 (후딜)</summary>
            Stop,
        }

        /// <summary>다가갈 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>사슬을 푸는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _windSeconds = 0.7f;

        /// <summary>쇠공이 한 바퀴 도는 시간 (초). 둘레에 선 사람은 이만큼마다 한 번 맞음</summary>
        [SerializeField, Min(0.1f)] float _turnSeconds = 1f;

        /// <summary>쇠공이 닿는 거리 (m, 몸 가운데부터)</summary>
        [SerializeField, Min(0.5f)] float _reach = 2.6f;

        /// <summary>체력이 바닥일 때 걸음과 철퇴의 빠르기 배율 (잃은 체력만큼 1에서 여기까지 빨라짐)</summary>
        [SerializeField, Min(1f)] float _fastest = 1.6f;

        /// <summary>멎은 뒤 빈틈 (초, 후딜). 발이 더 오래 묶여 있으면 풀려날 때까지</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 1f;

        /// <summary>철퇴를 보이는 연출 (자식. 인스펙터에서만 연결)</summary>
        [SerializeField] FlailSequence _flail;

        /// <summary>쇠공이 닿는 거리에 있는 사람을 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _near = new();

        /// <summary>지금 단계</summary>
        FlailStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>쇠공이 있는 각도 (도, 월드)</summary>
        float _angle;

        /// <summary>잃은 체력만큼 빨라진 배율</summary>
        float Fury => Mathf.Lerp(_fastest, 1f, Body.Unit.Hp / Body.Unit.MaxHp);

        #region Bind - 철퇴를 늘어뜨린 채로 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _flail.Rest();
        }
        #endregion

        #region CanStart - 파티를 알아챘는지
        public override bool CanStart() => Body.Noticed != null;
        #endregion

        #region Enter - 사슬 풀기부터 (쇠공은 늘어뜨린 쪽에서 돌기 시작)
        public override void Enter()
        {
            _angle = GimmickCalculator.AngleOf(_flail.transform.forward);
            Begin(FlailStep.Unwind, EnemyPose.Raise, _windSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(FlailStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 지금 단계를 돌림 (상태 이상 공격 빠르기로 흐름). 어느 단계든 발이 묶이면 멎고, 다가갈 사람이 없으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            // 다가갈 사람
            FieldUnitController noticed = Body.Noticed;
            if (noticed == null) return false;
            // 상태 이상 공격 빠르기로 흐른 시간 (초)
            float flow = dt * Body.Unit.AttackRate;
            _left -= flow;
            // 발이 묶였는지
            bool bound = Body.Unit.MoveScale <= 0f;
            if (bound && _step != FlailStep.Stop) Begin(FlailStep.Stop, EnemyPose.Spent, _recoverSeconds);
            switch (_step)
            {
                case FlailStep.Unwind:
                    Body.Halt();
                    Body.Turn(noticed.transform.position - Body.transform.position, TurnSpeed, dt);
                    Whirl(flow, false);
                    if (_left <= 0f) Begin(FlailStep.Spin, EnemyPose.Stand, 0f);
                    return true;
                case FlailStep.Spin:
                    Approach(noticed, dt);
                    Whirl(flow, true);
                    return true;
                default:
                    Body.Halt();
                    _flail.Drop(_angle, Body.transform.position.y, flow);
                    if (_left <= 0f && !bound) Begin(FlailStep.Unwind, EnemyPose.Raise, _windSeconds);
                    return true;
            }
        }
        #endregion

        #region Approach - 그 사람이 닿는 거리에 들 때까지 걸어감 (체력이 줄수록 빠름)
        /// <param name="person">다가갈 사람</param>
        /// <param name="dt">프레임 시간 (초)</param>
        void Approach(FieldUnitController person, float dt)
        {
            // 그 사람 자리
            Vector3 at = person.transform.position;
            Body.Turn(at - Body.transform.position, TurnSpeed, dt);
            if (Body.FlatDistance(at) > Body.Reach(person)) Body.Walk(at, Body.Monster.Speed * Fury);
            else Body.Halt();
        }
        #endregion

        #region Whirl - 쇠공을 이번 프레임만큼 돌림 (체력이 줄수록 빠름). 때리는 중이면 쇠공이 지나간 쪽에 있는 사람이 다 맞음
        /// <param name="flow">상태 이상 공격 빠르기로 흐른 시간 (초)</param>
        /// <param name="hits">때리는 중인지 (사슬을 푸는 동안은 아님)</param>
        void Whirl(float flow, bool hits)
        {
            // 이번 프레임에 돈 각도 (도)
            float turned = 360f / _turnSeconds * Fury * flow;
            if (hits) Hit(turned);
            _angle = Mathf.Repeat(_angle + turned, 360f);
            _flail.Spin(_angle, _reach, flow);
        }
        #endregion

        #region Hit - 쇠공이 지금 각도에서 그만큼 더 도는 사이에 지나는 쪽에 있는, 닿는 거리 안의 사람을 다 때림
        /// <param name="turned">더 도는 각도 (도)</param>
        void Hit(float turned)
        {
            // 도는 가운데 (몸 자리)
            Vector3 center = Body.transform.position;
            Field.FindInRadius(FieldTeam.Party, center, _reach, _near);
            foreach (FieldUnitController person in _near)
                if (Mathf.Repeat(GimmickCalculator.AngleOf(person.transform.position - center) - _angle, 360f) < turned) person.TakeDamage(Body.Monster.Damage, Body.Unit);
        }
        #endregion

        #region Exit - 철퇴를 다시 늘어뜨림
        public override void Exit() => _flail.Rest();
        #endregion
    }
}
