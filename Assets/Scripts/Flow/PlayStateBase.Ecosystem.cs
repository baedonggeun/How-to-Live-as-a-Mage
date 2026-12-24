using System;
using Random = UnityEngine.Random;

namespace Mage
{
    // 생태계: 전초기지에서 지낸 날에도 섬은 살아 움직이니, 두 씬이 같은 판 데이터로 캡슐을 만들어 셈
    public abstract partial class PlayStateBase
    {
        /// <summary>생태계 캡슐 (섬의 사는 자리마다 몇 마리인지. 자식 상태가 OnSceneReady에서 OpenEcosystem으로 만들고, 하루가 지날 때마다 셈)</summary>
        protected EcosystemService _ecosystem;

        #region OpenEcosystem - 생태계 캡슐을 만들고 오늘까지 셈 (새 게임이면 첫날 사는 자리와 차원문이 열린 자리를 뽑음). 자식 상태가 OnSceneReady에서 부름
        /// <param name="isWanted">받은 의뢰가 잡으라는 자리인지 묻는 함수 (그런 무리는 저절로 줄지 않음)</param>
        protected void OpenEcosystem(Func<string, bool> isWanted)
        {
            // 이번 판 데이터
            RunEntry run = Game.Run;
            _ecosystem = new EcosystemService(run.Ecosystem, DataManager.Instance.Ecosystem, unchecked((uint)Random.Range(int.MinValue, int.MaxValue))) { IsWanted = isWanted };
            _ecosystem.CountTo(run.Clock.Day);
        }
        #endregion
    }
}
