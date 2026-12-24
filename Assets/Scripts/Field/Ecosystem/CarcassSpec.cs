namespace Mage
{
    /// <summary>수를 셀 때의 시체 하나 (굶은 짐승이 와서 먹음). 섬에 보이는 시체와 따로</summary>
    public readonly struct CarcassSpec
    {
        /// <summary>모형 단위 동쪽 자리</summary>
        public double X { get; }

        /// <summary>모형 단위 북쪽 자리</summary>
        public double Y { get; }

        /// <summary>쓰러진 날</summary>
        public int Day { get; }

        /// <summary>남은 양 (사슴 한 마리 = 1)</summary>
        public double Meat { get; }

        #region CarcassSpec - 자리, 쓰러진 날, 남은 양을 받음
        /// <param name="x">모형 단위 동쪽 자리</param>
        /// <param name="y">모형 단위 북쪽 자리</param>
        /// <param name="day">쓰러진 날</param>
        /// <param name="meat">남은 양</param>
        public CarcassSpec(double x, double y, int day, double meat)
        {
            X = x;
            Y = y;
            Day = day;
            Meat = meat;
        }
        #endregion
    }
}
