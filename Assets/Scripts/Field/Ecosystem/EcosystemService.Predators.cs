using System;
using System.Collections.Generic;

namespace Mage
{
    // 사냥하는 동물: 늑대, 아울베어, 표범
    public sealed partial class EcosystemService
    {
        /// <summary>늑대 무리 하나의 수</summary>
        const int WolfCap = 7;

        /// <summary>아울베어와 표범의 새끼가 다 자라는 날</summary>
        const int CubDays = 40;

        /// <summary>아울베어와 표범이 굶으면 떠나기까지 버티는 날</summary>
        const int LeaveDays = 8;

        /// <summary>늑대의 먹이</summary>
        static readonly (HerdKind, double)[] WolfDiet = { (HerdKind.Deer, 1.25), (HerdKind.Rabbit, .6), (HerdKind.Goat, .6), (HerdKind.Boar, .4), (HerdKind.Beaver, .5) };

        /// <summary>아울베어의 먹이</summary>
        static readonly (HerdKind, double)[] OwlbearDiet = { (HerdKind.Deer, 1), (HerdKind.Boar, .9), (HerdKind.Goat, .7), (HerdKind.Goblin, .8), (HerdKind.Beaver, .5), (HerdKind.Rabbit, .3) };

        /// <summary>표범의 먹이</summary>
        static readonly (HerdKind, double)[] LeopardDiet = { (HerdKind.Goat, 1), (HerdKind.Deer, 1), (HerdKind.Beaver, .5), (HerdKind.Rabbit, .3), (HerdKind.Boar, .2) };

        #region HuntWolves - 늑대의 하루: 내려와 있던 무리는 빈 영역으로 돌아가고, 사냥하고, 커진 무리는 젊은 둘이 갈라짐
        void HuntWolves()
        {
            // 늑대 무리
            List<HabitatEntry> wolves = _data.Of(HerdKind.Wolf);
            // 굶어서 내려와 있던 무리
            HabitatEntry low = wolves.Find(site => site.Site.Has(HabitatTraits.Low));
            if (low.Count > 0 && Next() < .2)
            {
                HabitatEntry home = FindEmpty(HerdKind.Wolf, low);
                if (home != null)
                {
                    Settle(home, low.Count);
                    low.Count = 0;
                }
            }
            foreach (HabitatEntry pack in wolves)
                if (pack.Count > 0) Live(pack, Feed(pack, 130, WolfDiet, pack.Count * .33, .2, .085), 4, 4, WolfCap);
            foreach (HabitatEntry pack in wolves)
                if (pack.Count >= 6 || (pack.Count == 5 && Next() < .2)) Split(pack, 2, FindEmpty(HerdKind.Wolf, pack));
        }
        #endregion

        #region Split - 무리에서 몇 마리가 갈라져 빈자리에 자리 잡음 (빈자리가 없으면 그대로)
        /// <param name="from">갈라지는 무리</param>
        /// <param name="count">몇 마리</param>
        /// <param name="to">빈자리 (없으면 null)</param>
        static void Split(HabitatEntry from, int count, HabitatEntry to)
        {
            if (to == null) return;
            from.Count -= count;
            Settle(to, count);
        }
        #endregion

        #region GrowOwlbears - 아울베어의 하루: 잘 먹으면 새끼가 자라 빈 굴로 가고, 여드레 굶으면 떠나고, 셋부터는 늙어 죽음
        void GrowOwlbears()
        {
            // 아울베어 굴
            List<HabitatEntry> dens = _data.Of(HerdKind.Owlbear);
            foreach (HabitatEntry den in dens)
            {
                if (den.Count == 0) continue;
                // 필요한 먹이와 얼마나 배부른지 (시체를 먼저 찾아 먹음)
                double need = den.Count * .4;
                double fed = Feed(den, 148, OwlbearDiet, need, Math.Min(need * .6, Scavenge(den, 200, need * .4) + .1), .07);
                if (fed >= .85) den.Growth++;
                if (fed >= .5) den.Hunger = 0;
                else if (++den.Hunger >= LeaveDays)
                {
                    den.Count--;
                    den.Hunger = 0;
                }
                if (den.Count > 0 && den.Growth >= CubDays)
                {
                    // 다 자란 새끼가 갈 굴 (혼자면 그 굴에, 둘이면 빈 굴이나 혼자 사는 굴에)
                    HabitatEntry to = den.Count < 2 ? den : FindEmpty(HerdKind.Owlbear, den) ?? dens.Find(other => other.Count == 1);
                    if (to != null)
                    {
                        to.Count++;
                        if (to != den) to.Growth = 0;
                    }
                    den.Growth = 0;
                }
                if (den.Count > 0 && Total(HerdKind.Owlbear) > 2 && Next() < den.Count / 100.0) den.Count--;
            }
        }
        #endregion

        #region GrowLeopards - 표범의 하루: 잘 먹으면 새끼가 자라 빈 굴로 가고, 여드레 굶으면 굴을 떠나고, 둘부터는 늙어 죽음
        void GrowLeopards()
        {
            foreach (HabitatEntry den in _data.Of(HerdKind.Leopard))
            {
                if (den.Count == 0) continue;
                // 얼마나 배부른지
                double fed = Feed(den, 150, LeopardDiet, den.Count * .35, .2, .07);
                if (fed >= .85) den.Growth++;
                if (fed >= .5) den.Hunger = 0;
                else if (++den.Hunger >= LeaveDays)
                {
                    den.Count = 0;
                    den.Hunger = 0;
                    continue;
                }
                if (den.Growth >= CubDays)
                {
                    // 새끼가 갈 빈 굴
                    HabitatEntry to = FindEmpty(HerdKind.Leopard, den);
                    if (to != null) Settle(to, 1);
                    den.Growth = 0;
                }
                if (Total(HerdKind.Leopard) <= 1 || Next() >= 1 / 100.0) continue;
                den.Count = 0;
                den.Growth = 0;
            }
        }
        #endregion
    }
}
