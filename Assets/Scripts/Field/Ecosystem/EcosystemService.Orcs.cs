using System;
using System.Collections.Generic;

namespace Mage
{
    // 오크: 야영지마다 사냥해서 늘고, 여덟이 되면 넷이 떠나 새 야영지를 세움. 다 합친 수로 야영지 → 부락 → 군락이 됨
    public sealed partial class EcosystemService
    {
        /// <summary>오크가 부락이 되는 수 (다 합쳐)</summary>
        public const int HamletCount = 20;

        /// <summary>오크가 군락이 되는 수 (다 합쳐)</summary>
        public const int ColonyCount = 36;

        /// <summary>군락의 단계 번호 (0 야영지, 1 부락, 2 군락)</summary>
        public const int ColonyStage = 2;

        /// <summary>야영지 하나에 사는 수</summary>
        const int CampCap = 8;

        /// <summary>야영지가 차면 떠나는 수</summary>
        const int CampLeaving = 4;

        /// <summary>부락부터 야영지마다 하루에 느는 빠르기</summary>
        const double CampGrowth = .075;

        /// <summary>오크의 먹이</summary>
        static readonly (HerdKind, double)[] OrcDiet = { (HerdKind.Boar, 1), (HerdKind.Deer, .8), (HerdKind.Goat, .7), (HerdKind.Rabbit, .1) };

        #region UpdateOrcStage - 오크를 다 더한 수로 단계를 정함 (한 번 오르면 조금 줄어도 안 내려감)
        void UpdateOrcStage()
        {
            // 다 더한 수
            int total = Total(HerdKind.Orc);
            _data.OrcStage = total >= ColonyCount - (_data.OrcStage == ColonyStage ? 6 : 0) ? ColonyStage : total >= HamletCount - (_data.OrcStage > 0 ? 4 : 0) ? 1 : 0;
        }
        #endregion

        #region GrowOrcs - 오크의 하루: 야영지일 때는 사냥으로 살고(굶으면 고블린 동굴을 텀), 부락부터는 꾸준히 늘고, 꽉 찬 야영지는 갈라짐
        void GrowOrcs()
        {
            // 오크 야영지
            List<HabitatEntry> camps = _data.Of(HerdKind.Orc);
            foreach (HabitatEntry camp in camps)
            {
                if (camp.Count == 0) continue;
                if (_data.OrcStage > 0)
                {
                    if (camp.Count >= CampCap || (camp.Growth += CampGrowth) < 1) continue;
                    camp.Count++;
                    camp.Growth = 0;
                    continue;
                }
                // 얼마나 배부른지
                double fed = Feed(camp, 180, OrcDiet, camp.Count * .15, .3, .08);
                if (fed < .5 && Next() < .4 && RaidCave(camp)) continue;
                if (Live(camp, fed, 4, 4, CampCap) < 0 && camp.Count == 0) camp.Ruined = true;
            }
            foreach (HabitatEntry camp in camps)
            {
                if (camp.Count < CampCap) continue;
                Split(camp, CampLeaving, Least(camps, site => site.Count == 0 && (_data.OrcStage > 0 || !site.Site.Has(HabitatTraits.Late)), site => Distance(site, camp)));
            }
        }
        #endregion

        #region RaidCave - 굶은 오크가 가까운 고블린 동굴을 텀 (고블린이 세면 쫓겨남). 털 곳이 없으면 false
        /// <param name="camp">오크 야영지</param>
        bool RaidCave(HabitatEntry camp)
        {
            // 털 동굴
            HabitatEntry cave = Least(_data.Of(HerdKind.Goblin), site => site.Count > Hidden(HerdKind.Goblin) && Distance(site, camp) < 240, site => Distance(site, camp));
            if (cave == null) return false;
            if (cave.Count * GoblinMight[StageOf(cave.Count)] > camp.Count * 1.6)
            {
                camp.Count -= Math.Min(2, camp.Count);
                if (camp.Count == 0) camp.Ruined = true;
                LeaveCarcass(camp, .4);
                return true;
            }
            cave.Count -= Math.Min(2, cave.Count - Hidden(HerdKind.Goblin));
            LeaveCarcass(cave, .2);
            camp.Hunger = 0;
            return true;
        }
        #endregion
    }
}
