using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 먹고 굶기: 사냥할 곳 찾기, 사냥, 시체 먹기, 배부른 만큼 늘고 굶은 만큼 줄기
    public sealed partial class EcosystemService
    {
        /// <summary>시체가 남는 날 (일)</summary>
        const int CarcassDays = 3;

        /// <summary>이보다 적게 남은 시체는 치움</summary>
        const double CarcassLeft = .02;

        /// <summary>한 번에 이만큼까지만 사냥</summary>
        const int MaxHunts = 6;

        /// <summary>배가 이만큼 차야 새끼를 침 (0~1). 모자라면 굶기 시작</summary>
        const double WellFed = .6;

        /// <summary>쓰러진 것의 이만큼이 시체로 남음 (나머지는 잡은 쪽이 먹음)</summary>
        const double CarcassShare = .4;

        /// <summary>고블린이 이만큼 모이면 아무도 안 덤빔</summary>
        const int FearedGoblins = 16;

        /// <summary>사냥할 곳 하나 (한 번 사냥하는 동안만)</summary>
        sealed class PreyEntry
        {
            /// <summary>사는 자리</summary>
            public HabitatEntry Site;

            /// <summary>종</summary>
            public HerdKind Kind;

            /// <summary>고를 확률의 무게 (많고, 크고, 입맛에 맞을수록 큼)</summary>
            public double Weight;
        }

        #region Hidden - 그 종이 이만큼 남으면 더 못 잡음 (숨을 데가 있음)
        /// <param name="kind">종</param>
        static int Hidden(HerdKind kind) => kind switch
        {
            HerdKind.Rabbit or HerdKind.Deer or HerdKind.Goblin => 3,
            HerdKind.Goat => 4,
            HerdKind.Boar or HerdKind.Beaver => 2,
            HerdKind.Bat => 8,
            _ => 0,
        };
        #endregion

        #region Meat - 한 마리가 며칠 먹을거리인지 (사슴 = 1)
        /// <param name="kind">종</param>
        static double Meat(HerdKind kind) => kind switch
        {
            HerdKind.Rabbit => .25,
            HerdKind.Boar => 1.2,
            HerdKind.Beaver => .6,
            HerdKind.Goblin or HerdKind.GoblinPost => .5,
            HerdKind.Bat => .08,
            _ => 1,
        };
        #endregion

        #region FindPrey - 사냥할 수 있는 곳 (숨을 만큼만 남은 곳과 고블린이 많이 모인 곳은 뺌)
        /// <param name="hunter">사냥하는 쪽</param>
        /// <param name="reach">돌아다니는 거리</param>
        /// <param name="diet">먹는 종과 입맛 (이 차례로 봄)</param>
        List<PreyEntry> FindPrey(HabitatEntry hunter, double reach, (HerdKind Kind, double Taste)[] diet)
        {
            // 사냥할 곳
            var found = new List<PreyEntry>();
            foreach ((HerdKind kind, double taste) in diet)
                foreach (HabitatEntry site in _data.Of(kind))
                {
                    if (site == hunter || site.Count <= Hidden(kind) || Distance(site, hunter) >= reach) continue;
                    if (kind == HerdKind.Goblin && site.Count >= FearedGoblins) continue;
                    found.Add(new PreyEntry { Site = site, Kind = kind, Weight = (site.Count - Hidden(kind)) * Meat(kind) * taste });
                }
            return found;
        }
        #endregion

        #region Weigh - 사냥할 곳의 무게를 다 더함
        /// <param name="found">사냥할 곳</param>
        static double Weigh(List<PreyEntry> found)
        {
            // 더한 무게
            double sum = 0;
            foreach (PreyEntry prey in found) sum += prey.Weight;
            return sum;
        }
        #endregion

        #region Draw - 무게대로 한 곳을 뽑음 (난수 하나)
        /// <param name="found">사냥할 곳 (하나 이상)</param>
        /// <param name="sum">무게를 다 더한 것</param>
        PreyEntry Draw(List<PreyEntry> found, double sum)
        {
            // 남은 무게
            double left = Next() * sum;
            foreach (PreyEntry prey in found)
                if ((left -= prey.Weight) <= 0) return prey;
            return found[0];
        }
        #endregion

        #region Hunt - 둘레에서 사냥함: 먹이가 많을수록 잘 잡고, 모자란 만큼은 다음 날로 넘김. 필요한 것 가운데 얼마나 채웠는지 (0~1)
        /// <param name="hunter">사냥하는 쪽</param>
        /// <param name="reach">돌아다니는 거리</param>
        /// <param name="diet">먹는 종과 입맛</param>
        /// <param name="need">필요한 먹이</param>
        /// <param name="skill">둘레 먹이의 얼마만큼을 하루에 잡을 수 있는지</param>
        double Hunt(HabitatEntry hunter, double reach, (HerdKind Kind, double Taste)[] diet, double need, double skill)
        {
            List<PreyEntry> found = FindPrey(hunter, reach, diet);
            // 오늘 먹을 만큼
            double want = Math.Min(need, Weigh(found) * skill);
            hunter.Debt += want;
            for (int i = 0; i < MaxHunts && hunter.Debt > 0 && found.Count > 0; i++)
            {
                PreyEntry prey = Draw(found, Weigh(found));
                if (prey.Site.Count <= Hidden(prey.Kind)) break;
                prey.Site.Count--;
                hunter.Debt -= Meat(prey.Kind);
                prey.Weight = Math.Max(0, prey.Weight - Meat(prey.Kind));
                LeaveCarcass(prey.Site, Meat(prey.Kind) * CarcassShare);
            }
            return need == 0 ? 1 : want / need;
        }
        #endregion

        #region Feed - 사냥 없이 얻는 것으로 모자란 만큼을 사냥함. 얼마나 배부른지 (0~1)
        /// <param name="hunter">사냥하는 쪽</param>
        /// <param name="reach">돌아다니는 거리</param>
        /// <param name="diet">먹는 종과 입맛</param>
        /// <param name="need">필요한 먹이</param>
        /// <param name="gathered">사냥 없이 얻는 먹이</param>
        /// <param name="skill">둘레 먹이의 얼마만큼을 하루에 잡을 수 있는지</param>
        double Feed(HabitatEntry hunter, double reach, (HerdKind Kind, double Taste)[] diet, double need, double gathered, double skill) =>
            gathered >= need ? 1 : (gathered + Hunt(hunter, reach, diet, need - gathered, skill) * (need - gathered)) / need;
        #endregion

        #region Scavenge - 둘레의 시체를 먹음. 먹은 양
        /// <param name="eater">먹는 쪽</param>
        /// <param name="reach">돌아다니는 거리</param>
        /// <param name="need">필요한 먹이</param>
        double Scavenge(HabitatEntry eater, double reach, double need)
        {
            // 먹은 양
            double got = 0;
            for (int i = 0; i < _data.Carcasses.Count; i++)
            {
                CarcassSpec carcass = _data.Carcasses[i];
                if (got >= need || carcass.Meat <= 0 || Distance(eater, carcass.X, carcass.Y) >= reach) continue;
                // 이 시체에서 먹는 양
                double bite = Math.Min(carcass.Meat, need - got);
                _data.Carcasses[i] = new CarcassSpec(carcass.X, carcass.Y, carcass.Day, carcass.Meat - bite, carcass.Unseen);
                got += bite;
            }
            return got;
        }
        #endregion

        #region LeaveCarcass - 그 자리 둘레에 시체를 남김 (난수 둘)
        /// <param name="site">쓰러진 쪽의 자리</param>
        /// <param name="meat">남은 양</param>
        /// <param name="lies">섬에 시체로 놓을지 (파티 눈앞에서 쓰러진 것은 벌써 누워 있고, 거미줄에 걸린 것은 거미가 다 먹어서 안 놓음)</param>
        void LeaveCarcass(HabitatEntry site, double meat, bool lies = true)
        {
            // 쓰러진 곳
            double x = site.X + (Next() - .5) * 26;
            double y = site.Y - (Next() - .5) * 14;
            _data.Carcasses.Add(new CarcassSpec(x, y, _data.Day, meat, lies ? site : null));
        }
        #endregion

        #region FindUnseen - 안 보는 데서 잡혀 아직 남은 시체: 살던 자리 id, 거기서 떨어진 거리(m), 쓰러진 날
        public IEnumerable<(string Id, Vector3 Offset, int Day)> FindUnseen()
        {
            foreach (CarcassSpec carcass in _data.Carcasses)
                if (carcass.Unseen != null)
                    yield return (carcass.Unseen.Id, new Vector3((float)(carcass.X - carcass.Unseen.X), 0f, (float)(carcass.Y - carcass.Unseen.Y)) * (float)(1000 / Km), carcass.Day);
        }
        #endregion

        #region Rot - 사흘이 지났거나 다 먹은 시체를 치움
        void Rot() => _data.Carcasses.RemoveAll(carcass => _data.Day - carcass.Day >= CarcassDays || carcass.Meat <= CarcassLeft);
        #endregion

        #region Live - 배부른 만큼 자라서 한 마리가 늘거나, 굶은 만큼 한 마리가 떠남
        /// <param name="herd">무리</param>
        /// <param name="fed">얼마나 배부른지 (0~1)</param>
        /// <param name="growDays">배부르면 며칠에 한 마리가 느는지</param>
        /// <param name="starveDays">굶으면 며칠에 한 마리가 떠나는지</param>
        /// <param name="cap">더는 안 늘어나는 수</param>
        /// <returns>는 수 (줄었으면 -1)</returns>
        static int Live(HabitatEntry herd, double fed, double growDays, double starveDays, int cap)
        {
            if (fed >= WellFed)
            {
                herd.Hunger = Math.Max(0, herd.Hunger - .5);
                herd.Growth += (fed - .6) / .4 / growDays;
                if (herd.Growth >= 1 && herd.Count < cap)
                {
                    herd.Count++;
                    herd.Growth = 0;
                    return 1;
                }
                herd.Growth = Math.Min(1, herd.Growth);
                return 0;
            }
            herd.Growth = 0;
            herd.Hunger += (.6 - fed) / .4 / starveDays;
            if (herd.Hunger < 1) return 0;
            herd.Count--;
            herd.Hunger = 0;
            return -1;
        }
        #endregion
    }
}
