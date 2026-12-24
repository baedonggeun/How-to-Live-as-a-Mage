using System;
using System.Collections.Generic;

namespace Mage
{
    // 차원문: 번짐이 하루 10m씩 퍼지고, 그만큼 변이 짐승·크리스탈 웜·샐러맨더가 늚
    public sealed partial class EcosystemService
    {
        /// <summary>번짐을 재는 단위 (걸어서 몇 m가 1인지)</summary>
        const double PortalWalkMeters = 1700;

        /// <summary>첫날 번짐이 온 거리</summary>
        const double FirstSpread = 100 / PortalWalkMeters;

        /// <summary>하루에 번지는 거리</summary>
        const double DailySpread = 10 / PortalWalkMeters;

        /// <summary>번짐이 멈추는 거리</summary>
        const double MaxSpread = .5;

        /// <summary>변이 짐승 하나가 하루에 죽을 확률</summary>
        const double MutantDeath = .03;

        /// <summary>차원문마다 첫날 변이 짐승 수</summary>
        static readonly int[] FirstMutants = { 1, 2, 2, 2 };

        /// <summary>차원문마다 번짐이 다 퍼졌을 때 변이 짐승 수</summary>
        static readonly int[] MaxMutants = { 5, 6, 8, 6 };

        /// <summary>크리스탈 웜의 먹이</summary>
        static readonly (HerdKind, double)[] WormDiet = { (HerdKind.Rabbit, 1), (HerdKind.Deer, .6), (HerdKind.Boar, .4), (HerdKind.Goblin, .2) };

        /// <summary>번짐에 닿아 변이 짐승이 되는 종 (토끼는 줄기만 함)</summary>
        static readonly (HerdKind, double)[] TurningBeasts = { (HerdKind.Rabbit, 0), (HerdKind.Deer, 1), (HerdKind.Goat, 1), (HerdKind.Boar, 1), (HerdKind.Beaver, 1) };

        /// <summary>번짐이 얼마나 퍼졌는지 (첫날 0, 다 퍼지면 1)</summary>
        double SpreadShare => Clamp((_data.Spread - FirstSpread) / (MaxSpread - FirstSpread));

        #region PortalReach - 그 차원문의 번짐이 뻗은 거리 (넓이가 같은 동그라미의 반지름)
        /// <param name="portal">차원문 번호</param>
        double PortalReach(int portal) => Math.Sqrt(_map.AreaAt(_data.OpenCandidates[portal], _data.Spread) / Math.PI) * Km;
        #endregion

        #region IsSpreadOver - 차원문의 번짐이 그 자리까지 왔는지
        /// <param name="site">자리</param>
        bool IsSpreadOver(HabitatEntry site) => Array.Exists(_data.OpenCandidates, candidate => site.Site.PortalWalk(candidate) <= _data.Spread);
        #endregion

        #region GrowPortalBeasts - 크리스탈 웜과 샐러맨더의 하루: 번짐이 넓을수록 많이 살고, 꽉 차면 이따금 하나가 죽음
        void GrowPortalBeasts()
        {
            // 크리스탈 웜과 번진 만큼 사는 수
            HabitatEntry worms = _data.Of(HerdKind.CrystalWorm)[0];
            int cap = SpreadShare >= .95 ? 5 : SpreadShare >= .5 ? 4 : 3;
            if (worms.Count > 0 && worms.Count < cap && (worms.Growth += worms.Count) >= 26)
            {
                worms.Count++;
                worms.Growth = 0;
            }
            if (worms.Count > cap && Next() < .4) worms.Count--;
            if (worms.Count >= cap && Next() < worms.Count * .006)
            {
                worms.Count--;
                worms.Growth = 0;
            }
            worms.Debt = Math.Min(.6, worms.Debt);
            if (worms.Count > 0) Hunt(worms, PortalReach(0) + 38, WormDiet, worms.Count * .012, .03);
            // 샐러맨더 (비 오는 날은 알이 안 깸)
            HabitatEntry salamanders = _data.Of(HerdKind.Salamander)[0];
            cap = SpreadShare >= .95 ? 6 : SpreadShare >= .5 ? 4 : 3;
            if (salamanders.Count > 0 && salamanders.Count < cap && !_data.Rain && (salamanders.Growth += salamanders.Count) >= 9)
            {
                salamanders.Count++;
                salamanders.Growth = 0;
            }
            if (salamanders.Count > cap && Next() < .4) salamanders.Count--;
            if (salamanders.Count < cap || Next() >= salamanders.Count * .008) return;
            salamanders.Count--;
            salamanders.Growth = 0;
        }
        #endregion

        #region SpreadPortals - 번짐이 하루만큼 퍼지고, 차원문마다 사흘에 한 번 변이 짐승이 늚 (둘레 짐승이 변한 것일 수 있음)
        void SpreadPortals()
        {
            _data.Spread = Math.Min(MaxSpread, _data.Spread + DailySpread);
            for (int i = 0; i < PortalNames.Length; i++)
            {
                HabitatEntry portal = _data.Of(HerdKind.Mutant)[i];
                // 번진 만큼 사는 수
                int cap = Round(FirstMutants[i] + (MaxMutants[i] - FirstMutants[i]) * SpreadShare);
                if (portal.Count < cap && _data.Day % 3 == i % 3)
                {
                    // 번짐에 닿은 짐승이 넉넉히 사는 첫 자리
                    PreyEntry turned = FindPrey(portal, PortalReach(i) + 34, TurningBeasts).Find(prey => prey.Site.Count > Hidden(prey.Kind) + 2);
                    portal.Count++;
                    if (turned != null && Next() < .5) turned.Site.Count--;
                }
                else if (portal.Count > cap && Next() < .4) portal.Count--;
                if (portal.Count > 0 && Next() < portal.Count * MutantDeath) portal.Count--;
            }
        }
        #endregion
    }
}
