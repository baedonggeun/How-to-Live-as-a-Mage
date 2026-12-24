using System;
using System.Collections.Generic;
using System.Linq;

namespace Mage
{
    // 다시 생기기: 섬에서 거의 없어진 종은 며칠 뒤 사는 자리에 다시 생김 (차원문에서 나오는 종은 자기 차원문에서)
    public sealed partial class EcosystemService
    {
        #region Return - 종마다 거의 없어진 채로 며칠이 지났는지 세고, 날이 차면 다시 생김 (난수를 뽑는 차례가 모형과 같음)
        void Return()
        {
            Return(HerdKind.Rabbit, 10, 4, () => Lushest(HerdKind.Rabbit), 6);
            Return(HerdKind.Deer, 9, 5, () => Lushest(HerdKind.Deer), 4);
            Return(HerdKind.Goat, 8, 8, () => Lushest(HerdKind.Goat), 4);
            Return(HerdKind.Beaver, 2, 8, () => Lushest(HerdKind.Beaver), 2);
            Return(HerdKind.Boar, 3, 6, () => Lushest(HerdKind.Boar), 4);
            Return(HerdKind.Wolf, 4, 6, () => Fewest(HerdKind.Wolf), 3);
            Return(HerdKind.Leopard, 1, 20, () => FirstEmpty(HerdKind.Leopard), 1);
            Return(HerdKind.Goblin, 3, 7, RandomCave, 5);
            Return(HerdKind.Orc, 5, 10, () => Fewest(HerdKind.Orc), 5);
            Return(HerdKind.Spider, 3, 8, () => Fewest(HerdKind.Spider), SpiderSettlers);
            Return(HerdKind.Slime, 4, 6, () => _data.Of(HerdKind.Slime)[4], 4);
            Return(HerdKind.Owlbear, 1, 25, () => FirstEmpty(HerdKind.Owlbear), 1);
            Return(HerdKind.Eagle, 1, 12, () => _data.Of(HerdKind.Eagle).Find(site => site.Count == 0 && !IsWyvernCliff(site)) ?? _data.Of(HerdKind.Eagle)[0], 2);
            Return(HerdKind.Bat, 4, 6, () => _data.Of(HerdKind.Bat)[0], 8);
            Return(HerdKind.Harpy, 2, 9, () => _data.Of(HerdKind.Harpy).Find(site => !IsNearWyvern(site)) ?? _data.Of(HerdKind.Harpy)[2], 3);
            Return(HerdKind.Wyvern, 1, 30, () => _data.Of(HerdKind.Wyvern)[0], 1);
            Return(HerdKind.CrystalWorm, 1, 12, () => _data.Of(HerdKind.CrystalWorm)[0], 1);
            Return(HerdKind.Salamander, 1, 12, () => _data.Of(HerdKind.Salamander)[0], 1);
        }
        #endregion

        #region Return - 종 하나: 섬에 이만큼도 안 남은 날이 이어지면 다시 생김 (갈 자리가 없으면 다음 날 다시 봄)
        /// <param name="kind">종</param>
        /// <param name="enough">이만큼 남아 있으면 그대로 둠</param>
        /// <param name="days">며칠 뒤에</param>
        /// <param name="pick">어디에 (날이 찬 날만 부름)</param>
        /// <param name="count">몇 마리</param>
        void Return(HerdKind kind, int enough, int days, Func<HabitatEntry> pick, int count)
        {
            if (Total(kind) >= enough)
            {
                _data.ScarceDays[(int)kind] = 0;
                return;
            }
            if (++_data.ScarceDays[(int)kind] < days) return;
            // 다시 생길 자리
            HabitatEntry to = pick();
            if (to == null) return;
            if (kind == HerdKind.Spider) SettleSpiders(to, to.Count + count);
            else Settle(to, to.Count + count);
            _data.ScarceDays[(int)kind] = 0;
        }
        #endregion

        #region Lushest - 먹이가 가장 많은 자리 (차지당한 땅은 뺌)
        /// <param name="kind">종</param>
        HabitatEntry Lushest(HerdKind kind) => Least(_data.Of(kind), site => !site.Shut, site => -site.Food);
        #endregion

        #region Fewest - 가장 적게 사는 자리 (차지당한 땅, 굶은 늑대만 가는 곳, 부락부터 여는 야영지는 뺌)
        /// <param name="kind">종</param>
        HabitatEntry Fewest(HerdKind kind) => Least(_data.Of(kind), site => !site.Shut && !site.Site.Has(HabitatTraits.Low | HabitatTraits.Late), site => site.Count);
        #endregion

        #region FirstEmpty - 첫 빈자리 (차지당한 땅은 뺌)
        /// <param name="kind">종</param>
        HabitatEntry FirstEmpty(HerdKind kind) => _data.Of(kind).Find(site => !site.Shut && site.Count == 0);
        #endregion

        #region RandomCave - 빈 고블린 동굴 가운데 아무 곳 (다 차 있으면 정문 동굴)
        HabitatEntry RandomCave()
        {
            // 빈 동굴
            List<HabitatEntry> empty = _data.Of(HerdKind.Goblin).Where(cave => cave.Count == 0).ToList();
            int pick = (int)Math.Floor(Next() * empty.Count);
            return pick < empty.Count ? empty[pick] : _data.Of(HerdKind.Goblin)[0];
        }
        #endregion
    }
}
