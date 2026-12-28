using UnityEngine;

namespace Mage
{
    // 거미굴에 묶인 용병: 현장을 나갈 때 적어 두고, 다음에 들어오면 그 자리에 그 체력으로 다시 묶음 (전초기지에서는 시간이 안 흐름)
    public sealed partial class FieldPartyService
    {
        #region KeepTied - 거미줄에 감긴 용병을 적어 둠 (나갈 때). 굴 밖에서 감겨 있었으면 가장 가까운 굴에 묶인 것으로 침. 섬의 굴이 아니면(시험용 평지) 안 적음
        public void KeepTied()
        {
            foreach (MercenaryController merc in _mercs)
            {
                if (merc == null || !merc.Unit.IsWebbed) continue;
                // 지금 자리, 가장 가까운 굴
                Vector3 at = merc.transform.position;
                DenView den = _field.NearestDen(at);
                if (den == null || den.Point == null) continue;
                if (!den.Contains(at)) at = den.Ties[_data.Tied.Count % den.Ties.Count].position;
                _data.Tied.Add(new TiedEntry(merc.Entry, at, merc.Unit.HpRatio));
            }
        }
        #endregion

        #region RestoreTied - 묶인 채 두고 온 용병을 그 자리에 그 체력으로 다시 묶음 (들어올 때, 모두의 남은 체력을 맞춘 다음에 부름)
        public void RestoreTied()
        {
            foreach (TiedEntry tied in _data.Tied)
            {
                // 그 용병
                MercenaryController merc = _mercs.Find(merc => merc.Entry == tied.Member);
                TieUp(merc, tied.Position);
                merc.Unit.SetHpRatio(tied.HpRatio);
            }
            _data.Tied.Clear();
        }
        #endregion

        #region HasTied - 그 굴에 거미줄로 묶인 용병이 있는지
        /// <param name="den">거미굴</param>
        public bool HasTied(DenView den)
        {
            foreach (MercenaryController merc in _mercs)
                if (merc != null && merc.Unit.IsWebbed && den.Contains(merc.transform.position)) return true;
            return false;
        }
        #endregion

        #region TieUp - 용병을 그 자리로 옮겨 거미줄로 묶음
        /// <param name="merc">묶을 용병</param>
        /// <param name="at">묶을 자리</param>
        void TieUp(MercenaryController merc, Vector3 at)
        {
            merc.WarpTo(at);
            merc.Unit.Wrap(_cocoon, _field);
            merc.Unit.Cocoon.Tie();
        }
        #endregion
    }
}
