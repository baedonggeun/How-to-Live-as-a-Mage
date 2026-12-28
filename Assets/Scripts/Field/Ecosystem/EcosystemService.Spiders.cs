using System;
using System.Collections.Generic;

namespace Mage
{
    // 거미: 거미줄을 치고 걸린 것을 먹음. 일곱이 되면 새끼 셋이 빈 거미굴로 갈라짐
    public sealed partial class EcosystemService
    {
        /// <summary>거미굴 하나의 수</summary>
        const int DenCap = 7;

        /// <summary>한 마리가 하루에 먹는 양</summary>
        const double SpiderNeed = .042;

        /// <summary>거미줄이 닿는 거리</summary>
        const double WebReach = 115;

        /// <summary>새끼가 다 자라는 날</summary>
        const int SpiderDays = 8;

        /// <summary>꽉 찬 굴에서 새끼가 갈라지는 날</summary>
        const int SpiderLeaveDays = 15;

        /// <summary>빈 거미굴에 새로 드는 수</summary>
        const int SpiderSettlers = 3;

        /// <summary>거미의 먹이</summary>
        static readonly (HerdKind, double)[] SpiderDiet = { (HerdKind.Rabbit, 1), (HerdKind.Goblin, .3), (HerdKind.Deer, .25), (HerdKind.Boar, .15) };

        #region GrowSpiders - 거미의 하루: 비가 오면 거미줄이 끊기고, 셋마다 한 번씩 더 걸리고, 쌓아 둔 먹이로 늘거나 줆
        void GrowSpiders()
        {
            foreach (HabitatEntry den in _data.Of(HerdKind.Spider))
            {
                if (_data.Rain) den.Web = Math.Max(den.Count > 0 ? .4 : 0, den.Web - .4);
                if (den.Count == 0)
                {
                    den.Web = Math.Max(0, den.Web - .1);
                    continue;
                }
                den.Web = Math.Min(1, den.Web + .15);
                den.Food -= SpiderNeed * den.Count;
                for (int i = 0; i < 1 + den.Count / 3; i++) Trap(den);
                den.Food = Math.Min(1.5, den.Food);
                if (den.Food > .3) RaiseSpiders(den);
                else if (den.Food < -.1)
                {
                    if (den.Count > SpiderSettlers || Total(HerdKind.Spider) > SpiderSettlers) den.Count--;
                    den.Food = .15;
                }
            }
        }
        #endregion

        #region Trap - 거미줄에 하나가 걸리는지 봄 (줄이 성하고 둘레에 먹이가 많을수록)
        /// <param name="den">거미굴</param>
        void Trap(HabitatEntry den)
        {
            // 걸릴 수 있는 곳
            List<PreyEntry> found = FindPrey(den, WebReach, SpiderDiet);
            double have = Weigh(found);
            if (Next() >= .58 * den.Web * have / (have + 3)) return;
            PreyEntry prey = Draw(found, have);
            prey.Site.Count--;
            den.Food += Math.Min(.5, Meat(prey.Kind));
            LeaveCarcass(den, .05, false);
        }
        #endregion

        #region RaiseSpiders - 먹이가 넉넉한 날: 여드레면 새끼가 하나 자라고, 꽉 찼으면 보름마다 셋이 빈 거미굴로 감
        /// <param name="den">거미굴</param>
        void RaiseSpiders(HabitatEntry den)
        {
            den.Growth++;
            if (den.Count < DenCap)
            {
                if (den.Growth < SpiderDays) return;
                den.Count++;
                den.Growth = 0;
                den.Food -= .2;
                return;
            }
            if (den.Growth < SpiderLeaveDays) return;
            den.Growth = 0;
            den.Food -= .3;
            SettleSpiders(FindEmpty(HerdKind.Spider, den), SpiderSettlers);
        }
        #endregion

        #region SettleSpiders - 거미굴에 새 무리가 들어 거미줄을 새로 침
        /// <param name="den">거미굴 (없으면 null)</param>
        /// <param name="count">그 굴에 살게 되는 수</param>
        static void SettleSpiders(HabitatEntry den, int count)
        {
            if (den == null) return;
            den.Count = count;
            den.Growth = 0;
            den.Web = .2;
            den.Food = .3;
        }
        #endregion
    }
}
