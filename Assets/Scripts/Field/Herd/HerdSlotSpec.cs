namespace Mage
{
    /// <summary>무리에서 놓을 몬스터 하나: 무엇인지와 몇째 조인지</summary>
    public readonly struct HerdSlotSpec
    {
        /// <summary>무엇으로 나오는지</summary>
        public HerdRoleEntry Role { get; }

        /// <summary>몇째 조인지 (0부터. 우두머리가 있으면 0이 우두머리의 조)</summary>
        public int Pack { get; }

        #region HerdSlotSpec - 무엇인지와 조를 받음
        /// <param name="role">무엇으로 나오는지</param>
        /// <param name="pack">몇째 조인지</param>
        public HerdSlotSpec(HerdRoleEntry role, int pack)
        {
            Role = role;
            Pack = pack;
        }
        #endregion
    }
}
