#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    // 숲 몬스터 불러내기: 아울베어는 멀리서 (밤에 횃불을 든 모험가를 보고 찾아오게)
    public sealed partial class TestGroundService
    {
        /// <summary>아울베어를 불러내는 거리 (m, 마법사 앞). 알아채는 거리 밖이라, 밤에 켜진 횃불이 없으면 안 옴</summary>
        const float OwlbearDistance = 32f;

        /// <summary>아울베어</summary>
        static readonly (string name, string prefab, string data) Owlbear = ("아울베어", "Owlbear", "Owlbear");

        #region DebugSpawnOwlbear - 아울베어 한 마리를 마법사 앞 32m에
        [DebugControl("몬스터", "아울베어 불러내기")]
        string DebugSpawnOwlbear()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            Spawn(Owlbear, Ahead(OwlbearDistance), _nextPack++, 0f);
            return string.Format(CultureInfo.InvariantCulture, "아울베어를 앞 {0:F0}m에. 밤에 모험가가 횃불을 들고 있으면 찾아와 포효로 끄고 덤빔. 불 주문이 가까이 떨어지면 눈이 부셔 멈칫함", OwlbearDistance);
        }
        #endregion
    }
}
#endif
