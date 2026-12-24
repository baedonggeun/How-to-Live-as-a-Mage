using System;
using System.Collections.Generic;
using System.Linq;

namespace Mage
{
    // 슬라임: 큰 늪에서 흩어져 살다가 스물이 넘으면 퀸의 늪에 모이고, 스물넷이면 퀸이 태어남. 이끼가 바닥나거나 퀸이 쓰러지면 흩어짐
    public sealed partial class EcosystemService
    {
        /// <summary>흩어진 슬라임이 이만큼이면 퀸의 늪에 모이기 시작</summary>
        const int GatherCount = 20;

        /// <summary>처음 모이는 수</summary>
        const int GatherFirst = 10;

        /// <summary>퀸이 태어나는 수</summary>
        const int QueenCount = 24;

        /// <summary>모인 슬라임이 이보다 적으면 다시 흩어짐</summary>
        const int ScatterCount = 6;

        /// <summary>흩어진 뒤 다시 모이기까지 쉬는 날</summary>
        const int SwarmRest = 12;

        /// <summary>늪의 이끼가 이보다 적으면 흩어지기 시작</summary>
        const double ThinMoss = .1;

        /// <summary>늪의 이끼가 이보다 많아야 모임</summary>
        const double LushMoss = .6;

        /// <summary>한 자리에서 먹이를 찾는 거리</summary>
        const double SlimeReach = 110;

        /// <summary>늪에 모인 슬라임의 먹이</summary>
        static readonly (HerdKind, double)[] SwarmDiet = { (HerdKind.Rabbit, 1), (HerdKind.Boar, .5), (HerdKind.Beaver, .6), (HerdKind.Goblin, .6), (HerdKind.Deer, .4) };

        /// <summary>퀸의 늪</summary>
        HabitatEntry Swamp => _data.Of(HerdKind.Swarm)[0];

        /// <summary>모인 슬라임이 퍼진 거리 (비었으면 0)</summary>
        double SwampReach => Swamp.Count > 0 ? 14 + 6 * Math.Sqrt(Swamp.Count) : 0;

        #region GrowSlimes - 슬라임의 하루: 흩어진 것이 비와 시체로 늘고, 늪에 모이거나 흩어짐
        void GrowSlimes()
        {
            // 흩어진 슬라임 자리와 다 더한 수, 섬이 감당하는 수
            List<HabitatEntry> slimes = _data.Of(HerdKind.Slime);
            int total = slimes.Sum(site => site.Count);
            double room = 26 + (_data.Rain ? 4 : 0) + 2 * _data.Of(HerdKind.Beaver).Count(pond => pond.Dam > PondDam);
            // 먹은 시체
            double meal = 0;
            foreach (HabitatEntry site in slimes)
                if (site.Count > 0) meal += Scavenge(site, SlimeReach, site.Count * .12);
            AddSlimes(total < room ? RoundByLuck((total * .16 * Wet + meal * 1.5) * (1 - total / room)) : -RoundByLuck((total - room) * .25));
            HabitatEntry swamp = Swamp;
            if (swamp.Rest > 0) swamp.Rest--;
            if (swamp.Count > 0)
            {
                GrowSwarm(total);
                return;
            }
            swamp.Food = Clamp(swamp.Food + .03 * Wet);
            if (total < GatherCount || swamp.Rest > 0 || swamp.Food <= LushMoss) return;
            AddSlimes(-GatherFirst);
            swamp.Count = GatherFirst;
            swamp.Debt = 0;
            swamp.Thin = false;
        }
        #endregion

        #region GrowSwarm - 늪에 모인 슬라임의 하루: 이끼를 먹고 둘레를 사냥하고, 이끼가 넉넉하면 모여들고 바닥나면 흩어짐. 스물넷이면 퀸이 태어남
        /// <param name="total">그날 아침에 흩어져 살던 수</param>
        void GrowSwarm(int total)
        {
            HabitatEntry swamp = Swamp;
            swamp.Food = Clamp(swamp.Food + .06 * Wet - .0032 * swamp.Count);
            if (swamp.Food < ThinMoss) swamp.Thin = true;
            else if (swamp.Food > LushMoss) swamp.Thin = false;
            Hunt(swamp, SwampReach + 55, SwarmDiet, swamp.Count * .02, .07);
            if (!swamp.Thin)
            {
                // 모여드는 수
                int joining = Math.Min(total, RoundByLuck(total * (swamp.HasQueen ? .14 : .1)));
                AddSlimes(-joining);
                swamp.Count += joining + RoundByLuck(swamp.Count * .04 * Wet);
            }
            else if (swamp.Count > 12)
            {
                // 흩어지는 수 (열에 넷은 가는 길에 마름)
                int leaving = Math.Max(1, Round(swamp.Count * .1));
                swamp.Count -= leaving;
                AddSlimes(Round(leaving * .6));
            }
            if (swamp.Count >= QueenCount) swamp.HasQueen = true;
            if (swamp.Count < ScatterCount) Scatter(swamp.Count);
        }
        #endregion

        #region Scatter - 늪이 비고, 그 가운데 몇 마리가 흩어진 자리로 돌아감 (한동안 다시 안 모임)
        /// <param name="survivors">흩어진 자리로 돌아가는 수</param>
        void Scatter(int survivors)
        {
            AddSlimes(survivors);
            Swamp.Count = 0;
            Swamp.HasQueen = false;
            Swamp.Rest = SwarmRest;
        }
        #endregion

        #region AddSlimes - 흩어진 자리에 하나씩 더하거나(적은 곳부터) 뺌(많은 곳부터). 신전에서 먼 자리는 그다음 자리에 셋이 차야 열림
        /// <param name="count">더할 수 (음수면 뺌)</param>
        void AddSlimes(int count)
        {
            // 슬라임 자리
            List<HabitatEntry> slimes = _data.Of(HerdKind.Slime);
            for (int i = 0; i < Math.Abs(count); i++)
            {
                // 고른 자리
                HabitatEntry pick = null;
                // 더할 때 열린 자리 (하나씩 더할 때마다 다시 봄)
                List<HabitatEntry> open = count < 0 ? slimes : slimes.Where((site, index) => site.Count > 0 || index > 3 || slimes[index + 1].Count >= 3).ToList();
                foreach (HabitatEntry site in open)
                    if (count > 0 ? pick == null || site.Count < pick.Count || (site.Count == pick.Count && Next() < .4) : site.Count > 0 && (pick == null || site.Count > pick.Count)) pick = site;
                if (pick != null) pick.Count += Math.Sign(count);
            }
        }
        #endregion
    }
}
