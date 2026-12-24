namespace SkyCastle.InGame
{
    /// <summary>한 번에 이어진 내리막.</summary>
    public readonly struct RampDrop
    {
        public RampDrop(int point, double gain, double total)
        {
            Point = point;
            Gain = gain;
            Total = total;
        }

        /// <summary>다 내려온 점의 번호.</summary>
        public int Point { get; }
        /// <summary>내려오는 동안 속력이 몇 배가 되었는가.</summary>
        public double Gain { get; }
        /// <summary>점프대에 들어선 뒤 여기까지 속력이 몇 배가 되었는가.</summary>
        public double Total { get; }
    }
}
