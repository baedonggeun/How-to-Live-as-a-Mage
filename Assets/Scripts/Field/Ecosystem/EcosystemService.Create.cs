using System;
using System.Collections.Generic;
using System.Linq;

namespace Mage
{
    // 첫날: 사는 자리를 섞어 어디에 몇 마리가 사는지, 차원문이 어느 후보에 열렸는지 뽑음
    public sealed partial class EcosystemService
    {
        /// <summary>차원문 이름 (차원문 표지 id. 후보 셋씩 이 차례). 둘레에 사는 무리의 자리 id도 이 이름으로 끝남</summary>
        static readonly string[] PortalNames = { "crystal_cave", "volcano", "sky_island", "sunken_temple" };

        /// <summary>차원문 가운데 하늘섬 (와이번이 나옴)</summary>
        const int SkyIsland = 2;

        /// <summary>차원문 가운데 가라앉은 신전 (슬라임이 나옴)</summary>
        const int SunkenTemple = 3;

        /// <summary>첫날 풀이 자란 만큼</summary>
        const double FirstGrass = .9;

        #region Create - 새 섬: 난수 씨앗으로 차원문이 열린 후보와 첫날 사는 자리·수를 뽑음 (뽑는 차례가 모형과 같음)
        /// <param name="seed">난수 씨앗</param>
        void Create(uint seed)
        {
            _data.Clear();
            _data.RandomState = seed;
            _data.Day = 1;
            _data.Spread = FirstSpread;
            for (int i = 0; i < PortalNames.Length; i++)
                _data.OpenCandidates[i] = i * EcosystemSO.CandidatesPerPortal + (int)Math.Floor(Next() * EcosystemSO.CandidatesPerPortal);

            // 정문 앞 토끼굴은 늘 토끼가 삶
            List<HabitatSiteEntry> rabbits = SitesOf(HerdKind.Rabbit);
            Place(HerdKind.Rabbit, With(rabbits, HabitatTraits.Gate).Concat(Shuffle(Without(rabbits, HabitatTraits.Gate))), 7, 6, 5, 0, 5);
            Place(HerdKind.Deer, Shuffle(SitesOf(HerdKind.Deer)), 6, 6, 5);
            Place(HerdKind.Goat, SitesOf(HerdKind.Goat), 4, 4, 4);
            Place(HerdKind.Boar, Shuffle(SitesOf(HerdKind.Boar)), 4, 4);
            foreach (HerdKind kind in new[] { HerdKind.Rabbit, HerdKind.Deer, HerdKind.Goat, HerdKind.Boar })
                foreach (HabitatEntry site in _data.Of(kind)) site.Food = FirstGrass;
            Place(HerdKind.Beaver, Shuffle(SitesOf(HerdKind.Beaver)), 0, 2);
            foreach (HabitatEntry site in _data.Of(HerdKind.Beaver)) site.Food = 1;
            _data.Of(HerdKind.Beaver)[1].Dam = .3;
            // 굶은 늑대만 가는 곳은 맨 뒤
            List<HabitatSiteEntry> wolves = SitesOf(HerdKind.Wolf);
            Place(HerdKind.Wolf, Shuffle(Without(wolves, HabitatTraits.Low)).Concat(With(wolves, HabitatTraits.Low)), 4, 4);
            Place(HerdKind.Leopard, Shuffle(SitesOf(HerdKind.Leopard)), 1);
            // 정문 동굴은 맨 앞, 나머지 둘은 깊은 동굴
            List<HabitatSiteEntry> caves = SitesOf(HerdKind.Goblin);
            Place(HerdKind.Goblin, With(caves, HabitatTraits.Gate).Concat(Shuffle(Without(caves, HabitatTraits.Gate))), 7, 4);
            foreach (HabitatEntry cave in _data.Of(HerdKind.Goblin)) cave.Cap = FullCap(cave);
            // 부락부터 여는 자리는 맨 뒤
            List<HabitatSiteEntry> camps = SitesOf(HerdKind.Orc);
            Place(HerdKind.Orc, Shuffle(Without(camps, HabitatTraits.Late)).Concat(With(camps, HabitatTraits.Late)), 6);
            Place(HerdKind.Spider, Shuffle(SitesOf(HerdKind.Spider)), 4);
            foreach (HabitatEntry den in _data.Of(HerdKind.Spider)) den.Food = .3;
            _data.Of(HerdKind.Spider)[0].Web = .6;
            Place(HerdKind.Owlbear, Shuffle(SitesOf(HerdKind.Owlbear)), 1, 0, 1);
            Place(HerdKind.Harpy, Shuffle(SitesOf(HerdKind.Harpy)), 4);
            Place(HerdKind.GoblinPost, SitesOf(HerdKind.GoblinPost));
            PlacePortalHerds();
            PlaceFlyers();
            PlaceSwamp();
            Place(HerdKind.Dryad, SitesOf(HerdKind.Dryad), 2);
            // 트렌트는 드라이어드와 같은 숲에 삶
            foreach (HabitatSiteEntry grove in SitesOf(HerdKind.Dryad)) Add(HerdKind.Treant, grove.Id + "_treant", grove, 1);
            Remember();
        }
        #endregion

