using System;
using System.Collections.Generic;
using System.Linq;

namespace Mage
{
    // 나는 종: 와이번(산양 절벽으로 둥지를 늘림), 하피(와이번을 피함), 박쥐(고블린이 든 동굴을 떠남)
    public sealed partial class EcosystemService
    {
        /// <summary>비 오는 날 못 나는 종이 배부른 만큼 (늘지도 굶지도 않음)</summary>
        const double RainyFed = .6;

        /// <summary>와이번이 굶으면 떠나기까지 버티는 날</summary>
        const int FlyerLeaveDays = 10;

        /// <summary>하피가 피하는 와이번 둥지와의 거리</summary>
        const double WyvernReach = 120;

        /// <summary>하피 둥지 하나의 수</summary>
        const int HarpyCap = 6;

        /// <summary>박쥐 자리 id의 앞 글 (뒤는 그 동굴의 id: 차원문이나 고블린 동굴)</summary>
        const string BatPrefix = "bat_";

        /// <summary>와이번의 먹이</summary>
        static readonly (HerdKind, double)[] WyvernDiet = { (HerdKind.Goat, 1.2), (HerdKind.Deer, 1), (HerdKind.Boar, .5), (HerdKind.Rabbit, .1) };

        /// <summary>하피의 먹이</summary>
        static readonly (HerdKind, double)[] HarpyDiet = { (HerdKind.Bat, 1), (HerdKind.Rabbit, .4) };

        #region IsNearWyvern - 와이번 둥지가 가까운지
        /// <param name="site">자리</param>
        bool IsNearWyvern(HabitatEntry site) => _data.Of(HerdKind.Wyvern).Exists(nest => nest.Count > 0 && Distance(nest, site) < WyvernReach);
        #endregion

        #region GrowWyverns - 와이번의 하루: 잘 먹으면 새끼가 다른 산에 둥지를 틀고, 굶으면 떠나고, 셋부터는 늙어 죽음
        void GrowWyverns()
        {
            foreach (HabitatEntry nest in _data.Of(HerdKind.Wyvern))
            {
                if (nest.Count == 0) continue;
                // 얼마나 배부른지
                double fed = _data.Rain ? RainyFed : Feed(nest, 230, WyvernDiet, nest.Count * .4, .25, .045);
                if (fed >= .7) nest.Growth++;
                if (fed >= .4) nest.Hunger = 0;
                else if (++nest.Hunger >= FlyerLeaveDays)
                {
                    nest.Count--;
                    nest.Hunger = 0;
                }
                if (nest.Count > 0 && nest.Growth >= 21)
                {
                    nest.Growth = 0;
                    // 새 둥지
                    HabitatEntry to = FindEmpty(HerdKind.Wyvern, nest);
                    if (to != null) Settle(to, 1);
                }
                if (Total(HerdKind.Wyvern) > 2 && Next() < nest.Count / 110.0) nest.Count--;
            }
        }
        #endregion

        #region GrowHarpies - 하피의 하루: 와이번이 가까이 오면 둥지를 옮기고, 박쥐와 시체를 먹고, 다섯부터는 둘이 갈라짐
        void GrowHarpies()
        {
            // 하피 둥지
            List<HabitatEntry> nests = _data.Of(HerdKind.Harpy);
            foreach (HabitatEntry nest in nests)
            {
                if (nest.Count == 0) continue;
                if (IsNearWyvern(nest))
                {
                    // 와이번이 없는 둥지 자리
                    HabitatEntry to = FindEmpty(HerdKind.Harpy, nest, site => !IsNearWyvern(site));
                    if (to != null)
                    {
                        Settle(to, nest.Count);
                        nest.Count = 0;
                        continue;
                    }
                }
                // 필요한 먹이와 시체로 채운 것
                double need = nest.Count * .1;
                double gathered = Scavenge(nest, 170, need * .8) + need * .2;
                Live(nest, _data.Rain ? RainyFed : Feed(nest, 150, HarpyDiet, need, gathered, .03), 6, 4, HarpyCap);
            }
            foreach (HabitatEntry nest in nests)
                if (nest.Count >= 5) Split(nest, 2, FindEmpty(HerdKind.Harpy, nest, site => !IsNearWyvern(site)));
        }
        #endregion

        #region FindRoosts - 박쥐가 사는 자리: 자리 id, 그 동굴의 id (수정 동굴 차원문이나 고블린 동굴)
        public IEnumerable<(string Id, string Cave)> FindRoosts()
        {
            foreach (HabitatEntry roost in _data.Of(HerdKind.Bat)) yield return (roost.Id, roost.Id.Substring(BatPrefix.Length));
        }
        #endregion

        #region BatsAt - 저녁에 그 동굴에서 나올 박쥐 (오늘 고블린이 든 동굴이면 없음)
        /// <param name="id">박쥐 자리 id</param>
        public int BatsAt(string id) => _byId.TryGetValue(id, out HabitatEntry roost) && IsRoost(_data.Of(HerdKind.Bat).IndexOf(roost)) ? roost.Count : 0;
        #endregion

        #region IsRoost - 박쥐가 살 수 있는 동굴인지 (첫 자리는 수정 동굴 차원문 안이라 늘. 나머지는 고블린이 없는 동굴)
        /// <param name="index">박쥐 자리의 차례</param>
        bool IsRoost(int index) => index == 0 || _data.Of(HerdKind.Goblin)[index - 1].Count == 0;
        #endregion

        #region GrowBats - 박쥐의 하루: 고블린이 든 동굴을 떠나고, 늘다가 넘치면 줄고, 많아지면 빈 동굴로 갈라짐
        void GrowBats()
        {
            // 박쥐 자리
            List<HabitatEntry> roosts = _data.Of(HerdKind.Bat);
            for (int i = 0; i < roosts.Count; i++)
            {
                HabitatEntry roost = roosts[i];
                if (roost.Count == 0) continue;
                if (!IsRoost(i))
                {
                    HabitatEntry to = Least(roosts.Where((_, index) => IsRoost(index)), _ => true, site => Distance(site, roost));
                    to.Count = Math.Min(34, to.Count + roost.Count);
                    roost.Count = 0;
                    continue;
                }
                // 한 동굴에 사는 수
                double cap = i > 0 ? 18 : 30;
                if (roost.Count < cap) roost.Count += RoundByLuck(roost.Count * .08 * (1 - roost.Count / cap));
                else roost.Count -= RoundByLuck((roost.Count - cap) * .3);
                if (roost.Count <= cap * .75 || Next() >= .05) continue;
                HabitatEntry empty = roosts.Where((site, index) => site.Count == 0 && IsRoost(index)).FirstOrDefault();
                if (empty == null) continue;
                roost.Count -= 8;
                empty.Count = 8;
            }
        }
        #endregion
    }
}
