using System;

namespace Mage
{
    // 파티가 한 일: 하나를 잡음, 우두머리를 잡음, 자리를 비움
    public sealed partial class EcosystemService
    {
        #region Kill - 그 자리에서 하나가 쓰러짐: 수가 하나 줄고 시체가 남음 (이미 빈 자리면 아무 일 없음). 왕을 잃은 동굴이 부족보다 작아지면 새 왕은 안 서고 처음처럼 늘어야 함
        /// <param name="id">자리 id</param>
        public void Kill(string id)
        {
            if (!_byId.TryGetValue(id, out HabitatEntry site) || site.Count == 0) return;
            site.Count--;
            LeaveCarcass(site, Meat(site.Kind) * CarcassShare, false);
            if (site.Count < TribeCount) site.Kingless = false;
            if (site.Count == 0) Vacate(site);
        }
        #endregion

        #region KillLeader - 그 자리의 우두머리가 쓰러짐 (Kill 대신 부름): 족장이면 절반이 흩어지고(왕국이었으면 새 왕을 기다림), 퀸이면 절반이 큰 늪으로 흩어짐. 우두머리가 없는 자리거나 혼자 남은 족장이면 하나 잡은 것과 같음
        /// <param name="id">자리 id</param>
        public void KillLeader(string id)
        {
            if (!_byId.TryGetValue(id, out HabitatEntry site)) return;
            if (site.HasQueen)
            {
                KillQueen(site);
                return;
            }
            if (!site.HasChief || site.Count == 1)
            {
                Kill(id);
                return;
            }
            site.HasChief = false;
            // 왕국이었는지
            bool wasKingdom = StageOf(site.Count) == KingdomStage;
            site.Count = Round(site.Count / 2.0);
            if (!wasKingdom) return;
            site.Count = Math.Max(TribeCount, site.Count);
            site.Kingless = true;
            _data.KingProgress = 0;
            _data.PostDays = 0;
        }
        #endregion

        #region KillQueen - 퀸이 쓰러짐: 절반이 흩어진 자리마다 하나씩 차례로 돌아가고 늪이 빔
        /// <param name="swamp">퀸의 늪</param>
        void KillQueen(HabitatEntry swamp)
        {
            // 살아서 흩어지는 수
            int survivors = Round(swamp.Count * .5);
            for (int i = 0; i < survivors; i++) _data.Of(HerdKind.Slime)[i % _data.Of(HerdKind.Slime).Count].Count++;
            swamp.Count = 0;
            swamp.HasQueen = swamp.Thin = false;
            swamp.Rest = SwarmRest;
        }
        #endregion

        #region Empty - 그 자리를 비움 (던전을 깨면 정문 동굴이 빔)
        /// <param name="id">자리 id</param>
        public void Empty(string id)
        {
            if (!_byId.TryGetValue(id, out HabitatEntry site)) return;
            site.Count = 0;
            Vacate(site);
        }
        #endregion

        #region Vacate - 자리가 빔: 우두머리도 기다리던 새 왕도 없어지고, 초소와 야영지는 불탄 자리로 남음
        /// <param name="site">빈 자리</param>
        static void Vacate(HabitatEntry site)
        {
            site.HasChief = site.HasQueen = site.Kingless = false;
            if (site.Kind != HerdKind.Orc && site.Kind != HerdKind.GoblinPost) return;
            site.Growth = 0;
            site.Ruined = true;
        }
        #endregion
    }
}
