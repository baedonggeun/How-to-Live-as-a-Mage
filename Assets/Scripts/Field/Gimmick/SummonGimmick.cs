using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '부하 부르기' (고블린 족장): 싸우다가 체력이 정한 만큼 줄면 한 번, 제자리에서 크게 외치고 등 뒤에서 부하가 나와 바로 덤빔. 외치는 동안 쓰러지면 아무도 안 나옴. 부하는 저희끼리 새 무리라서, 족장의 무리가 많이 쓰러졌어도 안 달아남</summary>
    public sealed partial class SummonGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum SummonStep
        {
            /// <summary>크게 외치기</summary>
            Shout,

            /// <summary>부하가 나오기</summary>
            Arrive,
        }

        /// <summary>등 뒤에서 나란히 나오는 부하 사이의 각도 (도)</summary>
        const float ApartAngle = 50f;

        /// <summary>부하 프리팹 (인스펙터에서만 연결)</summary>
        [SerializeField] EnemyController _followerPrefab;

        /// <summary>부하 데이터 (인스펙터에서만 연결)</summary>
        [SerializeField] MonsterSO _followerMonster;

        /// <summary>부하 수</summary>
        [SerializeField, Min(1)] int _count = 3;

        /// <summary>체력이 이만큼 남으면 부름 (전체 대비, 0~1)</summary>
        [SerializeField, Range(0f, 1f)] float _hpRatio = 0.5f;

        /// <summary>외치는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _windSeconds = 1f;

        /// <summary>부하가 나온 뒤 숨을 고르는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 1f;

        /// <summary>부하가 나오는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _distance = 4f;

        /// <summary>지금 단계</summary>
        SummonStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>벌써 불렀는지</summary>
        bool _called;

        #region Bind - 아직 안 부른 몸으로 시작함
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _called = false;
        }
        #endregion

        #region CanStart - 싸우는 중이고, 체력이 그만큼 줄었고, 아직 안 불렀는지
        public override bool CanStart() => !_called && Body.Noticed != null && Body.Unit.Hp <= Body.Unit.MaxHp * _hpRatio;
        #endregion

        #region Enter - 크게 외치기부터
        public override void Enter() => Begin(SummonStep.Shout, EnemyPose.Roar, _windSeconds);
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(SummonStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 제자리에서 다 외치면 부하가 나오고 숨을 고름 (상태 이상 공격 빠르기로 흐름). 외치다가 알아챈 사람이 없어지면 끝 (안 부른 것으로 침)
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            if (_step == SummonStep.Arrive) return _left > 0f;
            if (Body.Noticed == null) return false;
            if (_left <= 0f) Call();
            return true;
        }
        #endregion

        #region Call - 등 뒤에 부하를 나란히 놓음. 놓인 부하는 바로 덤빔
        void Call()
        {
            _called = true;
            // 등 뒤의 각도, 부하의 무리 번호
            float back = GimmickCalculator.AngleOf(-Body.transform.forward);
            int pack = Field.NewPack();
            for (int i = 0; i < _count; i++)
                Spawn(_followerPrefab, _followerMonster, GimmickCalculator.OnRing(Body.transform.position, back + (i - (_count - 1) * 0.5f) * ApartAngle, _distance), pack);
            Begin(SummonStep.Arrive, EnemyPose.Spent, _recoverSeconds);
        }
        #endregion
    }
}
