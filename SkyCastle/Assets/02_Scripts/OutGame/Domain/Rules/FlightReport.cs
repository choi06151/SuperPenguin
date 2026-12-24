namespace SkyCastle.Domain
{
    /// <summary>인게임이 비행을 마치고 알리는 기록. 돈은 RewardRules가 계산한다.</summary>
    public readonly struct FlightReport
    {
        public FlightReport(double distance, double height, double turns, int loops, double loopGain, double skyGain, double rampGain, string landmark, BoostMeters boosts)
        {
            Distance = distance;
            Height = height;
            Turns = turns;
            Loops = loops;
            LoopGain = loopGain;
            SkyGain = skyGain;
            RampGain = rampGain;
            Landmark = landmark;
            Boosts = boosts;
        }

        /// <summary>땅에 꽂힌 곳까지의 수평 거리(m).</summary>
        public double Distance { get; }
        /// <summary>가장 높이 올라간 높이(m).</summary>
        public double Height { get; }
        /// <summary>회전 문 때문에 공중에서 돈 바퀴 수.</summary>
        public double Turns { get; }
        /// <summary>무사히 돈 360도 루프 수.</summary>
        public int Loops { get; }
        /// <summary>점프대 모양이 속력에 곱한 값.</summary>
        public double RampGain { get; }
        /// <summary>루프·끊어진 다리·낙타등으로 더 버는 비율(기본 돈 기준).</summary>
        public double LoopGain { get; }
        /// <summary>하늘에서 주운 것으로 더 버는 비율(기본 돈 기준).</summary>
        public double SkyGain { get; }
        /// <summary>꽂힌 기물의 이름. 맨땅에 꽂혔으면 null.</summary>
        public string Landmark { get; }
        /// <summary>강화와 파츠 덕분에 더 간 거리.</summary>
        public BoostMeters Boosts { get; }
    }
}
