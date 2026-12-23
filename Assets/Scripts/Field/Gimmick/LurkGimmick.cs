using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '숨어 있기' (슬라임, 크리스탈 웜): 정한 자세로 그 자리에 숨어 있음. 땅 위에 사는 종은 파티를 알아챌 때까지만 숨음 (알아채는 거리를 짧게 두면 밟혀야 깨어남). 땅속에 사는 종은 알아챈 사람이 있어도 할 다른 기믹이 없으면 땅속에 있음. 늘 맨 아래에 붙임</summary>
    public sealed partial class LurkGimmick : EnemyGimmick
    {
        /// <summary>숨은 정도 (Inside면 땅속에 사는 종: 아무도 못 겨누고 못 맞힘)</summary>
        [SerializeField] FieldCover _cover = FieldCover.Unnoticed;

        /// <summary>숨은 자세</summary>
        [SerializeField] EnemyPose _pose = EnemyPose.Puddle;

        /// <summary>싸우지 않음 (전투 상황과 노리는 적에 안 셈)</summary>
        public override bool Fights => false;

        /// <summary>땅속에 숨는지</summary>
        bool Underground => _cover == FieldCover.Inside;

        #region CanStart - 땅속에 사는 종은 늘, 땅 위에 사는 종은 파티를 못 알아챘을 때
        public override bool CanStart() => Underground || Body.Noticed == null;
        #endregion

        #region Enter - 숨음. 땅속이면 길찾기 바닥도 떠나서 남의 길을 안 막음
        public override void Enter()
        {
            Body.SetCover(_cover);
            if (Underground) Body.Leave();
            Body.BeginStep(_pose);
        }
        #endregion

        #region Tick - 그대로 있음. 땅 위에 숨은 종이 파티를 알아챘으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            return CanStart();
        }
        #endregion

        #region Exit - 드러남. 땅속에 있던 몸은 그대로 땅속에 있음 (다음 기믹이 드러냄). 땅속에서 쓰러졌으면 시체가 드러남
        public override void Exit()
        {
            if (!Underground || !Body.Unit.IsAlive) Body.SetCover(FieldCover.Open);
        }
        #endregion
    }
}
