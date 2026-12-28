#if UNITY_EDITOR
using System.Globalization;

namespace Mage
{
    /// <summary>용병 파티 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 모험가를 가까운 거미굴에 묶기 (숲 상태가 씀)</summary>
    public sealed partial class FieldPartyService
    {
        #region DebugTieOne - 안 잡힌 모험가 하나를 마법사에게서 가장 가까운 거미굴에 묶음 (구하기, 두고 전초기지에 다녀오기를 볼 때)
        [DebugControl("거미굴", "모험가 하나를 가까운 굴에 묶기")]
        public string DebugTieOne()
        {
            // 묶을 용병과 굴
            MercenaryController merc = _mercs.Find(merc => merc != null && merc.Unit.IsAlive && !merc.Unit.IsHeld);
            DenView den = _field.NearestDen(_leader.position);
            if (merc == null || den == null) return "묶을 모험가나 거미굴이 없음";
            TieUp(merc, den.Ties[0].position);
            return string.Format(CultureInfo.InvariantCulture, "{0}을(를) 거미굴 {1}에 묶음. 1분에 체력 10%씩 잃음", merc.Entry.Name.GetLocalizedString(), den.transform.position.ToString("F0"));
        }
        #endregion
    }
}
#endif
