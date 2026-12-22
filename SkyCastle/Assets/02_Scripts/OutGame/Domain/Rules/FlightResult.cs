namespace SkyCastle.Domain
{
    /// <summary>한 번의 비행으로 얻은 것.</summary>
    public readonly struct FlightResult
    {
        public FlightResult(FlightReport report, long money, long trickMoney, long landingMoney, long skyMoney,
            bool isBestDistance, bool isBestHeight, bool escaped)
        {
            Report = report;
            Money = money;
            TrickMoney = trickMoney;
            LandingMoney = landingMoney;
            SkyMoney = skyMoney;
            IsBestDistance = isBestDistance;
            IsBestHeight = isBestHeight;
            Escaped = escaped;
        }

        public FlightReport Report { get; }
        /// <summary>이번 비행으로 번 돈 전부.</summary>
        public long Money { get; }
        /// <summary>그중 묘기(회전, 360도 루프)로 번 돈.</summary>
        public long TrickMoney { get; }
        /// <summary>그중 기물에 꽂혀서 번 돈.</summary>
        public long LandingMoney { get; }
        /// <summary>그중 하늘에서 주운 것으로 번 돈.</summary>
        public long SkyMoney { get; }
        public bool IsBestDistance { get; }
        public bool IsBestHeight { get; }
        /// <summary>이번 비행으로 높이와 거리가 둘 다 마지막 구간에 처음 닿았다(은하계 탈출).</summary>
        public bool Escaped { get; }
    }
}
