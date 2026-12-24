namespace SkyCastle.Domain
{
    /// <summary>날아가는 동안 펭귄에게 작용하는 힘. 업그레이드 레벨에서 정해진다.</summary>
    public readonly struct FlightPhysics
    {
        public FlightPhysics(double airGravityScale, double glide, double windPower, double jetPower, int jetCount)
        {
            AirGravityScale = airGravityScale;
            Glide = glide;
            WindPower = windPower;
            JetPower = jetPower;
            JetCount = jetCount;
        }

        /// <summary>공중에서 중력에 곱하는 값. 날개가 클수록 작아져 천천히 떨어진다.</summary>
        public double AirGravityScale { get; }

        /// <summary>떨어지는 동안 중력을 한 번 더 나누는 값(1 이상). 클수록 꼭대기에서부터 길게 활공한다.</summary>
        public double Glide { get; }

        /// <summary>45도로 발사해 바람 없이 떠 있을 시간 동안 순풍이 앞으로 더해 주는 속력. 발사 속력에 대한 비율이다.</summary>
        public double WindPower { get; }

        /// <summary>제트 팩이 한 번 불을 뿜을 때 얻는 속력. 발사 속력에 대한 비율이고, 발사한 방향으로 민다.</summary>
        public double JetPower { get; }

        /// <summary>한 비행에서 불을 뿜는 횟수. 떨어지기 시작할 때마다 한 번씩 쓴다.</summary>
        public int JetCount { get; }

        /// <summary>풍선처럼 이번 비행에만 붙은 힘으로 더 천천히 떨어진다. lift가 1이면 중력이 절반이다.</summary>
        public FlightPhysics Lighter(double lift) =>
            new FlightPhysics(AirGravityScale / (1 + lift), Glide, WindPower, JetPower, JetCount);

        /// <summary>날개가 활공해 주지 않았다면.</summary>
        public FlightPhysics WithoutGlide() => new FlightPhysics(AirGravityScale, 1, WindPower, JetPower, JetCount);
    }
}
