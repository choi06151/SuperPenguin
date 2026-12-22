using System;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 한 번의 비행. 날갯짓을 할 때마다 그 순간부터의 경로를 다시 계산한다.
    /// 날갯짓 한 번의 힘은 이 비행의 원래 크기(날갯짓이 없을 때의 평균 전진 속력과 떨어지는 속력)에 비례하므로,
    /// 15m를 날 때나 우주로 날 때나 같은 비율로 도움이 된다.
    /// </summary>
    public sealed class Flight
    {
        private const double MinHeight = 1e-6; // 땅에 닿은 순간에 날갯짓해도 다시 뜰 수 있게 한다

        private readonly double _gravity;
        private readonly FlightPhysics _physics;
        private readonly double _forward;
        private readonly double _upward;
        private double _reached;

        public Flight(FlightState launch, double gravity, FlightPhysics physics)
        {
            _gravity = gravity;
            _physics = physics;
            Path = FlightSimulator.Simulate(launch, gravity, physics);
            var duration = Math.Max(1e-3, Path.EndTime);
            _forward = Path.Range / duration;
            _upward = gravity * physics.AirGravityScale * duration / 2;
            Peak = Path.Peak;
        }

        /// <summary>지금 상태로 땅에 닿을 때까지의 경로.</summary>
        public FlightTrajectory Path { get; private set; }

        /// <summary>날갯짓한 횟수.</summary>
        public int Flaps { get; private set; }

        /// <summary>비행 전체에서 가장 높이 올라가는 높이(m).</summary>
        public double Peak { get; private set; }

        /// <summary>시각 time에 날갯짓한다. power는 이 비행의 원래 속력에 대한 비율이다.</summary>
        public void Flap(double time, double power)
        {
            Push(time, power, power);
            Flaps++;
        }

        /// <summary>시각 time에 앞과 위로 민다. 힘은 이 비행의 원래 속력에 대한 비율이다.</summary>
        public void Push(double time, double forward, double upward)
        {
            var now = Leave(time);
            var next = new FlightState(now.Time, now.X, Math.Max(MinHeight, now.Y),
                now.VelocityX + forward * _forward, now.VelocityY + upward * _upward);
            Restart(next);
        }

        /// <summary>시각 time에 부딪혀 느려진다. 앞쪽과 위쪽 속력을 ratio만큼 잃고, 내려가던 중이면 그만큼 더 빨리 떨어진다.</summary>
        public void Slow(double time, double ratio)
        {
            var now = Leave(time);
            Restart(new FlightState(now.Time, now.X, Math.Max(MinHeight, now.Y),
                now.VelocityX * (1 - ratio), now.VelocityY - Math.Abs(now.VelocityY) * ratio));
        }

        private FlightState Leave(double time)
        {
            _reached = Math.Max(_reached, Path.PeakUntil(time));
            return Path.StateAt(time);
        }

        private void Restart(FlightState next)
        {
            Path = FlightSimulator.Simulate(next, _gravity, _physics);
            Peak = Math.Max(_reached, Path.Peak);
        }
    }
}
