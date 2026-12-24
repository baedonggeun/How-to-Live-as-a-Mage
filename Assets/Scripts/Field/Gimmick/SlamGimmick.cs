using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '붉은 원 강타' (고블린 족장): 싸우는 동안 정한 간격마다 마법사가 선 자리에 붉은 원을 띄우고, 잠깐 뒤 그 안의 사람을 모두 때림. 다른 사람을 쫓고 있거나 멀리 있어도 마법사 자리를 침. 원은 띄운 자리에 그대로 있어서, 그사이 걸어 나가면 안 맞음</summary>
    public sealed partial class SlamGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum SlamStep
        {
            /// <summary>붉은 원 띄우기 (준비)</summary>
            Mark,

            /// <summary>강타 (때리기)</summary>
            Slam,

            /// <summary>숨 고르기 (후딜)</summary>
            Recover,
        }

        /// <summary>붉은 원 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>내려치는 자세를 보이는 시간 (초). 피해는 내려치는 순간에 다 들어감</summary>
        const float SlamSeconds = 0.3f;

        /// <summary>붉은 원 (몸에 붙은 표시. 인스펙터에서만 연결)</summary>
        [SerializeField] GroundMarkSequence _mark;

        /// <summary>원을 띄운 때부터 다음 원까지 최소 시간 (초, 싸우는 동안만 셈)</summary>
        [SerializeField, Min(0f)] float _intervalMin = 6f;

        /// <summary>원을 띄운 때부터 다음 원까지 최대 시간 (초)</summary>
        [SerializeField, Min(0f)] float _intervalMax = 8f;

        /// <summary>원의 반지름 (m)</summary>
        [SerializeField, Min(0f)] float _radius = 5f;

        /// <summary>원을 띄우고 내려치기까지 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _windSeconds = 1.1f;

        /// <summary>원 안의 사람마다 주는 피해</summary>
        [SerializeField, Min(0f)] float _damage = 38f;

        /// <summary>숨 고르는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 1f;

        /// <summary>원 안에 있던 사람 (칠 때마다 다시 씀)</summary>
        readonly List<FieldUnitController> _hit = new();

        /// <summary>지금 단계</summary>
        SlamStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>다음 원까지 (초)</summary>
        float _wait;

        /// <summary>원을 띄운 자리 (땅)</summary>
        Vector3 _at;

        #region Bind - 첫 원까지의 시간을 고름
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _wait = Random.Range(_intervalMin, _intervalMax);
        }
        #endregion

        #region Flow - 싸우는 동안 다음 원까지의 시간이 흐름 (상태 이상 공격 빠르기로)
        /// <param name="dt">프레임 시간 (초)</param>
        public override void Flow(float dt)
        {
            if (Body.Noticed != null) _wait -= dt * Body.Unit.AttackRate;
        }
        #endregion

        #region CanStart - 싸우는 중이고, 원을 띄울 때가 됐고, 마법사가 살아서 쫓는 거리 안에 드러나 있는지
        public override bool CanStart()
        {
            if (_wait > 0f || Body.Noticed == null) return false;
            // 마법사
            FieldUnitController mage = Field.Player;
            return mage.IsAlive && mage.Cover != FieldCover.Inside && FieldService.SameLevel(mage.transform.position, Body.transform.position)
                && Body.DistanceTo(mage.transform.position) <= EnemyController.GiveUpDistance;
        }
        #endregion

        #region Enter - 마법사가 선 땅에 붉은 원을 띄우고 무기를 치켜듦. 다음 원까지의 시간은 지금부터 셈
        public override void Enter()
        {
            _wait = Random.Range(_intervalMin, _intervalMax);
            _at = FieldService.Below(Field.Player.transform.position);
            _mark.Show(_at, _radius);
            Begin(SlamStep.Mark, EnemyPose.Raise, _windSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(SlamStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 제자리에서 원 쪽을 보고 서 있다가 내려치고 숨을 고름 (상태 이상 공격 빠르기로 흐름)
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            switch (_step)
            {
                case SlamStep.Mark:
                    Body.Turn(_at - Body.transform.position, TurnSpeed, dt);
                    if (_left <= 0f) Slam();
                    return true;
                case SlamStep.Slam:
                    if (_left <= 0f) Begin(SlamStep.Recover, EnemyPose.Spent, _recoverSeconds);
                    return true;
                default:
                    return _left > 0f;
            }
        }
        #endregion

        #region Slam - 원 안의 사람을 모두 때리고 원을 거둠
        void Slam()
        {
            _mark.Hide();
            Field.FindInRadius(FieldTeam.Party, _at, _radius, _hit);
            foreach (FieldUnitController person in _hit) person.TakeDamage(_damage, Body.Unit);
            Begin(SlamStep.Slam, EnemyPose.Swing, SlamSeconds);
        }
        #endregion

        #region Exit - 치기 전에 그만뒀으면 (쓰러짐, 부하 부르기) 원을 거둠
        public override void Exit() => _mark.Hide();
        #endregion
    }
}
