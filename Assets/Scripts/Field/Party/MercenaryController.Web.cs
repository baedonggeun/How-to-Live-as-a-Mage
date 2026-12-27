using UnityEngine;

namespace Mage
{
    // 거미줄: 감겼으면 둘레에 적이 없을 때만 스스로 풂, 싸울 적이 없으면 감긴 사람에게 가서 풀어 줌, 시킨 거미줄은 횃불로 태움
    public sealed partial class MercenaryController
    {
        /// <summary>감긴 사람을 풀어 줄 때 서는 거리와 풀기 시작하는 거리 (m)</summary>
        const float HelpGap = 1.2f;
        const float HelpReach = 1.6f;

        /// <summary>거미줄을 태울 때 가장자리에서 떨어져 서는 거리와 태우기 시작하는 거리 (m, 건드리지 않게)</summary>
        const float BurnGap = 0.7f;
        const float BurnReach = 1f;

        /// <summary>거미줄을 태우는 시간 (초, 임시)</summary>
        const float BurnSeconds = 1f;

        /// <summary>태우라고 시킨 거미줄 (없으면 null)</summary>
        WebController _web;

        /// <summary>태우는 남은 시간 (초)</summary>
        float _burnLeft;

        /// <summary>켜진 횃불을 들고 있고 움직일 수 있는지 (거미줄을 태울 수 있음)</summary>
        public bool CanBurn => !_dead && !_unit.IsHeld && Torch != null && Torch.IsLit;

        #region BurnWeb - 이 거미줄을 가서 태우게 함
        /// <param name="web">태울 거미줄</param>
        public void BurnWeb(WebController web)
        {
            _web = web;
            _burnLeft = BurnSeconds;
        }
        #endregion

        #region UpdateWebbed - 거미줄에 감긴 채 혼자 남았으면, 둘레에 적이 없을 때만 스스로 풂 (있으면 가만히 버팀)
        void UpdateWebbed()
        {
            if (_unit.IsWebbed && _unit.Holder == null) _unit.Cocoon.Struggle(!_service.HasEnemyNear(transform.position));
        }
        #endregion

        #region BurnWebs - 시킨 거미줄 가장자리로 가서 횃불로 태움. 그러는 중이면 true (횃불이 꺼졌거나 벌써 탔으면 그만둠)
        /// <param name="dt">프레임 시간 (초)</param>
        bool BurnWebs(float dt)
        {
            if (_web == null) return false;
            if (!CanBurn || !_web.IsWoven)
            {
                _web = null;
                return false;
            }
            _settled = false;
            // 거미줄에서 가장 가까운 곳
            Vector3 edge = _web.ClosestPoint(transform.position);
            if (FieldService.Distance(transform.position, edge) > _web.Radius + BurnReach)
            {
                MoveTo(Beside(edge, _web.Radius + BurnGap), _walkSpeed);
                return true;
            }
            Halt();
            _burnLeft -= dt;
            if (_burnLeft > 0f) return true;
            _web.Burn();
            _web = null;
            return true;
        }
        #endregion

        #region FreeWebbed - 마법사 둘레 22m 안에 감긴 채 남은 사람이 있으면 다가가 풀어 줌. 그러는 중이면 true
        bool FreeWebbed()
        {
            // 감긴 사람
            FieldUnitController person = _service.NearestWebbed(_leader.position, LeaderGuardRange);
            if (person == null) return false;
            _settled = false;
            if (FieldService.Distance(transform.position, person.transform.position) > HelpReach)
            {
                if (!JumpAfter(person.transform.position)) MoveTo(Beside(person.transform.position, HelpGap), _walkSpeed * CatchUpScale);
                return true;
            }
            Halt();
            person.Cocoon.Help(_unit);
            return true;
        }
        #endregion

        #region Beside - 그 자리에서 이 용병 쪽으로 그만큼 떨어진 자리 (다가가서 설 곳)
        /// <param name="center">다가갈 자리</param>
        /// <param name="gap">떨어질 거리 (m)</param>
        Vector3 Beside(Vector3 center, float gap) => center + Vector3.ProjectOnPlane(transform.position - center, Vector3.up).normalized * gap;
        #endregion
    }
}
