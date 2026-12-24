using System;
using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 펭귄이 땅에 박힐 때까지를 단계별로 계산하는 물리 시뮬레이션.
    /// 중력과 뒤에서 미는 바람이 작용하고, 떨어지는 동안에는 날개가 중력을 덜어 준다. 속력이 아주 커질 수 있으므로 시간 간격은 비행 길이에 맞춰 잡고, 시간이 갈수록 넓힌다.
    /// </summary>
    public static class FlightSimulator
    {
        private const double MinStep = 0.004;
        private const double StepRatio = 0.004;
        private const double SpanRatio = 0.001;
        private const int MaxSteps = 40000;

        /// <summary>start에서 시작해 땅(y=0)에 닿을 때까지의 경로. wind는 앞으로 미는 가속도(m/s²).</summary>
        public static FlightTrajectory Simulate(FlightState start, double gravity, FlightPhysics physics, double wind)
        {
            var states = new List<FlightState> { start };
            double t = start.Time, x = start.X, y = start.Y, vx = start.VelocityX, vy = start.VelocityY;
            var g = gravity * physics.AirGravityScale;
            var span = (Math.Max(0, vy) + Math.Sqrt(vy * vy + 2 * g * y)) / g; // 바람과 활공이 없을 때 어림한 체공 시간
            var least = Math.Max(MinStep, span * SpanRatio);
            for (var step = 0; step < MaxSteps; step++)
            {
                var dt = Math.Max(least, t * StepRatio);
                vx += wind * dt;
                vy -= (vy > 0 ? g : g / physics.Glide) * dt;
                var ny = y + vy * dt;
                if (ny <= 0)
                {
                    var f = y > 0 ? y / (y - ny) : 0; // 땅에 닿은 순간으로 보정
                    states.Add(new FlightState(t + dt * f, x + vx * dt * f, 0, vx, vy));
                    return new FlightTrajectory(states);
                }

                t += dt;
                x += vx * dt;
                y = ny;
                states.Add(new FlightState(t, x, y, vx, vy));
            }

            states[states.Count - 1] = new FlightState(t, x, 0, vx, vy); // 너무 오래 떠 있으면 거기서 끝낸다
            return new FlightTrajectory(states);
        }
    }
}
