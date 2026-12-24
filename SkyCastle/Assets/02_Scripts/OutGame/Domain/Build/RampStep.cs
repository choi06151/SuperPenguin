namespace SkyCastle.Domain
{
    /// <summary>점프대 조각 하나의 모양. 속력은 조각이 아니라 이어진 모양(높이와 가파르기)이 정한다.</summary>
    public readonly struct RampStep
    {
        private RampStep(PieceKind kind, float angle, float stretch, double moneyGain, int loops)
        {
            Kind = kind;
            Angle = angle;
            Stretch = stretch;
            MoneyGain = moneyGain;
            Loops = loops;
        }

        public PieceKind Kind { get; }
        /// <summary>경사각(도). 위쪽이 +. 경사만 쓴다.</summary>
        public float Angle { get; }
        /// <summary>기본 조각의 몇 배로 긴가. 경사만 쓴다.</summary>
        public float Stretch { get; }
        /// <summary>특별한 조각: 무사히 지나면 기본 돈에 더해지는 비율.</summary>
        public double MoneyGain { get; }
        /// <summary>이 조각에서 도는 바퀴 수.</summary>
        public int Loops { get; }

        public static RampStep Slope(float angle, float stretch = 1) => new RampStep(PieceKind.Slope, angle, stretch, 0, 0);

        public static RampStep Special(PieceKind kind, double moneyGain, int loops = 0) => new RampStep(kind, 0, 1, moneyGain, loops);
    }
}
