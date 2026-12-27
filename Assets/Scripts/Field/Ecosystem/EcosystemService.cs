using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>섬 생태계 캡슐 (MonoBehaviour 아님. 전초기지·현장 상태가 만듦): 판 데이터와 섬의 사는 자리를 받아, 새 게임이면 첫날 사는 자리를 뽑고, 하루에 한 번 자리마다 몇 마리가 사는지 셈 (먹고 굶고 늘고 옮겨 가고, 고블린과 오크가 땅을 차지하고, 늪의 슬라임이 모여 퀸이 태어남). 잡으면 그 자리의 수가 줆. 셈법은 기획 계산 모형(sim.js)을 그대로 옮긴 것이라 난수를 뽑는 차례까지 같음: 수치를 고칠 때는 모형에서 먼저 맞추고 옮김. 거리는 모형 단위 (88 = 1km)</summary>
    public sealed partial class EcosystemService
    {
        /// <summary>1km가 모형 단위로 얼마인지</summary>
        const double Km = 88;

        /// <summary>하루에 비가 올 확률</summary>
        const double RainChance = .25;

        /// <summary>비가 온 날 풀·이끼·슬라임이 자라는 배수</summary>
        const double WetGrowth = 1.5;

        /// <summary>생태계 판 데이터</summary>
        readonly EcosystemEntry _data;

        /// <summary>섬의 사는 자리</summary>
        readonly EcosystemSO _map;

        /// <summary>자리 id → 사는 자리 (수만 세는 자리는 없음)</summary>
        readonly Dictionary<string, HabitatEntry> _byId = new(StringComparer.Ordinal);

        /// <summary>그날 풀·이끼·슬라임이 자라는 배수</summary>
        double Wet => _data.Rain ? WetGrowth : 1;

        #region EcosystemService - 판 데이터와 섬의 사는 자리, 난수 씨앗을 받음. 새 게임이면 그 씨앗으로 첫날 사는 자리를 뽑음
        /// <param name="data">생태계 판 데이터</param>
        /// <param name="map">섬의 사는 자리</param>
        /// <param name="seed">난수 씨앗 (새 게임일 때만 씀)</param>
        public EcosystemService(EcosystemEntry data, EcosystemSO map, uint seed)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _map = map != null ? map : throw new ArgumentNullException(nameof(map));
            if (_data.Day == 0) Create(seed);
            else Remember();
        }
        #endregion

        #region CountTo - 안 센 날을 하루씩 셈 (들어올 때, 하루가 지날 때, 자고 일어날 때. 이미 센 날이면 아무 일 없음)
        /// <param name="day">오늘</param>
        public void CountTo(int day)
        {
            while (_data.Day < day) PassDay();
        }
        #endregion

        #region CountAt - 그 자리에 몇 마리가 사는지 (모르는 자리면 0)
        /// <param name="id">자리 id</param>
        public int CountAt(string id) => Look(id).Count;
        #endregion

        #region Look - 그 자리의 지금 모습 (모르는 자리면 IsKnown이 꺼짐)
        /// <param name="id">자리 id</param>
        public HabitatSpec Look(string id) => _byId.TryGetValue(id, out HabitatEntry site) ? new HabitatSpec(site.Kind, site.Count, StageAt(site), site.HasChief || site.HasQueen, site.Ruined, (float)site.Web) : default;
        #endregion

        #region StageAt - 그 자리 무리의 단계: 고블린 동굴은 그 동굴에 사는 수로 (족장이 있으면 수가 줄어도 부족), 오크는 섬의 오크를 다 더한 수로 정함. 나머지 종은 0
        /// <param name="site">사는 자리</param>
        int StageAt(HabitatEntry site) => site.Kind switch
        {
            HerdKind.Goblin => Math.Max(StageOf(site.Count), site.HasChief ? TribeStage : 0),
            HerdKind.Orc => _data.OrcStage,
            _ => 0,
        };
        #endregion

        #region Step - 하루를 셈 (난수를 뽑는 차례가 모형과 같아야 하니 차례를 바꾸지 않음)
        void Step()
        {
            _data.Day++;
            Flee();
            _data.Rain = Next() < RainChance;
            Rot();
            foreach (GrazerEntry grazer in Grazers) Graze(grazer);
            BuildDams();
            HuntWolves();
            GrowOrcs();
            GrowOwlbears();
            GrowLeopards();
            GrowGoblins();
            BuildPosts();
            Fight();
            GrowWyverns();
            GrowEagles();
            GrowHarpies();
            GrowBats();
            GrowDucks();
            GrowPortalBeasts();
            GrowSpiders();
            GrowSlimes();
            SpreadPortals();
            GrowGrove();
            Return();
        }
        #endregion

        #region Remember - 자리 id로 바로 찾게 모아 둠
        void Remember()
        {
            _byId.Clear();
            foreach (HerdKind kind in Enum.GetValues(typeof(HerdKind)))
                foreach (HabitatEntry site in _data.Of(kind))
                    if (site.Id.Length > 0) _byId[site.Id] = site;
        }
        #endregion

        #region Next - 다음 난수 (0 이상 1 미만. 모형과 같은 mulberry32)
        double Next()
        {
            unchecked
            {
                _data.RandomState += 0x6D2B79F5u;
                // 섞는 값
                uint t = _data.RandomState;
                t = (t ^ (t >> 15)) * (1u | t);
                t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
        #endregion

        #region RoundByLuck - 소수점 아래만큼의 확률로 올림 (난수 하나)
        /// <param name="value">0 이상</param>
        int RoundByLuck(double value) => (int)Math.Floor(value) + (Next() < value % 1 ? 1 : 0);
        #endregion

        #region Round - 반올림 (.5는 올림. 모형과 같게)
        /// <param name="value">값</param>
        static int Round(double value) => (int)Math.Floor(value + .5);
        #endregion

        #region Clamp - 0과 1 사이로 자름
        /// <param name="value">값</param>
        static double Clamp(double value) => Math.Max(0, Math.Min(1, value));
        #endregion

        #region Distance - 두 자리 사이 거리 (모형 단위)
        /// <param name="a">자리</param>
        /// <param name="b">자리</param>
        static double Distance(HabitatEntry a, HabitatEntry b) => Distance(a, b.X, b.Y);
        #endregion

        #region Distance - 자리와 점 사이 거리 (모형 단위)
        /// <param name="a">자리</param>
        /// <param name="x">점의 동쪽 자리</param>
        /// <param name="y">점의 북쪽 자리</param>
        static double Distance(HabitatEntry a, double x, double y) => Math.Sqrt((a.X - x) * (a.X - x) + (a.Y - y) * (a.Y - y));
        #endregion

        #region Total - 그 종이 섬에 몇 마리인지 (슬라임은 늪에 모인 것까지)
        /// <param name="kind">종</param>
        int Total(HerdKind kind)
        {
            // 더한 수
            int total = kind == HerdKind.Slime ? Total(HerdKind.Swarm) : 0;
            foreach (HabitatEntry site in _data.Of(kind)) total += site.Count;
            return total;
        }
        #endregion

        #region Least - 조건에 맞는 자리 가운데 값이 가장 작은 것 (같으면 앞의 것. 없으면 null)
        /// <param name="sites">볼 자리</param>
        /// <param name="fits">조건</param>
        /// <param name="value">견줄 값</param>
        static HabitatEntry Least<T>(IEnumerable<HabitatEntry> sites, Func<HabitatEntry, bool> fits, Func<HabitatEntry, T> value) where T : IComparable<T>
        {
            // 지금까지 가장 작은 자리와 그 값
            HabitatEntry best = null;
            T bestValue = default;
            foreach (HabitatEntry site in sites)
            {
                if (!fits(site)) continue;
                // 이 자리의 값
                T next = value(site);
                if (best != null && next.CompareTo(bestValue) >= 0) continue;
                best = site;
                bestValue = next;
            }
            return best;
        }
        #endregion

        #region FindEmpty - 그 종이 새로 살 수 있는 빈자리 가운데 가장 가까운 것 (차지당한 땅과 굶은 늑대만 가는 곳은 뺌. 없으면 null)
        /// <param name="kind">종</param>
        /// <param name="near">어디에서 가까운지</param>
        /// <param name="fits">더 볼 조건 (없으면 null)</param>
        HabitatEntry FindEmpty(HerdKind kind, HabitatEntry near, Func<HabitatEntry, bool> fits = null) =>
            Least(_data.Of(kind), site => site.Count == 0 && !site.Shut && !site.Site.Has(HabitatTraits.Low) && (fits == null || fits(site)), site => Distance(site, near));
        #endregion

        #region Settle - 빈자리에 새 무리가 자리 잡음 (자라던 만큼, 굶은 만큼은 처음부터)
        /// <param name="site">빈자리</param>
        /// <param name="count">몇 마리</param>
        static void Settle(HabitatEntry site, int count)
        {
            site.Count = count;
            site.Growth = site.Hunger = site.Debt = 0;
            site.Ruined = false;
        }
        #endregion
    }
}
