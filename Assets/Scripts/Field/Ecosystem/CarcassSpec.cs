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

        /// <summary>안 보는 데서 잡힌 것이 살던 자리 (섬에 그 종의 시체를 놓을 때 씀. 안 놓을 것이면 null: 눈앞에서 쓰러져 벌써 누워 있거나, 거미가 다 먹음)</summary>
        public HabitatEntry Unseen { get; }

        #region CarcassSpec - 자리, 쓰러진 날, 남은 양, 섬에 시체로 놓을 것이면 살던 자리를 받음
        /// <param name="x">모형 단위 동쪽 자리</param>
        /// <param name="y">모형 단위 북쪽 자리</param>
        /// <param name="day">쓰러진 날</param>
        /// <param name="meat">남은 양</param>
        /// <param name="unseen">안 보는 데서 잡힌 것이 살던 자리 (섬에 안 놓을 것이면 null)</param>
        public CarcassSpec(double x, double y, int day, double meat, HabitatEntry unseen)
        {
            X = x;
            Y = y;
            Day = day;
            Meat = meat;
            Unseen = unseen;
        }
        #endregion
    }
}
