using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '야영지 부르기' (오크 사냥꾼. 전초기지 밖 무리만): 창을 하나 던지고 나면 싸움마다 한 번, 조에서 하나가 숨을 들이쉬었다가(준비) 크게 외쳐서 야영지에 있는 오크를 모두 부름 (보내는 것은 무리 캡슐). 야영지가 너무 멀면 안 부름. 숨을 들이쉴 때 쓰러지면 아무도 못 들음</summary>
    [RequireComponent(typeof(ShootGimmick))]
    public sealed partial class RallyGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum RallyStep
        {
            /// <summary>숨 들이쉬기 (준비)</summary>
            Inhale,

            /// <summary>크게 외치기</summary>
            Roar,
        }

        /// <summary>파티 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>숨을 들이쉬는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _inhaleSeconds = 1f;

        /// <summary>외치는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _roarSeconds = 1.2f;

        /// <summary>야영지에서 이만큼 안에 있을 때만 부름 (m)</summary>
        [SerializeField, Min(0f)] float _hearDistance = 200f;

        /// <summary>같은 조 (다시 씀)</summary>
        readonly List<EnemyController> _pack = new();

        /// <summary>이 몸의 창 던지기</summary>
        ShootGimmick _shoot;

        /// <summary>지금 단계</summary>
        RallyStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>이번 싸움 전까지 던진 수</summary>
        int _shotsBefore;

        /// <summary>이번 싸움에서 조가 벌써 불렀는지</summary>
        bool _called;

        #region Bind - 몸과 현장 규칙을 받고, 이 몸의 창 던지기를 찾음
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _shoot = GetComponent<ShootGimmick>();
        }
        #endregion

        #region Flow - 싸우는 중이 아니면 다음 싸움에서 다시 부를 수 있음
        /// <param name="dt">프레임 시간 (초)</param>
        public override void Flow(float dt)
        {
            if (Body.Noticed != null) return;
            _called = false;
            _shotsBefore = _shoot.Shots;
        }
        #endregion

        #region CanStart - 이번 싸움에서 창을 던졌고, 조가 아직 안 불렀고, 야영지가 들릴 만큼 가깝고, 야영지의 다른 조가 아직 안 왔는지
        public override bool CanStart() => Body.IsWild && Body.Noticed != null && !_called && _shoot.Shots > _shotsBefore && Body.FlatDistance(Body.Lair) <= _hearDistance && !Field.HasOtherPackCome(Body);
        #endregion

        #region Enter - 숨 들이쉬기부터. 같은 조는 이번 싸움에서 더 안 부름
        public override void Enter()
        {
            Field.FindPack(Body, EnemyController.GiveUpDistance, _pack);
            foreach (EnemyController mate in _pack)
                if (mate.TryGetComponent(out RallyGimmick rally)) rally._called = true;
            Begin(RallyStep.Inhale, EnemyPose.Inhale, _inhaleSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(RallyStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 서서 파티 쪽을 보며 지금 단계를 돌림 (상태 이상 공격 빠르기로 흐름). 다 들이쉬었으면 외쳐서 야영지를 부르고, 다 외쳤으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            if (Body.Noticed != null) Body.Turn(Body.Noticed.transform.position - Body.transform.position, TurnSpeed, dt);
            _left -= dt * Body.Unit.AttackRate;
            if (_left > 0f) return true;
            if (_step == RallyStep.Roar) return false;
            Begin(RallyStep.Roar, EnemyPose.Roar, _roarSeconds);
            Field.ReportAlarm(Body, true);
            return true;
        }
        #endregion
    }
}
