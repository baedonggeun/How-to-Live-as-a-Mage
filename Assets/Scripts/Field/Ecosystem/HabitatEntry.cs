using System;

namespace Mage
{
    /// <summary>사는 자리 하나의 판 데이터: 몇 마리가 사는지와 종마다 쓰는 값 (EcosystemEntry가 들고 다님). EcosystemService만 만짐</summary>
    public sealed class HabitatEntry
    {
        /// <summary>자리 id (섬에 나타나는 무리를 찾는 이름. 수만 세는 자리면 빔)</summary>
        public string Id { get; }

        /// <summary>여기 사는 종 (산양 절벽에는 와이번과 독수리도 살아서 Site의 종과 다를 수 있음)</summary>
        public HerdKind Kind { get; }

        /// <summary>섬의 어느 자리인지</summary>
        public HabitatSiteEntry Site { get; }

        /// <summary>모형 단위 동쪽 자리</summary>
        public double X { get; }

        /// <summary>모형 단위 북쪽 자리</summary>
        public double Y { get; }

        /// <summary>몇 마리가 사는지</summary>
        public int Count { get; set; }

        /// <summary>한 마리가 느는 데 든 만큼 (다 차면 한 마리)</summary>
        public double Growth { get; set; }

        /// <summary>굶은 만큼 (다 차면 한 마리가 떠남)</summary>
        public double Hunger { get; set; }

        /// <summary>아직 안 잡은 먹이 (넘치면 사냥)</summary>
        public double Debt { get; set; }

        /// <summary>먹이: 풀(토끼·사슴·산양·멧돼지), 나무(비버), 이끼(퀸의 늪), 쌓아 둔 것(거미)</summary>
        public double Food { get; set; }

        /// <summary>고블린이나 오크가 차지한 땅이라 달아나는 중인지</summary>
        public bool Shut { get; set; }

        /// <summary>둑이 쌓인 만큼 (비버)</summary>
        public double Dam { get; set; }

        /// <summary>연못이 마른 자리에 풀이 잘 자라는 만큼 (비버)</summary>
        public double Soil { get; set; }

        /// <summary>거미줄을 친 만큼 (거미)</summary>
        public double Web { get; set; }

        /// <summary>더는 안 늘어나는 수 (고블린)</summary>
        public int Cap { get; set; }

        /// <summary>왕을 잃고 새 왕을 기다리는지 (고블린)</summary>
        public bool Kingless { get; set; }

        /// <summary>족장이 있는지 (고블린. 부족이 되면 서고, 수가 줄어도 잡을 때까지 남음. 수를 세는 데는 안 씀)</summary>
        public bool HasChief { get; set; }

        /// <summary>불탄 자리인지 (고블린 초소, 오크 야영지)</summary>
        public bool Ruined { get; set; }

        /// <summary>퀸이 태어났는지 (퀸의 늪)</summary>
        public bool HasQueen { get; set; }

        /// <summary>이끼가 바닥나 흩어지는 중인지 (퀸의 늪)</summary>
        public bool Thin { get; set; }

        /// <summary>남은 날: 다시 모이기까지(퀸의 늪), 새로 깨어나기까지 센 날(드라이어드)</summary>
        public int Rest { get; set; }

        #region HabitatEntry - 자리 id, 종, 섬의 자리, 모형 단위, 첫날 수를 받음
        /// <param name="id">자리 id (수만 세면 빔)</param>
        /// <param name="kind">여기 사는 종</param>
        /// <param name="site">섬의 어느 자리인지</param>
        /// <param name="unit">1km가 모형 단위로 얼마인지</param>
        /// <param name="count">첫날 수</param>
        public HabitatEntry(string id, HerdKind kind, HabitatSiteEntry site, double unit, int count)
        {
            Id = id ?? string.Empty;
            Kind = kind;
            Site = site ?? throw new ArgumentNullException(nameof(site));
            X = site.East * unit;
            Y = site.North * unit;
            Count = count;
        }
        #endregion

        #region Copy - 지금 값 그대로 하나 더 만듦 (하루를 세기 전의 모습)
        public HabitatEntry Copy() => (HabitatEntry)MemberwiseClone();
        #endregion
    }
}
