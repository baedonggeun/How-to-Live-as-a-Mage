using System;
using System.Collections.Generic;

namespace Mage
{
    // 차지한 땅: 부족부터 고블린의 본거지·동굴·초소 둘레, 부락부터 오크의 야영지 둘레. 그 안의 동물은 달아남
    public sealed partial class EcosystemService
    {
        /// <summary>하루에 달아나는 몫</summary>
        const double FleeShare = .35;

        /// <summary>달아난 무리가 가까운 다른 자리로 옮겨 갈 확률 (아니면 섬을 떠남)</summary>
        const double FleeChance = .5;

        /// <summary>고블린이 땅을 차지하는 지역</summary>
        const int GoblinRegion = 1;

        /// <summary>오크가 땅을 차지하는 지역</summary>
        const int OrcRegion = 2;

        /// <summary>고블린 부족의 본거지가 차지하는 거리</summary>
        const double TribeLand = .5 * Km;

        /// <summary>고블린 왕국의 본거지가 차지하는 거리</summary>
        const double KingdomLand = .62 * Km;

        /// <summary>고블린 초소와 다른 동굴이 차지하는 거리</summary>
        const double PostLand = .5 * Km;

        /// <summary>오크 야영지가 차지하는 거리 (부락부터)</summary>
        const double CampLand = .5 * Km;

        /// <summary>오크 군락의 야영지가 차지하는 거리</summary>
        const double ColonyLand = .7 * Km;

        /// <summary>차지당하면 달아나는 종 (이 차례로 셈)</summary>
        static readonly HerdKind[] Fleeing = { HerdKind.Rabbit, HerdKind.Deer, HerdKind.Goat, HerdKind.Boar, HerdKind.Beaver, HerdKind.Wolf, HerdKind.Leopard, HerdKind.Spider, HerdKind.Owlbear };

        /// <summary>고블린이 차지한 둥근 땅 (가운데 자리와 거리)</summary>
        readonly List<(HabitatEntry Center, double Reach)> _goblinLand = new();

        /// <summary>오크가 차지한 둥근 땅 (가운데 자리와 거리)</summary>
        readonly List<(HabitatEntry Center, double Reach)> _orcLand = new();

        #region ClaimLand - 지금 누가 어디를 차지했는지 다시 정함 (오크의 단계도)
        void ClaimLand()
        {
            _goblinLand.Clear();
            _orcLand.Clear();
            // 고블린의 본거지 (부족부터)
            HabitatEntry home = FindHome();
            Claim(HerdKind.Goblin, home, _goblinLand);
            Claim(HerdKind.GoblinPost, home, _goblinLand);
            UpdateOrcStage();
            Claim(HerdKind.Orc, home, _orcLand);
        }
        #endregion

        #region Claim - 그 종의 자리마다 차지한 둥근 땅을 적음
        /// <param name="kind">종</param>
        /// <param name="home">고블린의 본거지 (없으면 null)</param>
        /// <param name="land">적을 곳</param>
        void Claim(HerdKind kind, HabitatEntry home, List<(HabitatEntry Center, double Reach)> land)
        {
            foreach (HabitatEntry site in _data.Of(kind))
            {
                double reach = ReachOf(site, home);
                if (reach > 0) land.Add((site, reach));
            }
        }
        #endregion

        #region ReachOf - 그 자리의 고블린이나 오크가 지금 차지한 땅의 반지름 (모형 단위. 못 차지했거나 다른 종이면 0)
        /// <param name="site">자리</param>
        /// <param name="home">고블린의 본거지 (없으면 null)</param>
        double ReachOf(HabitatEntry site, HabitatEntry home) => site.Kind switch
        {
            HerdKind.Goblin when home != null && site == home => StageOf(home.Count) == KingdomStage ? KingdomLand : TribeLand,
            HerdKind.Goblin when home != null && !IsGateCave(site) && site.Count > 2 => PostLand,
            HerdKind.GoblinPost when home != null && site.Count > 0 => PostLand,
            HerdKind.Orc when _data.OrcStage > 0 && site.Count > 1 => _data.OrcStage == ColonyStage ? ColonyLand : CampLand,
            _ => 0,
        };
        #endregion

        #region IsLandOf - 그 자리에서 그만큼 떨어진 곳이 그 자리의 고블린이나 오크가 지금 차지한 땅인지 (고블린은 1지역, 오크는 2지역만)
        /// <param name="id">자리 id</param>
        /// <param name="region">그곳의 지역 번호</param>
        /// <param name="distance">자리에서 그곳까지 (m)</param>
        public bool IsLandOf(string id, int region, float distance) =>
            _byId.TryGetValue(id, out HabitatEntry site) && region == (site.Kind == HerdKind.Orc ? OrcRegion : GoblinRegion) && distance / 1000.0 * Km < ReachOf(site, FindHome());
        #endregion

        #region IsClaimed - 고블린이나 오크가 차지한 땅의 자리인지 (고블린은 1지역, 오크는 2지역만. 정문 둘레와 아무도 못 차지하는 땅, 차원문 둘레의 변이한 지역은 아님)
        /// <param name="site">자리</param>
        bool IsClaimed(HabitatEntry site)
        {
            if (site.Site.Has(HabitatTraits.Free)) return false;
            // 그 지역을 차지할 수 있는 쪽의 땅
            List<(HabitatEntry Center, double Reach)> land = site.Site.Region switch
            {
                GoblinRegion when !site.Site.Has(HabitatTraits.Gate) => _goblinLand,
                OrcRegion => _orcLand,
                _ => null,
            };
            return land != null && land.Exists(claim => Distance(claim.Center, site) < claim.Reach) && !IsMutated(site);
        }
        #endregion

        #region Flee - 차지한 땅을 다시 정하고, 그 안의 무리는 날마다 3분의 1쯤 달아남 (반은 가까운 자리로, 반은 섬을 떠남)
        void Flee()
        {
            ClaimLand();
            foreach (HerdKind kind in Fleeing)
            {
                // 한 자리에 살 수 있는 수 (풀 뜯는 동물만)
                int room = Array.Find(Grazers, grazer => grazer.Kind == kind)?.Cap ?? 0;
                foreach (HabitatEntry site in _data.Of(kind))
                {
                    site.Shut = IsClaimed(site);
                    if (!site.Shut || site.Count == 0) continue;
                    // 달아나는 수
                    int leaving = Math.Max(1, (int)Math.Ceiling(site.Count * FleeShare));
                    site.Count -= leaving;
                    if (Next() >= FleeChance) continue;
                    // 옮겨 갈 자리 (풀 뜯는 동물은 자리가 남은 곳, 나머지는 빈 곳. 굶은 늑대만 가는 곳은 맨 나중)
                    HabitatEntry to = Least(_data.Of(kind),
                        other => other != site && !IsClaimed(other) && (room > 0 ? other.Count < room - 1 : other.Site.Has(HabitatTraits.Low) ? other.Count < 6 : other.Count == 0),
                        other => (other.Site.Has(HabitatTraits.Low) ? 10000 : 0) + Distance(other, site));
                    if (to != null) to.Count += Math.Min(leaving, room > 0 ? room - to.Count : leaving);
                }
            }
        }
        #endregion
    }
}
