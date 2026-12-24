using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>섬 생태계 판 데이터 (RunEntry가 씬을 넘어 들고 다님): 자리마다 사는 수, 난수, 초소·왕·전쟁을 세는 날. EcosystemService만 만짐</summary>
    public sealed class EcosystemEntry
    {
        /// <summary>종마다 사는 자리</summary>
        readonly List<HabitatEntry>[] _habitats = new List<HabitatEntry>[Enum.GetValues(typeof(HerdKind)).Length];

        /// <summary>종마다 거의 없어진 채로 지난 날 (HerdKind 차례)</summary>
        public int[] ScarceDays { get; } = new int[Enum.GetValues(typeof(HerdKind)).Length];

        /// <summary>난수의 지금 값</summary>
        public uint RandomState { get; set; }

        /// <summary>마지막으로 센 날 (0이면 아직 첫날 자리를 안 뽑음)</summary>
        public int Day { get; set; }

        /// <summary>그날 비가 왔는지 (수를 셀 때만. 현장의 날씨와 따로)</summary>
        public bool Rain { get; set; }

        /// <summary>차원문마다 열린 후보 번호 (0~11)</summary>
        public int[] OpenCandidates { get; } = new int[4];

        /// <summary>차원문 번짐이 온 거리 (걸어서 1.7km = 1)</summary>
        public double Spread { get; set; }

        /// <summary>먹을 수 있는 시체</summary>
        public List<CarcassSpec> Carcasses { get; } = new();

        /// <summary>마지막 초소를 세운 뒤 지난 날</summary>
        public int PostDays { get; set; }

        /// <summary>새 왕이 서기까지 찬 만큼 (1이면 섬)</summary>
        public double KingProgress { get; set; }

        /// <summary>오크의 단계 (0 야영지, 1 부락, 2 군락)</summary>
        public int OrcStage { get; set; }

        /// <summary>다음 전쟁까지 남은 날</summary>
        public int WarRest { get; set; }

        #region Of - 그 종이 사는 자리
        /// <param name="kind">종</param>
        public List<HabitatEntry> Of(HerdKind kind) => _habitats[(int)kind] ??= new List<HabitatEntry>();
        #endregion

        #region Clear - 새 섬으로: 자리와 센 날을 다 비움
        public void Clear()
        {
            Array.Clear(_habitats, 0, _habitats.Length);
            Array.Clear(ScarceDays, 0, ScarceDays.Length);
            Carcasses.Clear();
            Day = PostDays = OrcStage = WarRest = 0;
            KingProgress = Spread = 0;
            Rain = false;
        }
        #endregion
    }
}
