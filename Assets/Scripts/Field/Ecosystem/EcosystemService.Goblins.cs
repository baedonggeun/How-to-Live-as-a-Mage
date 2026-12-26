using System;
using System.Collections.Generic;
using System.Linq;

namespace Mage
{
    // 고블린: 동굴에서 늘어 큰 무리 → 부족 → 왕국이 됨. 깊은 동굴 하나만 부족이 되고, 부족부터 초소를 세움
    public sealed partial class EcosystemService
    {
        /// <summary>고블린이 큰 무리가 되는 수</summary>
        public const int BandCount = 9;

        /// <summary>고블린이 부족이 되는 수</summary>
        public const int TribeCount = 16;

        /// <summary>고블린이 왕국이 되는 수</summary>
        public const int KingdomCount = 28;

        /// <summary>부족의 단계 번호 (0 무리, 1 큰 무리, 2 부족, 3 왕국)</summary>
        public const int TribeStage = 2;

        /// <summary>왕국의 단계 번호</summary>
        public const int KingdomStage = 3;

        /// <summary>깊은 동굴에 사는 수</summary>
        const int DeepCap = 40;

        /// <summary>정문 동굴, 그리고 다른 동굴이 부족이 된 동안의 깊은 동굴에 사는 수</summary>
        const int CaveCap = 12;

        /// <summary>하루에 느는 빠르기 (한도 40일 때)</summary>
        const double GoblinGrowth = .8;

        /// <summary>한 마리가 하루에 먹는 양</summary>
        const double GoblinNeed = .06;

        /// <summary>먹이 가운데 열매와 버섯으로 채우는 몫</summary>
        const double ForageShare = .85;

        /// <summary>초소 하나의 수</summary>
        const int PostCount = 5;

        /// <summary>부족이 초소를 하나 세우는 날</summary>
        const int TribePostDays = 25;

        /// <summary>왕국이 초소를 하나 세우는 날</summary>
        const int KingdomPostDays = 15;

        /// <summary>새 왕이 서기까지 걸리는 날 (초소가 없을 때)</summary>
        const int KingDays = 40;

        /// <summary>초소 하나마다 새 왕이 빨리 서는 날</summary>
        const int KingDaysPerPost = 10;

        /// <summary>새 왕이 서기까지 적어도 걸리는 날</summary>
        const int MinKingDays = 5;

        /// <summary>단계마다 돌아다니는 거리</summary>
        static readonly double[] GoblinReach = { 80, 100, 125, 150 };

        /// <summary>고블린의 먹이</summary>
        static readonly (HerdKind, double)[] GoblinDiet = { (HerdKind.Rabbit, 1), (HerdKind.Beaver, .3) };

        #region StageOf - 고블린 수로 단계를 앎 (0 무리, 1 큰 무리, 2 부족, 3 왕국)
        /// <param name="count">동굴에 사는 수</param>
        public static int StageOf(int count) => count >= KingdomCount ? KingdomStage : count >= TribeCount ? TribeStage : count >= BandCount ? 1 : 0;
        #endregion

        #region IsGateCave - 정문 동굴인지 (던전 입구가 있는 곳. 땅을 차지하지 않음)
        /// <param name="cave">고블린 동굴</param>
        static bool IsGateCave(HabitatEntry cave) => cave.Site.Has(HabitatTraits.Gate);
        #endregion

        #region FullCap - 그 동굴에 가장 많이 살 수 있는 수
        /// <param name="cave">고블린 동굴</param>
        static int FullCap(HabitatEntry cave) => IsGateCave(cave) ? CaveCap : DeepCap;
        #endregion

        #region FindHome - 고블린의 본거지: 깊은 동굴 가운데 부족이 된 가장 큰 곳 (없으면 null)
        HabitatEntry FindHome() => Least(_data.Of(HerdKind.Goblin), cave => !IsGateCave(cave) && cave.Count >= TribeCount, cave => -cave.Count);
        #endregion

        #region CountPosts - 살아 있는 초소 수
        int CountPosts() => _data.Of(HerdKind.GoblinPost).Count(post => post.Count > 0);
        #endregion