        #region PlacePortalHerds - 열린 차원문 둘레의 무리: 변이 짐승, 크리스탈 웜(수정 동굴), 샐러맨더(화산)
        void PlacePortalHerds()
        {
            for (int i = 0; i < PortalNames.Length; i++) Add(HerdKind.Mutant, "mutant_" + PortalNames[i], OpenSite(i), FirstMutants[i]);
            Add(HerdKind.CrystalWorm, "worm_" + PortalNames[0], OpenSite(0), 2);
            Add(HerdKind.Salamander, "salamander_" + PortalNames[1], OpenSite(1), 2);
        }
        #endregion

        #region PlaceFlyers - 나는 종: 와이번(하늘섬 차원문, 산양 절벽), 독수리(바위산, 산양 절벽), 박쥐(수정 동굴 차원문, 고블린 동굴), 오리(비버 연못)
        void PlaceFlyers()
        {
            // 산양 절벽
            List<HabitatSiteEntry> cliffs = SitesOf(HerdKind.Goat);
            Add(HerdKind.Wyvern, "wyvern_" + PortalNames[SkyIsland], OpenSite(SkyIsland), 1);
            foreach (HabitatSiteEntry cliff in cliffs) Add(HerdKind.Wyvern, "wyvern_" + cliff.Id, cliff, 0);
            // 독수리는 네 곳 가운데 두 곳에 둘씩
            int[] eagles = Shuffle(new List<int> { 2, 2, 0, 0 }).ToArray();
            Add(HerdKind.Eagle, null, SitesOf(HerdKind.Eagle)[0], eagles[0]);
            for (int i = 0; i < cliffs.Count; i++) Add(HerdKind.Eagle, null, cliffs[i], eagles[i + 1]);
            Add(HerdKind.Bat, null, OpenSite(0), 14);
            // 고블린 동굴 (첫날은 둘째 동굴에만)
            List<HabitatEntry> caves = _data.Of(HerdKind.Goblin);
            for (int i = 0; i < caves.Count; i++) Add(HerdKind.Bat, null, caves[i].Site, i == 1 ? 8 : 0);
            foreach (HabitatEntry pond in _data.Of(HerdKind.Beaver)) Add(HerdKind.Duck, null, pond.Site, 0);
        }
        #endregion

