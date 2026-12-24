using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '숲 지키기' (트렌트): 아무도 숲을 안 해쳤으면 숲 둘레를 천천히 돌며, 파티가 옆을 지나가도 안 덤비고 모험가도 상대하지 않음. 누가 숲을 해치면 무리를 깨워 덤비고, 싸움이 끝나면 다시 돎. 싸우는 동안 나무에서 깬 트렌트는 도는 대신 그 나무 자리로 돌아가 다시 나무가 됨. 숲 밖에서 태어났으면 안 함</summary>
    public sealed partial class PatrolGimmick : EnemyGimmick
    {
        /// <summary>한 번에 도는 각도 (도)</summary>
        const float StepAngle = 40f;

        /// <summary>다 온 것으로 칠 거리 (m)</summary>
        const float ArriveDistance = 2f;

        /// <summary>한 자리로 이만큼 걸어도 못 닿으면 온 것으로 침 (초. 나무에 막힘)</summary>
        const float LateSeconds = 30f;

        /// <summary>걷는 빠르기 (몬스터 속도 대비)</summary>
        [SerializeField, Range(0f, 1f)] float _pace = 0.5f;

        /// <summary>도는 원의 반지름 (숲 반지름 대비)</summary>
        [SerializeField, Range(0f, 1f)] float _ring = 0.7f;

        /// <summary>사는 숲 (숲 밖에서 태어났으면 null)</summary>
        GroveController _grove;

        /// <summary>지금 가는 자리</summary>
        Vector3 _goal;

        /// <summary>그 자리로 가는 남은 시간 (초)</summary>
        float _left;

        /// <summary>도는 동안은 싸우는 것이 아님</summary>
        public override bool Fights => false;

        #region Bind - 태어난 자리가 든 숲을 찾아 거기 사는 몬스터가 됨
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _grove = field.GroveAt(body.transform.position);
            if (_grove != null) _grove.Join(body);
        }
        #endregion

        #region CanStart - 아무도 숲을 안 해쳤거나, 해쳤는데 아직 아무도 못 알아챘는지
        public override bool CanStart() => _grove != null && (!_grove.IsHarmed || Body.Noticed == null);
        #endregion

        #region Enter - 돌기 시작. 도는 동안은 모험가가 상대하지 않음
        public override void Enter()
        {
            Body.SetCover(FieldCover.Unnoticed);
            Body.BeginStep(EnemyPose.Stand);
            Next();
        }
        #endregion

        #region Next - 다음에 갈 자리를 정함: 나무에서 깬 트렌트면 그 나무 자리, 아니면 지금 자리에서 조금 돌아간 숲 둘레
        void Next()
        {
            _left = LateSeconds;
            // 깨어난 나무, 숲 가운데, 거기서 본 이 몸 쪽
            GroveTreeController tree = _grove.TreeOf(Body);
            Vector3 center = _grove.transform.position;
            float angle = GimmickCalculator.AngleOf(Body.transform.position - center);
            _goal = tree != null ? tree.transform.position : FieldService.Sample(GimmickCalculator.OnRing(center, angle + StepAngle, _grove.Radius * _ring));
        }
        #endregion

        #region Tick - 천천히 걸어감. 누가 숲을 해쳤으면 무리를 깨우고 끝. 나무에서 깬 트렌트가 그 자리에 왔으면 다시 나무가 됨
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (_grove.IsHarmed)
            {
                // 가장 가까운 사람
                FieldUnitController person = Field.Nearest(FieldTeam.Party, Body.transform.position, EnemyController.GiveUpDistance);
                if (person != null)
                {
                    Body.Spot(person);
                    return false;
                }
            }
            _left -= dt;
            if (_left <= 0f || Body.FlatDistance(_goal) <= ArriveDistance)
            {
                if (_grove.TreeOf(Body) != null)
                {
                    _grove.Return(Body);
                    return true;
                }
                Next();
            }
            Body.Walk(_goal, Body.Monster.Speed * _pace);
            return true;
        }
        #endregion

        #region Exit - 모험가가 다시 상대함
        public override void Exit() => Body.SetCover(FieldCover.Open);
        #endregion
    }
}
