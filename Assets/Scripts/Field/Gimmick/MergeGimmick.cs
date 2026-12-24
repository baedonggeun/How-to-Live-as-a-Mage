using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '불러 합치기' (슬라임 퀸): 싸우는 동안 정한 간격마다, 되찾을 체력이 있고 둘레에 부를 수 있는 슬라임이 있으면 제자리에서 부르르 떨어 가까운 것부터 불러들임. 온 슬라임은 닿는 대로 합쳐져 없어지고, 그 슬라임에게 남은 체력만큼 되찾음. 부른 것이 다 왔거나 못 오게 됐거나 너무 오래 걸리면 끝. 사람을 삼킨 채로도 함</summary>
    public sealed partial class MergeGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum MergeStep
        {
            /// <summary>부르르 떨기</summary>
            Shiver,

            /// <summary>불러들여 합치기</summary>
            Gather,
        }

        /// <summary>부르기 시작한 때부터 다음에 부르기까지 (초, 싸우는 동안만 셈. 첫 번째도 싸우기 시작한 때부터 이만큼)</summary>
        [SerializeField, Min(0f)] float _interval = 20f;

        /// <summary>한 번에 부르는 수 (가까운 것부터)</summary>
        [SerializeField, Min(1)] int _count = 3;

        /// <summary>부르는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _callDistance = 22f;

        /// <summary>떠는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _shiverSeconds = 1f;

        /// <summary>부른 것을 기다리는 최대 시간 (초)</summary>
        [SerializeField, Min(0f)] float _gatherSeconds = 6f;

        /// <summary>둘레의 몬스터 (찾을 때마다 다시 씀)</summary>
        readonly List<FieldUnitController> _near = new();

        /// <summary>불러서 오고 있는 슬라임</summary>
        readonly List<JoinGimmick> _called = new();

        /// <summary>지금 단계</summary>
        MergeStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>다음에 부르기까지 (초)</summary>
        float _wait;

        #region Bind - 처음 부르기까지의 시간을 맞춤
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _wait = _interval;
            _called.Clear();
        }
        #endregion

        #region Flow - 싸우는 동안 다음에 부르기까지의 시간이 흐름 (상태 이상 공격 빠르기로)
        /// <param name="dt">프레임 시간 (초)</param>
        public override void Flow(float dt)
        {
            if (Body.Noticed != null) _wait -= dt * Body.Unit.AttackRate;
        }
        #endregion

        #region CanStart - 싸우는 중이고, 부를 때가 됐고, 되찾을 체력이 있고, 둘레에 부를 수 있는 슬라임이 있는지
        public override bool CanStart() => _wait <= 0f && Body.Noticed != null && Body.Unit.Hp < Body.Unit.MaxHp * Body.Unit.HealCap && FindNearest() != null;
        #endregion

        #region FindNearest - 부를 수 있는 가장 가까운 슬라임 (벌써 부른 것은 뺌. 없으면 null)
        JoinGimmick FindNearest()
        {
            Field.FindInRadius(FieldTeam.Enemy, Body.transform.position, _callDistance, _near);
            // 찾은 슬라임과 거리
            JoinGimmick best = null;
            float bestDistance = float.MaxValue;
            foreach (FieldUnitController unit in _near)
            {
                float distance = Body.DistanceTo(unit.transform.position);
                if (distance >= bestDistance || !unit.TryGetComponent(out JoinGimmick join) || !join.CanAnswer) continue;
                best = join;
                bestDistance = distance;
            }
            return best;
        }
        #endregion

        #region Enter - 부르르 떨기부터. 다음에 부르기까지의 시간은 지금부터 셈
        public override void Enter()
        {
            _wait = _interval;
            Begin(MergeStep.Shiver, _shiverSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함 (내내 떪)
        /// <param name="step">단계</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(MergeStep step, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(EnemyPose.Shiver);
        }
        #endregion

        #region Tick - 제자리에서 떨다가 부르고, 온 것을 합침. 올 것이 더 없거나 시간이 다 되면 끝 (상태 이상 공격 빠르기로 흐름. 얼었으면 못 합침)
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            if (_step == MergeStep.Shiver)
            {
                if (_left <= 0f) Call();
                return true;
            }
            if (Body.Unit.AttackRate > 0f) Gather();
            return _called.Count > 0 && _left > 0f;
        }
        #endregion

        #region Call - 가까운 것부터 정한 수까지 부름
        void Call()
        {
            for (int i = 0; i < _count; i++)
            {
                // 부를 슬라임 (더 없으면 null)
                JoinGimmick join = FindNearest();
                if (join == null) break;
                join.Answer(Body);
                _called.Add(join);
            }
            Begin(MergeStep.Gather, _gatherSeconds);
        }
        #endregion

        #region Gather - 부른 것 중 닿은 것은 합쳐서 체력을 되찾고, 못 오게 된 것(쓰러짐, 불, 얼음, 칼에 베임)은 잊음
        void Gather()
        {
            for (int i = _called.Count - 1; i >= 0; i--)
            {
                // 부른 슬라임 (치워졌으면 null)
                JoinGimmick join = _called[i];
                bool coming = join != null && join.IsComing(Body);
                if (coming && !join.Touches(Body)) continue;
                _called.RemoveAt(i);
                if (coming) Body.Unit.Heal(join.Merge());
            }
        }
        #endregion

        #region Exit - 아직 오고 있는 것은 그만 부름
        public override void Exit()
        {
            foreach (JoinGimmick join in _called)
                if (join != null) join.Dismiss(Body);
            _called.Clear();
        }
        #endregion
    }
}
