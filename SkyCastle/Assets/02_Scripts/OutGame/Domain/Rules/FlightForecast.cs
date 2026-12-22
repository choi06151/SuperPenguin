namespace SkyCastle.Domain
{
    /// <summary>지금 모양으로 발사하면 날갯짓 없이 어디까지 가는지.</summary>
    public readonly struct FlightForecast
    {
        public FlightForecast(double distance, double height, bool fallsFromLoop)
        {
            Distance = distance;
            Height = height;
            FallsFromLoop = fallsFromLoop;
        }

        public double Distance { get; }
        public double Height { get; }
        /// <summary>속력이 모자라 루프에서 떨어진다.</summary>
        public bool FallsFromLoop { get; }
    }
}
