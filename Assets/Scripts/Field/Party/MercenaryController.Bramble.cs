using UnityEngine;

namespace Mage
{
    // 가시덤불: 싸우던 중이라도 뚫으라고 시킨 덤불로 가서 횃불로 태우거나(켜진 횃불을 들었을 때) 칼로 벰 (덤불은 숲과 싸우는 동안에만 있음)
    public sealed partial class MercenaryController
    {
        /// <summary>덤불을 뚫을 때 가장자리에서 떨어져 서는 거리와 뚫기 시작하는 거리 (m)</summary>
        const float CutGap = 0.7f;
        const float CutReach = 1.2f;

        /// <summary>멀쩡한 덤불을 칼로 베어 뚫는 시간 (초, 임시)</summary>
        const float CutSeconds = 6f;

        /// <summary>뚫으라고 시킨 덤불 (없으면 null)</summary>
        BrambleController _bramble;

        /// <summary>덤불을 벨 수 있는지 (살아 있고 몬스터에게 안 잡혔는지)</summary>
        public bool CanCut => !_dead && !_unit.IsHeld;

        #region CutBramble - 이 가시덤불을 가서 뚫게 함
        /// <param name="bramble">뚫을 가시덤불</param>
        public void CutBramble(BrambleController bramble) => _bramble = bramble;
        #endregion

        #region CutBrambles - 시킨 가시덤불 가장자리로 가서 뚫음 (횃불로 태우면 1초, 칼로 베면 6초). 그러는 중이면 true (벌써 뚫렸으면 그만둠)
        /// <param name="dt">프레임 시간 (초)</param>
        bool CutBrambles(float dt)
        {
            if (_bramble == null) return false;
            if (!_bramble.IsUp)
            {
                _bramble = null;
                return false;
            }
            _settled = false;
            // 덤불에서 가장 가까운 곳
            Vector3 edge = _bramble.ClosestPoint(transform.position);
            if (FieldService.Distance(transform.position, edge) > CutReach)
            {
                MoveTo(Beside(edge, CutGap), _walkSpeed);
                return true;
            }
            Halt();
            _bramble.Wear(dt / (CanBurn ? BurnSeconds : CutSeconds));
            return true;
        }
        #endregion
    }
}
