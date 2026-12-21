namespace SkyCastle.Domain
{
    public readonly struct FlightResult
    {
        public FlightResult(long distance, long money, bool isBest, bool escaped)
        {
            Distance = distance;
            Money = money;
            IsBest = isBest;
            Escaped = escaped;
        }

        public long Distance { get; }
        public long Money { get; }
        public bool IsBest { get; }
        /// <summary>마지막 구간(은하계 탈출)에 닿았는가.</summary>
        public bool Escaped { get; }
    }
}
