#if UNITY_EDITOR
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>거미굴 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 굴마다 거미 수와 거미줄 값 줄, 거미줄 바로 다시 치기, 차례로 가 볼 굴 (숲 상태가 씀)</summary>
    public sealed partial class DenService
    {
        /// <summary>마지막으로 가 본 굴 번호</summary>
        int _debugNext = -1;

        #region DebugStatus - 굴마다 자리 id, 사는 거미 수, 쳐진 거미줄 / 모두 (친 만큼)
        [DebugControl("거미굴", "거미와 거미줄")]
        string DebugStatus => string.Join(" · ", _dens.Select(den => string.Format(CultureInfo.InvariantCulture, "{0} 거미 {1}, 거미줄 {2}/{3} ({4:P0})",
            den.Point.Id, _look(den.Point.Id).Count, den.Webs.Count(web => web.IsWoven), den.Webs.Count, _look(den.Point.Id).Web)));
        #endregion

        #region DebugWeave - 탄 것까지 지금 친 만큼 바로 다시 침 (눈앞에 있는 것도)
        [DebugControl("거미굴", "거미줄 다시 치기")]
        string DebugWeave()
        {
            _burnt.Clear();
            foreach (DenView den in _dens) Show(den);
            return DebugStatus;
        }
        #endregion

        #region DebugNext - 누를 때마다 다음 굴 (없으면 null)
        public DenView DebugNext()
        {
            if (_dens.Count == 0) return null;
            _debugNext = (_debugNext + 1) % _dens.Count;
            return _dens[_debugNext];
        }
        #endregion
    }
}
#endif
