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

        #region HabitatSpec - 아는 자리의 종과 수를 받음
        /// <param name="kind">여기 사는 종</param>
        /// <param name="count">몇 마리가 사는지</param>
        public HabitatSpec(HerdKind kind, int count)
        {
            IsKnown = true;
            Kind = kind;
            Count = count;
        }
        #endregion
    }
}
