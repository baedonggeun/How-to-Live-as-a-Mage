namespace Mage
{
    // 드라이어드 숲: 드라이어드가 깨어나고 늙은 나무를 깨워 트렌트로 만들고, 가까운 오크가 나무를 베러 옴 (지금은 수만 셈)
    public sealed partial class EcosystemService
    {
        /// <summary>드라이어드가 가장 많이 사는 수</summary>
        const int DryadCap = 6;

        #region GrowGrove - 드라이어드 숲의 하루
        void GrowGrove()
        {
            // 드라이어드와 트렌트
            HabitatEntry dryads = _data.Of(HerdKind.Dryad)[0];
            HabitatEntry treants = _data.Of(HerdKind.Treant)[0];
            if (dryads.Count == 0)
            {
                // 다 사라지면 어린 나무에서 다시 하나가 깨어남
                if (++dryads.Rest < (treants.Count > 0 ? 10 : 14)) return;
                dryads.Count = 1;
                dryads.Rest = 0;
                dryads.Growth = 0;
                return;
            }
            if (dryads.Count < DryadCap && ++dryads.Growth >= 25)
            {
                dryads.Count++;
                dryads.Growth = 0;
            }
            if (dryads.Count >= 2 && treants.Count < dryads.Count - 1 && ++treants.Growth >= 30)
            {
                treants.Count++;
                treants.Growth = 0;
            }
            // 나무를 베러 오는 야영지
            HabitatEntry camp = _data.Of(HerdKind.Orc).Find(site => site.Count >= 6 && Distance(site, dryads) < 140);
            if (camp == null || Next() >= .08) return;
            if (treants.Count > 0)
            {
                camp.Count -= 2;
                if (treants.Count > 1 && Next() < .3)
                {
                    treants.Count--;
                    treants.Growth = 0;
                }
            }
            if (dryads.Count <= 2 || Next() >= (treants.Count > 0 ? .25 : 1)) return;
            dryads.Count--;
            dryads.Growth = 0;
        }
        #endregion
    }
}
