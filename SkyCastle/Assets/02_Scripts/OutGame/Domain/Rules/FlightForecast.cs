namespace SkyCastle.Domain
{
    /// <summary>지금 모양으로 발사하면 날갯짓 없이 어디까지 가는지.</summary>
    public readonly struct FlightForecast
    {
        public FlightForecast(double distance, double height, double rampGain, float exitAngle, PieceKind? fallsFrom)
        {
            Distance = distance;
            Height = height;
            RampGain = rampGain;
            ExitAngle = exitAngle;
            FallsFrom = fallsFrom;
        }

        public double Distance { get; }
        public double Height { get; }
        /// <summary>점프대 모양이 속력에 곱한 값. 점프대가 없으면 1.</summary>
        public double RampGain { get; }
        /// <summary>날아가는 각도(도). 위쪽이 +.</summary>
        public float ExitAngle { get; }
        /// <summary>속력이 모자라 떨어지는 조각(루프들이나 끊어진 다리). 안 떨어지면 null.</summary>
        public PieceKind? FallsFrom { get; }
    }
}
