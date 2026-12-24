using System;
using System.Collections.Generic;
using System.Linq;

namespace Mage
{
    // 싸움: 오크 군대와 고블린의 전쟁(한 달에 한 번쯤, 초소가 탐), 영역이 겹친 고블린과 늑대의 다툼
    public sealed partial class EcosystemService
    {
        /// <summary>오크가 전쟁을 거는 수 (다 합쳐)</summary>
        const int WarOrcs = 24;

        /// <summary>오크가 전쟁을 거는 야영지 수</summary>
        const int WarCamps = 3;

        /// <summary>전쟁과 전쟁 사이 (일)</summary>
        const int WarGap = 30;

        /// <summary>오크가 이길 확률</summary>
        const double OrcWinChance = .6;

        /// <summary>늑대가 영역으로 여기는 거리</summary>
        const double WolfReach = 60;

        /// <summary>영역이 겹친 고블린과 늑대가 하루에 붙을 확률</summary>
        const double ClashChance = .2;

        /// <summary>단계마다 고블린 하나의 힘</summary>
        static readonly double[] GoblinMight = { .55, .7, .85, 1 };

        #region Fight - 싸움의 하루
        void Fight()
        {
            WageWar();
            foreach (HabitatEntry cave in _data.Of(HerdKind.Goblin))
            {
                if (cave.Count == 0) continue;
                foreach (HabitatEntry pack in _data.Of(HerdKind.Wolf))
                    if (pack.Count > 0 && Distance(cave, pack) < GoblinReach[StageOf(cave.Count)] + WolfReach && Next() < ClashChance) Clash(cave, pack);
            }
        }
        #endregion

        #region WageWar - 부락보다 커진 오크가 고블린의 본거지에 전쟁을 걺: 이기면 가까운 초소가 타고, 지면 앞장선 야영지가 절반이 됨
        void WageWar()
        {
            _data.WarRest = Math.Max(0, _data.WarRest - 1);
            // 넷 넘게 사는 야영지와 고블린의 본거지
            List<HabitatEntry> camps = _data.Of(HerdKind.Orc).Where(camp => camp.Count >= 4).ToList();
            HabitatEntry home = FindHome();
            if (home == null || _data.WarRest > 0 || camps.Count < WarCamps || Total(HerdKind.Orc) < WarOrcs) return;
            if (Next() < OrcWinChance)
            {
                // 오크 야영지에서 가장 가까운 초소
                HabitatEntry post = Least(_data.Of(HerdKind.GoblinPost), site => site.Count > 0, site => camps.Min(camp => Distance(camp, site)));
                if (post != null)
                {
                    post.Count = 0;
                    post.Ruined = true;
                }
                home.Count -= Round(home.Count * .12);
            }
            else
            {
                // 고블린의 본거지에서 가장 가까운 야영지가 앞장섬
                HabitatEntry camp = Least(camps, _ => true, site => Distance(site, home));
                camp.Count = Math.Max(1, Round(camp.Count / 2.0));
                home.Count -= Round(home.Count * .06);
            }
            _data.WarRest = WarGap;
        }
        #endregion

        #region Clash - 고블린 정찰대와 늑대가 붙음: 진 쪽이 한둘 잃고, 크게 밀린 늑대는 영역을 옮김
        /// <param name="cave">고블린 동굴</param>
        /// <param name="pack">늑대 무리</param>
        void Clash(HabitatEntry cave, HabitatEntry pack)
        {
            // 두 쪽의 힘 (수 × 세기)
            double goblins = cave.Count * GoblinMight[StageOf(cave.Count)];
            double wolves = pack.Count * 1.15;
            if (Next() >= goblins * goblins / (goblins * goblins + wolves * wolves))
            {
                if (cave.Count <= Hidden(HerdKind.Goblin)) return;
                cave.Count -= Math.Min(cave.Count - Hidden(HerdKind.Goblin), Next() < .4 ? 2 : 1);
                LeaveCarcass(cave, .2);
                return;
            }
            pack.Count--;
            LeaveCarcass(pack, .3);
            if (pack.Count == 0 || pack.Count > 2 || goblins <= wolves * 2.5) return;
            // 어느 고블린의 영역과도 안 겹치는 빈자리
            HabitatEntry to = FindEmpty(HerdKind.Wolf, pack, site => _data.Of(HerdKind.Goblin).TrueForAll(other => other.Count == 0 || Distance(other, site) > GoblinReach[StageOf(other.Count)] + WolfReach));
            if (to == null) return;
            Settle(to, pack.Count);
            pack.Count = 0;
        }
        #endregion
    }
}
