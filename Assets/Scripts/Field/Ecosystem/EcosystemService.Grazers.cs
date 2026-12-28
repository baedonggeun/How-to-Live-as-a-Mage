using System;
using System.Collections.Generic;

namespace Mage
{
    // 풀 뜯는 동물(토끼·사슴·산양·멧돼지)과 비버: 풀이 많으면 늘고, 다 뜯으면 굶고, 붐비면 갈라져 나감
    public sealed partial class EcosystemService
    {
        /// <summary>비버 연못 둘레의 풀이 잘 자라는 거리</summary>
        const double PondReach = 95;

        /// <summary>비버 연못 둘레의 풀이 자라는 배수</summary>
        const double PondGrowth = 1.3;

        /// <summary>퀸의 늪 둘레의 풀이 자라는 배수</summary>
        const double SwampGrowth = .5;

        /// <summary>둑이 이만큼 쌓이면 연못이 됨</summary>
        const double PondDam = .5;

        /// <summary>비버 한 자리에 사는 수</summary>
        const int BeaverCap = 6;

        /// <summary>풀 뜯는 종 하나의 값</summary>
        sealed class GrazerEntry
        {
            /// <summary>종</summary>
            public HerdKind Kind;

            /// <summary>하루에 풀이 자라는 만큼 (가득 = 1)</summary>
            public double Regrow;

            /// <summary>한 마리가 하루에 뜯는 풀</summary>
            public double Eat;

            /// <summary>풀이 넉넉한 날 느는 몫</summary>
            public double Birth;

            /// <summary>풀이 이보다 많으면 늠</summary>
            public double Lush;

            /// <summary>풀이 이보다 적으면 굶음</summary>
            public double Bare;

            /// <summary>한 자리에 사는 수</summary>
            public int Cap;

            /// <summary>이보다 많으면 일부가 다른 자리로 갈라짐</summary>
            public int Crowd;

            /// <summary>갈라져 나가는 수</summary>
            public int Leaving;
        }

        /// <summary>풀 뜯는 종 (이 차례로 셈)</summary>
        static readonly GrazerEntry[] Grazers =
        {
            new() { Kind = HerdKind.Rabbit, Regrow = .12, Eat = .012, Birth = .25, Lush = .35, Bare = .1, Cap = 16, Crowd = 12, Leaving = 4 },
            new() { Kind = HerdKind.Deer, Regrow = .085, Eat = .011, Birth = .11, Lush = .4, Bare = .12, Cap = 14, Crowd = 10, Leaving = 3 },
            new() { Kind = HerdKind.Goat, Regrow = .07, Eat = .010, Birth = .09, Lush = .4, Bare = .12, Cap = 12, Crowd = 9, Leaving = 3 },
            new() { Kind = HerdKind.Boar, Regrow = .08, Eat = .013, Birth = .10, Lush = .4, Bare = .1, Cap = 12, Crowd = 8, Leaving = 3 },
        };

        #region IsGrazer - 그 종이 초식 동물인지 (풀 뜯는 종과 비버. 앉아 있는 새가 안 놀람)
        /// <param name="kind">종</param>
        public static bool IsGrazer(HerdKind kind) => kind == HerdKind.Beaver || Array.Exists(Grazers, grazer => grazer.Kind == kind);
        #endregion

        #region Graze - 풀 뜯는 종 하나의 하루: 풀이 자라고 뜯기고, 넉넉하면 늘고 모자라면 줄고, 붐비는 자리는 갈라짐
        /// <param name="grazer">풀 뜯는 종</param>
        void Graze(GrazerEntry grazer)
        {
            // 사는 자리와 비버, 퀸의 늪이 뻗은 거리
            List<HabitatEntry> sites = _data.Of(grazer.Kind);
            List<HabitatEntry> beavers = _data.Of(HerdKind.Beaver);
            double swamp = SwampReach;
            foreach (HabitatEntry site in sites)
            {
                // 비버 연못 둘레는 잘 자라고, 퀸의 늪 둘레는 덜 자람
                double pond = beavers.Exists(dam => (dam.Dam > PondDam || dam.Soil > .2) && Distance(dam, site) < PondReach) ? PondGrowth : 1;
                double slime = swamp > 0 && Distance(site, Swamp) < swamp + 20 ? SwampGrowth : 1;
                site.Food = Clamp(site.Food + grazer.Regrow * Wet * pond * slime - grazer.Eat * site.Count);
                if (site.Shut) continue;
                if (site.Count >= 2 && site.Food > grazer.Lush) site.Count = Math.Min(grazer.Cap, site.Count + RoundByLuck(site.Count * grazer.Birth));
                else if (site.Food < grazer.Bare && site.Count > 0) site.Count -= Math.Max(1, Round(site.Count * .2));
            }
            foreach (HabitatEntry site in sites)
            {
                if (site.Count <= grazer.Crowd) continue;
                // 갈라져 갈 자리 (가장 한산한 곳, 그다음 가까운 곳)
                HabitatEntry to = Least(sites, other => other != site && !other.Shut && other.Count < grazer.Crowd / 2.0 && other.Food > .5, other => (other.Count, Distance(other, site)));
                if (to == null) continue;
                site.Count -= grazer.Leaving;
                to.Count += grazer.Leaving;
            }
        }
        #endregion

        #region BuildDams - 비버의 하루: 나무를 쓰며 둑을 쌓고, 나무를 다 쓰면 옮겨 가거나 떠나고, 떠난 연못은 풀밭이 됨
        void BuildDams()
        {
            // 비버가 사는 물가
            List<HabitatEntry> beavers = _data.Of(HerdKind.Beaver);
            foreach (HabitatEntry pond in beavers)
            {
                if (pond.Count == 0)
                {
                    pond.Food = Math.Min(1, pond.Food + .02);
                    if (pond.Dam > 0)
                    {
                        pond.Dam = Math.Max(0, pond.Dam - .1);
                        if (pond.Dam == 0) pond.Soil = 1;
                    }
                    pond.Soil = Math.Max(0, pond.Soil - .04);
                    continue;
                }
                pond.Food = Clamp(pond.Food + .012 - .008 * pond.Count);
                pond.Dam = Math.Min(1, pond.Dam + (pond.Count > 1 ? .12 : .04));
                pond.Soil = 0;
                if (pond.Count >= 2 && pond.Food > .25 && ++pond.Growth >= 6 && pond.Count < BeaverCap)
                {
                    pond.Count++;
                    pond.Growth = 0;
                }
                if (pond.Food < .15)
                {
                    // 나무가 남은 가까운 물가로 다 옮겨 감
                    HabitatEntry to = FindEmpty(HerdKind.Beaver, pond, other => other.Food > .5);
                    if (to != null)
                    {
                        to.Count = pond.Count;
                        to.Growth = 0;
                        pond.Count = 0;
                    }
                }
                if (pond.Count > 0 && pond.Food < .05 && _data.Day % 3 == 0 && (pond.Count > 2 || Total(HerdKind.Beaver) > 4)) pond.Count = pond.Count > 2 ? pond.Count - 1 : 0;
                if (pond.Count >= 5 && pond.Growth++ >= 8)
                {
                    // 다 자란 둘이 새 둑을 쌓으러 떠남
                    HabitatEntry to = FindEmpty(HerdKind.Beaver, pond, other => other.Food > .6);
                    if (to == null) continue;
                    pond.Count -= 2;
                    to.Count = 2;
                    pond.Growth = to.Growth = 0;
                }
            }
        }
        #endregion
    }
}