        #region PlaceSwamp - 슬라임: 산기슭 하나 다음에 큰 늪의 여섯 곳을 가라앉은 신전에서 먼 것 셋, 가까운 것 셋 차례로 (가까운 셋에 첫날 슬라임). 퀸의 늪은 비어 있음
        void PlaceSwamp()
        {
            // 가라앉은 신전이 열린 자리
            HabitatSiteEntry temple = OpenSite(SunkenTemple);
            List<HabitatSiteEntry> slimes = SitesOf(HerdKind.Slime);
            // 신전에서 가까운 차례
            List<HabitatSiteEntry> near = With(slimes, HabitatTraits.Swamp).OrderBy(site => Math.Sqrt((site.East - temple.East) * (site.East - temple.East) + (site.North - temple.North) * (site.North - temple.North))).ToList();
            Place(HerdKind.Slime, Without(slimes, HabitatTraits.Swamp).Concat(new[] { near[5], near[4], near[3], near[0], near[1], near[2] }), 0, 0, 0, 0, 2, 2, 1);
            Place(HerdKind.Swarm, SitesOf(HerdKind.Swarm));
            _data.Of(HerdKind.Swarm)[0].Food = 1;
        }
        #endregion

        #region Place - 그 종을 자리 차례대로 놓음 (수를 안 적은 자리는 0마리)
        /// <param name="kind">종</param>
        /// <param name="sites">자리 (이 차례로)</param>
        /// <param name="counts">앞 자리부터 몇 마리</param>
        void Place(HerdKind kind, IEnumerable<HabitatSiteEntry> sites, params int[] counts)
        {
            // 놓은 자리 수
            int index = 0;
            foreach (HabitatSiteEntry site in sites)
            {
                Add(kind, site.Id, site, index < counts.Length ? counts[index] : 0);
                index++;
            }
        }
        #endregion

        #region Add - 자리 하나를 더함
        /// <param name="kind">종</param>
        /// <param name="id">자리 id (수만 세면 null)</param>
        /// <param name="site">섬의 어느 자리인지</param>
        /// <param name="count">첫날 수</param>
        void Add(HerdKind kind, string id, HabitatSiteEntry site, int count) => _data.Of(kind).Add(new HabitatEntry(id, kind, site, Km, count));
        #endregion

        #region SitesOf - 섬에서 그 종이 사는 자리 (데이터에 적힌 차례)
        /// <param name="kind">종</param>
        List<HabitatSiteEntry> SitesOf(HerdKind kind) => _map.Sites.Where(site => site.Kind == kind).ToList();
        #endregion

        #region With - 그 점이 있는 자리만
        /// <param name="sites">자리</param>
        /// <param name="trait">남다른 점</param>
        static List<HabitatSiteEntry> With(List<HabitatSiteEntry> sites, HabitatTraits trait) => sites.Where(site => site.Has(trait)).ToList();
        #endregion

        #region Without - 그 점이 없는 자리만
        /// <param name="sites">자리</param>
        /// <param name="trait">남다른 점</param>
        static List<HabitatSiteEntry> Without(List<HabitatSiteEntry> sites, HabitatTraits trait) => sites.Where(site => !site.Has(trait)).ToList();
        #endregion

        #region Shuffle - 차례를 섞음 (뒤에서부터 하나씩 바꿈. 난수는 개수보다 하나 적게)
        /// <param name="items">섞을 것 (그대로 바꿈)</param>
        List<T> Shuffle<T>(List<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                // 바꿀 자리
                int pick = (int)Math.Floor(Next() * (i + 1));
                (items[i], items[pick]) = (items[pick], items[i]);
            }
            return items;
        }
        #endregion

        #region OpenSite - 차원문이 열린 후보 자리
        /// <param name="portal">차원문 번호 (PortalNames 차례)</param>
        HabitatSiteEntry OpenSite(int portal) => _map.Candidates[_data.OpenCandidates[portal]];
        #endregion

        #region OpenedSite - 그 차원문이 후보 셋 가운데 몇째에 열렸는지 (0~2. 모르는 차원문이면 0)
        /// <param name="portal">차원문 id</param>
        public int OpenedSite(string portal)
        {
            // 차원문 번호
            int index = Array.IndexOf(PortalNames, portal);
            return index < 0 ? 0 : _data.OpenCandidates[index] - index * EcosystemSO.CandidatesPerPortal;
        }
        #endregion
    }
}
