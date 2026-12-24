using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '떨어져 나오기' (슬라임 퀸): 체력을 고르게 나눈 칸 하나를 지날 때마다 한 번, 출렁이다가 둘레에 다른 몬스터를 떨어뜨리고 작아지고 빨라짐. 한꺼번에 여러 칸을 지났으면 그만큼 이어서 함. 삼킨 사람은 출렁이기 시작할 때 놓음. 지난 칸 위로는 체력을 못 되찾음. 출렁이는 동안 쓰러지면 아무것도 안 나옴</summary>
    public sealed partial class ShedGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum ShedStep
        {
            /// <summary>출렁이기</summary>
            Wobble,

            /// <summary>떨어뜨린 다음 작아지기</summary>
            Shrink,
        }

        /// <summary>떨어져 나오는 몬스터 프리팹 (인스펙터에서만 연결)</summary>
        [SerializeField] EnemyController _piecePrefab;

        /// <summary>떨어져 나오는 몬스터 데이터 (인스펙터에서만 연결)</summary>
        [SerializeField] MonsterSO _pieceMonster;

        /// <summary>떨어져 나오는 횟수. 체력을 이보다 하나 많은 칸으로 고르게 나눔 (3이면 체력이 3/4, 1/2, 1/4이 될 때)</summary>
        [SerializeField, Min(1)] int _times = 3;

        /// <summary>한 번에 떨어져 나오는 수</summary>
        [SerializeField, Min(1)] int _count = 3;

        /// <summary>출렁이는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _wobbleSeconds = 0.6f;

        /// <summary>작아지는 시간 (초)</summary>
        [SerializeField, Min(0.1f)] float _shrinkSeconds = 0.5f;

        /// <summary>떨어져 나온 것이 놓이는 거리 (m, 이 몸 반지름 밖)</summary>
        [SerializeField, Min(0f)] float _apart = 1.2f;

        /// <summary>한 번마다 작아지는 정도 (처음 크기 대비)</summary>
        [SerializeField, Range(0f, 1f)] float _shrink = 0.15f;

        /// <summary>한 번마다 빨라지는 정도 (처음 속도 대비)</summary>
        [SerializeField, Min(0f)] float _quicken = 0.2f;

        /// <summary>지금 단계</summary>
        ShedStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>체력이 지난 칸 수</summary>
        int _passed;

        /// <summary>벌써 떨어뜨린 횟수</summary>
        int _shed;

        #region Bind - 아직 안 떨어뜨린 처음 크기로 시작함
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _passed = 0;
            _shed = 0;
            Fit(0f);
        }
        #endregion

        #region Flow - 체력이 지난 칸을 세고, 지난 칸 위로는 체력을 못 되찾게 함
        /// <param name="dt">프레임 시간 (초)</param>
        public override void Flow(float dt)
        {
            while (_passed < _times && Body.Unit.Hp <= Body.Unit.MaxHp * Mark(_passed + 1)) _passed++;
            Body.Unit.HealCap = Mark(_passed);
        }
        #endregion

        #region Mark - 그 칸의 체력 (전체 대비, 0~1)
        /// <param name="index">몇 번째 칸인지 (0이면 전체)</param>
        float Mark(int index) => 1f - index / (_times + 1f);
        #endregion

        #region CanStart - 지난 칸 중 아직 안 떨어뜨린 것이 있는지
        public override bool CanStart() => _shed < _passed;
        #endregion

        #region Enter - 삼킨 사람을 놓고 출렁이기부터
        public override void Enter()
        {
            Body.LetGo();
            Begin(ShedStep.Wobble, EnemyPose.Wobble, _wobbleSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(ShedStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 제자리에서 출렁이다가 떨어뜨리고, 작아지면 끝 (상태 이상 공격 빠르기로 흐름)
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            if (_step == ShedStep.Wobble)
            {
                if (_left <= 0f) Shed();
                return true;
            }
            Fit(_shed - Mathf.Clamp01(_left / _shrinkSeconds));
            return _left > 0f;
        }
        #endregion

        #region Shed - 둘레에 고르게 떨어뜨림 (알아챈 사람은 둘 사이에 있게)
        void Shed()
        {
            _shed++;
            // 알아챈 사람 쪽 (없으면 앞), 거기서 반 칸 비킨 첫 자리의 각도
            Vector3 toward = Body.Noticed != null ? Body.Noticed.transform.position - Body.transform.position : Body.transform.forward;
            float start = GimmickCalculator.AngleOf(toward) + 180f / _count;
            for (int i = 0; i < _count; i++)
                Spawn(_piecePrefab, _pieceMonster, GimmickCalculator.OnRing(Body.transform.position, GimmickCalculator.RingSlot(start, i, _count), Body.Unit.Radius + _apart), Body.Pack);
            Begin(ShedStep.Shrink, EnemyPose.Stand, _shrinkSeconds);
        }
        #endregion

        #region Fit - 그만큼 떨어뜨린 다음의 크기와 빠르기로 맞춤
        /// <param name="times">떨어뜨린 횟수 (작아지는 중이면 소수)</param>
        void Fit(float times) => Body.Resize(1f - _shrink * times, 1f + _quicken * times);
        #endregion

        #region Exit - 작아지던 중에 쓰러졌으면 마저 작아짐
        public override void Exit() => Fit(_shed);
        #endregion
    }
}
