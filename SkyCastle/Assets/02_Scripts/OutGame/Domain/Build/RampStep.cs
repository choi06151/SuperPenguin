namespace SkyCastle.Domain
{
    /// <summary>점프대 조각 하나의 모양과 장점. 장점은 조각 종류마다 하나뿐이고 나머지는 0이다.</summary>
    public readonly struct RampStep
    {
        public RampStep(float angle, double speedGain, double liftGain, double partGain, double moneyGain, RampCombo combo)
        {
            Angle = angle;
            SpeedGain = speedGain;
            LiftGain = liftGain;
            PartGain = partGain;
            MoneyGain = moneyGain;
            Combo = combo;
        }

        /// <summary>경사각(도). 위쪽이 +, 360 이상이면 한 바퀴 도는 루프.</summary>
        public float Angle { get; }
        /// <summary>내리막: 지나면 속력이 (1+값)배가 된다.</summary>
        public double SpeedGain { get; }
        /// <summary>오르막: 날아갈 때 위로 뜨는 힘이 커진다. 스프링과 같은 단위.</summary>
        public double LiftGain { get; }
        /// <summary>평평한 판: 여기 붙인 파츠의 효과가 (1+값)배가 된다.</summary>
        public double PartGain { get; }
        /// <summary>루프: 돌면 기본 돈에 더해지는 비율.</summary>
        public double MoneyGain { get; }
        public RampCombo Combo { get; }
    }
}
