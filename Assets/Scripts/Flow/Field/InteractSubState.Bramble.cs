namespace Mage
{
    // 가시덤불: 앞에서 F를 누르면 모험가 하나가 와서 뚫게 함
    public sealed partial class InteractSubState
    {
        /// <summary>숲을 막은 가시덤불 지점 id</summary>
        const string BrambleId = "bramble";

        /// <summary>토스트: 덤불을 벨 수 있는 모험가가 없음</summary>
        const string BrambleNoOneKey = "field.bramble_no_one";

        #region CutBramble - 켜진 횃불을 든 가장 가까운 모험가가 와서 태우게 함. 횃불이 없으면 가장 가까운 모험가가 칼로 벰 (아무도 없으면 토스트)
        /// <param name="bramble">뚫을 가시덤불</param>
        void CutBramble(BrambleController bramble)
        {
            // 시킬 모험가
            MercenaryController merc = Closest(bramble.transform.position, HasTorch);
            if (merc == null) merc = Closest(bramble.transform.position, HasHands);
            if (merc != null) merc.CutBramble(bramble);
            else UIManager.Instance.ShowToast(Table, BrambleNoOneKey);
        }
        #endregion

        #region HasHands - 그 모험가가 칼로 벨 수 있는지
        /// <param name="merc">모험가</param>
        static bool HasHands(MercenaryController merc) => merc.CanCut;
        #endregion
    }
}