        #region GrowGoblins - 고블린의 하루: 먹은 만큼 늘고, 부족이 하나 생기면 다른 동굴은 못 커지고, 왕을 잃은 동굴은 새 왕을 기다리고, 부족이 된 동굴에는 족장이 섬
        void GrowGoblins()
        {
            // 고블린 동굴
            List<HabitatEntry> caves = _data.Of(HerdKind.Goblin);
            foreach (HabitatEntry cave in caves)
            {
                if (cave.Count == 0) continue;
                // 필요한 먹이와 얼마나 배부른지
                double need = cave.Count * GoblinNeed;
                double fed = Feed(cave, GoblinReach[StageOf(cave.Count)] + 15, GoblinDiet, need, need * ForageShare + Scavenge(cave, 110, need * .3), .05);
                if (fed < WellFed)
                {
                    cave.Growth = 0;
                    cave.Hunger += (.6 - fed) / .4 / 4;
                    if (cave.Hunger < 1) continue;
                    cave.Count--;
                    cave.Hunger = 0;
                    continue;
                }
                cave.Hunger = Math.Max(0, cave.Hunger - .5);
                // 한도에 가까울수록 느리게 늚
                cave.Growth += Math.Max(0, GoblinGrowth * cave.Cap / 40 * (1 - cave.Count / (cave.Cap * 1.1))) * (fed - .6) / .4;
                while (cave.Growth >= 1)
                {
                    cave.Growth--;
                    if (cave.Count < cave.Cap) cave.Count++;
                }
            }
            // 가장 큰 동굴 하나만 계속 커짐
            HabitatEntry head = caves.Find(cave => cave.Count >= KingdomCount) ?? Least(caves, cave => cave.Count >= TribeCount, cave => -cave.Count);
            foreach (HabitatEntry cave in caves) cave.Cap = head != null && cave != head ? CaveCap : FullCap(cave);
            CrownKing(caves.Find(cave => cave.Kingless));
            foreach (HabitatEntry cave in caves) cave.HasChief = cave.Count > 0 && !cave.Kingless && (cave.HasChief || cave.Count >= TribeCount);
        }
        #endregion

        #region CrownKing - 왕을 잃은 동굴은 부족으로 버티다가, 날이 차면 새 왕이 서서 왕국으로 돌아감 (초소가 많을수록 빨리)
        /// <param name="cave">왕을 잃은 동굴 (없으면 null)</param>
        void CrownKing(HabitatEntry cave)
        {
            if (cave == null) return;
            cave.Count = Math.Max(TribeCount, Math.Min(cave.Count, KingdomCount - 1));
            _data.KingProgress += 1.0 / Math.Max(MinKingDays, KingDays - KingDaysPerPost * CountPosts());
            if (_data.KingProgress < 1) return;
            cave.Kingless = false;
            cave.Count = KingdomCount;
        }
        #endregion

        #region BuildPosts - 부족부터 날이 차면 가까운 빈자리에 초소를 세움 (빈 동굴에도 다시 듦). 왕을 잃은 동안은 멈추고, 부족이 없어지면 초소가 하나씩 빔
        void BuildPosts()
        {
            // 고블린의 본거지와 초소
            HabitatEntry home = FindHome();
            List<HabitatEntry> posts = _data.Of(HerdKind.GoblinPost);
            if (home == null)
            {
                _data.PostDays = 0;
                HabitatEntry left = posts.Find(post => post.Count > 0);
                if (left != null && Next() < .3) left.Count = 0;
                return;
            }
            if (_data.Of(HerdKind.Goblin).Exists(cave => cave.Kingless))
            {
                _data.PostDays = 0;
                return;
            }
            if (++_data.PostDays < (StageOf(home.Count) == KingdomStage ? KingdomPostDays : TribePostDays)) return;
            // 본거지나 살아 있는 초소에서 가장 가까운 빈자리
            List<HabitatEntry> from = posts.Where(post => post.Count > 0).Prepend(home).ToList();
            HabitatEntry to = Least(posts.Concat(_data.Of(HerdKind.Goblin)), site => site.Count == 0, site => from.Min(source => Distance(source, site)));
            if (to == null) return;
            to.Count = PostCount;
            to.Ruined = false;
            _data.PostDays = 0;
        }
        #endregion
    }
}
