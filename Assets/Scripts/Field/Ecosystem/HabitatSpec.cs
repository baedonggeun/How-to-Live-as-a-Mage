namespace Mage
{
    /// <summary>사는 자리 하나의 지금 모습 (생태계 캡슐이 묻는 대로 만들어 줌)</summary>
    public readonly struct HabitatSpec
    {
        /// <summary>생태계가 아는 자리인지 (모르는 자리면 나머지는 다 빔)</summary>
        public bool IsKnown { get; }

        /// <summary>여기 사는 종</summary>
        public HerdKind Kind { get; }

        /// <summary>몇 마리가 사는지</summary>
        public int Count { get; }

        /// <summary>무리의 단계 (고블린 동굴: 무리 0·큰 무리 1·부족 2·왕국 3, 오크: 야영지 0·부락 1·군락 2, 나머지 0)</summary>
        public int Stage { get; }

        /// <summary>우두머리가 있는지 (고블린 족장, 늪의 퀸)</summary>
        public bool HasLeader { get; }

        /// <summary>불탄 자리인지 (부순 초소와 야영지. 누가 다시 살면 꺼짐)</summary>
        public bool IsRuined { get; }

        /// <summary>거미줄을 친 만큼 (0~1, 거미굴만)</summary>
        public float Web { get; }

        #region HabitatSpec - 아는 자리의 종과 수, 단계, 우두머리가 있는지, 불탔는지, 거미줄을 친 만큼을 받음
        /// <param name="kind">여기 사는 종</param>
        /// <param name="count">몇 마리가 사는지</param>
        /// <param name="stage">무리의 단계</param>
        /// <param name="hasLeader">우두머리가 있는지</param>
        /// <param name="isRuined">불탄 자리인지</param>
        /// <param name="web">거미줄을 친 만큼 (0~1)</param>
        public HabitatSpec(HerdKind kind, int count, int stage = 0, bool hasLeader = false, bool isRuined = false, float web = 0f)
        {
            IsKnown = true;
            Kind = kind;
            Count = count;
            Stage = stage;
            HasLeader = hasLeader;
            IsRuined = isRuined;
            Web = web;
        }
        #endregion
    }
}
