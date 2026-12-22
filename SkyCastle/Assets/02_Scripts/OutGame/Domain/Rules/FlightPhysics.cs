namespace SkyCastle.Domain
{
    /// <summary>날아가는 동안 펭귄에게 작용하는 힘. 업그레이드 레벨에서 정해진다.</summary>
    public readonly struct FlightPhysics
    {
        public FlightPhysics(double airGravityScale, double tailwindAccel, double jetAccel, double jetSeconds)
        {
            AirGravityScale = airGravityScale;
            TailwindAccel = tailwindAccel;
            JetAccel = jetAccel;
            JetSeconds = jetSeconds;
        }

        /// <summary>공중에서 중력에 곱하는 값. 날개가 클수록 작아져 천천히 떨어진다.</summary>
        public double AirGravityScale { get; }

        /// <summary>뒤에서 미는 바람이 주는 가속도(m/s²). 날아가는 내내 앞쪽으로 작용한다.</summary>
        public double TailwindAccel { get; }

        /// <summary>제트 팩이 진행 방향으로 미는 가속도(m/s²).</summary>
        public double JetAccel { get; }

        /// <summary>제트 팩이 불을 뿜는 시간(초). 발사 직후부터.</summary>
        public double JetSeconds { get; }
    }
}
