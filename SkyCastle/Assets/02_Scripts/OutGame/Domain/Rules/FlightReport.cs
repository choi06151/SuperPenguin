namespace SkyCastle.Domain
{
    /// <summary>인게임이 비행을 마치고 알리는 기록. 돈은 FlightRules가 계산한다.</summary>
    public readonly struct FlightReport
    {
        public FlightReport(long distance, long height, long turns, int loops, double loopGain, double skyGain, string landmark)
        {
            Distance = distance;
            Height = height;
            Turns = turns;
            Loops = loops;
            LoopGain = loopGain;
            SkyGain = skyGain;
            Landmark = landmark;
        }

        /// <summary>땅에 꽂힌 곳까지의 수평 거리(m).</summary>
        public long Distance { get; }
        /// <summary>가장 높이 올라간 높이(m).</summary>
        public long Height { get; }
        /// <summary>회전 문 때문에 공중에서 돈 바퀴 수.</summary>
        public long Turns { get; }
        /// <summary>무사히 돈 360도 루프 수.</summary>
        public int Loops { get; }
        /// <summary>루프로 더 버는 비율(기본 돈 기준).</summary>
        public double LoopGain { get; }
        /// <summary>하늘에서 주운 것으로 더 버는 비율(기본 돈 기준).</summary>
        public double SkyGain { get; }
        /// <summary>꽂힌 기물의 이름. 맨땅에 꽂혔으면 null.</summary>
        public string Landmark { get; }
    }
}
