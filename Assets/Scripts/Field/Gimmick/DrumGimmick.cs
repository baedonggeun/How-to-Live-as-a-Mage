using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '북 치기' (오크 주술사): 파티를 알아챘고 자기에게 북의 효과가 없으면 (싸움이 시작될 때, 효과가 끝났을 때) 북 들기(준비) → 북 치기(때리기) → 북 내리기(후딜). 치는 순간 둘레에 있는 같은 무리가 자기까지 모두 한동안 이동·공격이 빨라지고 안 달아남. 북을 들고 있을 때 쓰러지면 아무도 못 들음</summary>
    public sealed partial class DrumGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum DrumStep
        {
            /// <summary>북 들기 (준비)</summary>
            Lift,

            /// <summary>북 치기 (때리기)</summary>
            Beat,

            /// <summary>북 내리기 (후딜)</summary>
            Lower,
        }

        /// <summary>북을 들면서 알아챈 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>북을 치는 자세를 보이는 시간 (초). 효과는 처음 치는 순간에 다 걸림</summary>
        const float BeatSeconds = 0.6f;

        /// <summary>북을 드는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _windSeconds = 0.7f;

        /// <summary>북을 내리는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 1f;

        /// <summary>북소리가 들리는 거리 (m). 같은 무리만 들음</summary>
        [SerializeField, Min(0f)] float _hearDistance = 20f;

        /// <summary>북소리를 들은 몸의 이동·공격 빠르기 배율</summary>
        [SerializeField, Min(1f)] float _speedScale = 1.2f;

        /// <summary>북의 효과가 가는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _effectSeconds = 20f;

        /// <summary>북소리를 들은 무리 (다시 씀)</summary>
        readonly List<EnemyController> _heard = new();

        /// <summary>지금 단계</summary>
        DrumStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        #region CanStart - 파티를 알아챘고 북의 효과가 없는지
        public override bool CanStart() => Body.Noticed != null && !Body.Unit.HearsDrum;
        #endregion

        #region Enter - 북 들기부터
        public override void Enter() => Begin(DrumStep.Lift, EnemyPose.Raise, _windSeconds);
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(DrumStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 제자리에서 지금 단계를 돌림 (상태 이상 공격 빠르기로 흐름). 북을 들다가 알아챈 사람이 없어지면 끝, 북을 다 내렸으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            switch (_step)
            {
                case DrumStep.Lift:
                    if (Body.Noticed == null) return false;
                    Body.Turn(Body.Noticed.transform.position - Body.transform.position, TurnSpeed, dt);
                    if (_left <= 0f) Beat();
                    return true;
                case DrumStep.Beat:
                    if (_left <= 0f) Begin(DrumStep.Lower, EnemyPose.Spent, _recoverSeconds);
                    return true;
                default:
                    return _left > 0f;
            }
        }
        #endregion

        #region Beat - 북을 침: 북소리가 들리는 곳의 같은 무리가 다 (자기도) 북의 효과를 받음
        void Beat()
        {
            Field.FindPack(Body, _hearDistance, _heard);
            foreach (EnemyController listener in _heard) listener.Unit.HearDrum(_speedScale, _effectSeconds);
            Begin(DrumStep.Beat, EnemyPose.Alarm, BeatSeconds);
        }
        #endregion
    }
}
