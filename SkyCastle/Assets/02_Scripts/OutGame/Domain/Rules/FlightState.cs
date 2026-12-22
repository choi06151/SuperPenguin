namespace SkyCastle.Domain
{
    /// <summary>날아가는 중 어느 한 순간의 펭귄. 날갯짓을 하면 여기서부터 경로를 다시 계산한다.</summary>
    public readonly struct FlightState
    {
        public FlightState(double time, double x, double y, double velocityX, double velocityY)
        {
            Time = time;
            X = x;
            Y = y;
            VelocityX = velocityX;
            VelocityY = velocityY;
        }

        /// <summary>발사한 뒤 지난 시간(초).</summary>
        public double Time { get; }
        public double X { get; }
        public double Y { get; }
        public double VelocityX { get; }
        public double VelocityY { get; }
    }
}
