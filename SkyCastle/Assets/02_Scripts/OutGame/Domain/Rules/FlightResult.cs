namespace SkyCastle.Domain
{
    /// <summary>한 번의 비행으로 얻은 것.</summary>
    public readonly struct FlightResult
    {
        public FlightResult(FlightReport report, double money, double trickMoney, double landingMoney, double skyMoney, double goldMoney,
            bool isBest)
        {
            Report = report;
            Money = money;
            TrickMoney = trickMoney;
            LandingMoney = landingMoney;
            SkyMoney = skyMoney;
            GoldMoney = goldMoney;
            IsBest = isBest;
        }

        public FlightReport Report { get; }
        /// <summary>이번 비행으로 번 돈 전부.</summary>
        public double Money { get; }
        /// <summary>그중 묘기(회전, 360도 루프)로 번 돈.</summary>
        public double TrickMoney { get; }
        /// <summary>그중 기물에 꽂혀서 번 돈.</summary>
        public double LandingMoney { get; }
        /// <summary>그중 하늘에서 주운 것으로 번 돈.</summary>
        public double SkyMoney { get; }
        /// <summary>그중 복주머니 강화로 더 번 돈.</summary>
        public double GoldMoney { get; }
        /// <summary>최고 거리를 새로 세웠다.</summary>
        public bool IsBest { get; }
    }
}
