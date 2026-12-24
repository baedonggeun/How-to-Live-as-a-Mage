using System;
using UnityEngine;

namespace Mage
{
    // 거미줄: 내 몸에 감긴 거미줄 스스로 풀기, 감긴 모험가 풀어 주기, 거미줄 앞에서 횃불 든 모험가에게 태우게 하기
    public sealed partial class InteractSubState
    {
        /// <summary>몸에 감긴 거미줄 지점 id</summary>
        const string CocoonId = "cocoon";

        /// <summary>거미굴 안팎에 친 거미줄 지점 id</summary>
        const string WebId = "web";

        /// <summary>토스트: 켜진 횃불을 든 모험가가 없음</summary>
        const string WebNoTorchKey = "field.web_no_torch";

        #region ListenWeb - 마법사와 용병 몸에 감긴 거미줄 알림 구독
        void ListenWeb()
        {
            _body.WebChanged += OnWebChanged;
            foreach (MercenaryController merc in _party.Mercenaries) merc.Unit.WebChanged += OnWebChanged;
        }
        #endregion

        #region UnbindWeb - 거미줄 알림 구독 해제 (씬이 내려갔으면 무시)
        void UnbindWeb()
        {
            if (_body != null) _body.WebChanged -= OnWebChanged;
            foreach (MercenaryController merc in _party.Mercenaries)
                if (merc != null) merc.Unit.WebChanged -= OnWebChanged;
        }
        #endregion

        #region OnWebChanged - 감기거나 풀리거나 남은 초가 바뀜 (몸 알림): 내 몸이면 어디를 보든 그 거미줄이 지점이 되고, 안내 글을 다시 보임
        /// <param name="unit">감긴 몸</param>
        void OnWebChanged(FieldUnitController unit)
        {
            if (_detector == null) return;
            if (unit == _body) _detector.Forced = unit.IsWebbed ? unit.Cocoon.Point : null;
            _detector.Refresh();
        }
        #endregion

        #region Unravel - 내 거미줄이면 스스로 풀기 시작하거나 그만두고, 다른 사람 것이면 풀어 주기 시작함
        /// <param name="cocoon">몸에 감긴 거미줄</param>
        void Unravel(CocoonController cocoon)
        {
            if (cocoon == _body.Cocoon) cocoon.Struggle(!cocoon.IsStruggling);
            else cocoon.Help(_body);
        }
        #endregion

        #region BurnWeb - 켜진 횃불을 든 가장 가까운 모험가가 와서 태우게 함 (없으면 토스트)
        /// <param name="web">태울 거미줄</param>
        void BurnWeb(WebController web)
        {
            // 시킬 모험가
            MercenaryController merc = Closest(web.transform.position, HasTorch);
            if (merc != null) merc.BurnWeb(web);
            else UIManager.Instance.ShowToast(Table, WebNoTorchKey);
        }
        #endregion

        #region HasTorch - 그 모험가가 켜진 횃불을 들고 움직일 수 있는지
        /// <param name="merc">모험가</param>
        static bool HasTorch(MercenaryController merc) => merc.CanBurn;
        #endregion

        #region Closest - 그 일을 할 수 있는 모험가 중 그 자리에서 가장 가까운 사람 (없으면 null)
        /// <param name="point">일할 자리</param>
        /// <param name="can">할 수 있는지 묻는 함수</param>
        MercenaryController Closest(Vector3 point, Func<MercenaryController, bool> can)
        {
            // 찾은 모험가와 거리
            MercenaryController best = null;
            float bestDistance = float.MaxValue;
            foreach (MercenaryController merc in _party.Mercenaries)
            {
                if (merc == null || !can(merc)) continue;
                float distance = FieldService.Distance(merc.transform.position, point);
                if (distance >= bestDistance) continue;
                best = merc;
                bestDistance = distance;
            }
            return best;
        }
        #endregion
    }
}
