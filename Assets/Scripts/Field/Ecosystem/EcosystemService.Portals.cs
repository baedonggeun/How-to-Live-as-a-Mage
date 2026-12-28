using System;
using System.Collections.Generic;

namespace Mage
{
    // 차원문 둘레의 변이한 지역: 크리스탈 웜, 샐러맨더, 변이 짐승이 정한 수만큼 살고, 줄면 며칠에 걸쳐 다시 참
    public sealed partial class EcosystemService
    {
        /// <summary>수정 동굴 둘레에 사는 크리스탈 웜 수 (임시)</summary>
        const int WormRoom = 3;

        /// <summary>화산 둘레에 사는 샐러맨더 수 (임시)</summary>
        const int SalamanderRoom = 3;

        /// <summary>변이 짐승 하나가 하루에 죽을 확률</summary>
        const double MutantDeath = .03;

        /// <summary>차원문마다 둘레에 사는 변이 짐승 수 (임시)</summary>
        static readonly int[] MutantRooms = { 2, 4, 4, 4 };

        /// <summary>크리스탈 웜의 먹이</summary>
        static readonly (HerdKind, double)[] WormDiet = { (HerdKind.Rabbit, 1), (HerdKind.Deer, .6), (HerdKind.Boar, .4), (HerdKind.Goblin, .2) };

        /// <summary>변이한 지역에 닿아 변이 짐승이 되는 종 (토끼는 줄기만 함)</summary>
        static readonly (HerdKind, double)[] TurningBeasts = { (HerdKind.Rabbit, 0), (HerdKind.Deer, 1), (HerdKind.Goat, 1), (HerdKind.Boar, 1), (HerdKind.Beaver, 1) };

        #region PortalReach - 그 차원문의 변이한 지역이 뻗은 거리 (넓이가 같은 동그라미의 반지름)
        /// <param name="portal">차원문 번호</param>
        double PortalReach(int portal) => Math.Sqrt(_map.AreaOf(_data.OpenCandidates[portal]) / Math.PI) * Km;
        #endregion

        #region IsMutated - 열린 차원문 둘레의 변이한 지역에 든 자리인지
        /// <param name="site">자리</param>
        bool IsMutated(HabitatEntry site) => Array.Exists(_data.OpenCandidates, site.Site.IsMutatedBy);
        #endregion

        #region GrowPortalBeasts - 크리스탈 웜과 샐러맨더의 하루: 정한 수까지 며칠에 하나씩 늘고, 꽉 차면 이따금 하나가 죽음
        void GrowPortalBeasts()
        {
            // 크리스탈 웜
            HabitatEntry worms = _data.Of(HerdKind.CrystalWorm)[0];
            if (worms.Count > 0 && worms.Count < WormRoom && (worms.Growth += worms.Count) >= 26)
            {
                worms.Count++;
                worms.Growth = 0;
            }
            if (worms.Count >= WormRoom && Next() < worms.Count * .006)
            {
                worms.Count--;
                worms.Growth = 0;
            }
            worms.Debt = Math.Min(.6, worms.Debt);
            if (worms.Count > 0) Hunt(worms, PortalReach(0) + 38, WormDiet, worms.Count * .012, .03);
            // 샐러맨더 (비 오는 날은 알이 안 깸)
            HabitatEntry salamanders = _data.Of(HerdKind.Salamander)[0];
            if (salamanders.Count > 0 && salamanders.Count < SalamanderRoom && !_data.Rain && (salamanders.Growth += salamanders.Count) >= 9)
            {
                salamanders.Count++;
                salamanders.Growth = 0;
            }
            if (salamanders.Count < SalamanderRoom || Next() >= salamanders.Count * .008) return;
            salamanders.Count--;
            salamanders.Growth = 0;
        }
        #endregion

        #region GrowMutants - 변이 짐승의 하루: 차원문마다 정한 수까지 사흘에 하나씩 늘고 (둘레 짐승이 변한 것일 수 있음), 이따금 하나가 죽음
        void GrowMutants()
        {
            for (int i = 0; i < PortalNames.Length; i++)
            {
                HabitatEntry portal = _data.Of(HerdKind.Mutant)[i];
                if (portal.Count < MutantRooms[i] && _data.Day % 3 == i % 3)
                {
                    // 변이한 지역 가까이에 넉넉히 사는 첫 자리
                    PreyEntry turned = FindPrey(portal, PortalReach(i) + 34, TurningBeasts).Find(prey => prey.Site.Count > Hidden(prey.Kind) + 2);
                    portal.Count++;
                    if (turned != null && Next() < .5) turned.Site.Count--;
                }
                if (portal.Count > 0 && Next() < portal.Count * MutantDeath) portal.Count--;
            }
        }
        #endregion
    }
}
