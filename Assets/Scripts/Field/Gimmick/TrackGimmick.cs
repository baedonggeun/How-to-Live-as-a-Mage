using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '발자국 쫓기' (오크 사냥꾼. 전초기지 밖 무리만): 파티를 아직 못 봤는데 가까이에 파티가 지나간 발자국이 있으면, 조에서 하나가 다가가 몸을 낮추고 살핀 다음 조가 다 같이 파티를 따라감 (보내는 것은 무리 캡슐)</summary>
    public sealed partial class TrackGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum TrackStep
        {
            /// <summary>발자국으로 가기</summary>
            Approach,

            /// <summary>발자국 살피기</summary>
            Look,
        }

        /// <summary>발자국에 이만큼 다가가면 다 온 것 (m)</summary>
        const float ArriveDistance = 1f;

        /// <summary>발자국으로 가는 가장 긴 시간 (초. 막혀서 못 가면 그 자리에서 살핌)</summary>
        const float ApproachSeconds = 6f;

        /// <summary>발자국이 보이는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _sight = 12f;

        /// <summary>살피는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _lookSeconds = 2f;

        /// <summary>한 번 살핀 다음 조가 다시 살피기까지 (초)</summary>
        [SerializeField, Min(0f)] float _restSeconds = 120f;

        /// <summary>같은 조 (다시 씀)</summary>
        readonly List<EnemyController> _pack = new();

        /// <summary>지금 단계</summary>
        TrackStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>다시 살필 수 있을 때까지 남은 시간 (초)</summary>
        float _rest;

        /// <summary>찾은 발자국 자리</summary>
        Vector3 _print;

        /// <summary>파티와 싸우는 기믹이 아님</summary>
        public override bool Fights => false;

        #region Flow - 다시 살필 때까지의 시간이 흐름
        /// <param name="dt">프레임 시간 (초)</param>
        public override void Flow(float dt) => _rest -= dt;
        #endregion

        #region CanStart - 한가하고 (알아챈 사람도, 시킨 일도 없고, 쉬는 때도 아님), 조가 살핀 지 오래됐고, 가까이에 발자국이 있는지
        public override bool CanStart() => Body.IsWild && _rest <= 0f && Body.Threat == null && Body.Errand == WildErrand.None && !Body.WantsRest && Field.FindPrint(Body.transform.position, _sight, out _);
        #endregion

        #region Enter - 가장 새 발자국으로 가기부터. 같은 조는 한동안 안 살핌
        public override void Enter()
        {
            Field.FindPrint(Body.transform.position, _sight, out _print);
            Field.FindPack(Body, EnemyController.GiveUpDistance, _pack);
            foreach (EnemyController mate in _pack)
                if (mate.TryGetComponent(out TrackGimmick track)) track._rest = _restSeconds;
            Begin(TrackStep.Approach, EnemyPose.Stand, ApproachSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(TrackStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 발자국으로 가서 살핌. 다 살폈으면 조가 따라가게 알리고 끝. 파티를 알아챘거나 겁먹었거나 시킨 일이 생기면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (Body.Threat != null || Body.Errand != WildErrand.None) return false;
            _left -= dt * Body.Unit.AttackRate;
            if (_step == TrackStep.Approach)
            {
                if (_left <= 0f || Body.FlatDistance(_print) <= ArriveDistance) Begin(TrackStep.Look, EnemyPose.Rest, _lookSeconds);
                else Body.Walk(_print, Body.Monster.Speed);
                return true;
            }
            Body.Halt();
            if (_left > 0f) return true;
            Field.ReportTrail(Body);
            return false;
        }
        #endregion
    }
}
