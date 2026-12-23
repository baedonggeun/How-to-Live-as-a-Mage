#if UNITY_EDITOR
using UnityEngine;

namespace Mage
{
    /// <summary>땅 지도 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 자리의 땅 이름 (숲 상태의 '위치' 값 줄이 씀)</summary>
    public sealed partial class LandMapService
    {
        #region DebugNameAt - 자리의 땅 이름 (바다면 '바다')
        /// <param name="position">자리</param>
        public string DebugNameAt(Vector3 position)
        {
            // 땅 번호
            int land = LandAt(position);
            return land < _map.Names.Length ? _map.Names[land] : "바다";
        }
        #endregion
    }
}
#endif
