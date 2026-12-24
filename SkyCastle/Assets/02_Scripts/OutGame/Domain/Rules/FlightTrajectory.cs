using System;
using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>시뮬레이션으로 얻은 비행 경로. x는 발사한 곳에서 잰 수평 거리, y는 땅에서 잰 높이다.</summary>
    public sealed class FlightTrajectory
    {
        private readonly IReadOnlyList<FlightState> _states;

        public FlightTrajectory(IReadOnlyList<FlightState> states)
        {
            _states = states;
            foreach (var state in states)
            {
                Peak = Math.Max(Peak, state.Y);
            }

            ApexTime = EndTime;
            foreach (var state in states)
            {
                if (state.VelocityY <= 0)
                {
                    ApexTime = state.Time;
                    break;
                }
            }
        }

        public FlightState Start => _states[0];

        private FlightState End => _states[_states.Count - 1];

        /// <summary>땅에 닿는 시각(발사 후 초).</summary>
        public double EndTime => End.Time;

        /// <summary>발사한 곳에서 땅에 박힌 곳까지의 수평 거리(m).</summary>
        public double Range => End.X;

        /// <summary>떨어지기 시작하는 시각(초).</summary>
        public double ApexTime { get; }

        /// <summary>이 경로에서 가장 높이 올라간 높이(m).</summary>
        public double Peak { get; }

        /// <summary>시각 time(초)의 위치와 속도.</summary>
        public FlightState StateAt(double time)
        {
            if (time <= Start.Time)
            {
                return Start;
            }

            if (time >= EndTime)
            {
                return End;
            }

            var index = IndexAfter(time);
            var a = _states[index - 1];
            var b = _states[index];
            var f = b.Time > a.Time ? (time - a.Time) / (b.Time - a.Time) : 0;
            return new FlightState(time, a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f,
                a.VelocityX + (b.VelocityX - a.VelocityX) * f, a.VelocityY + (b.VelocityY - a.VelocityY) * f);
        }

        /// <summary>시각 time까지 올라간 가장 높은 높이(m).</summary>
        public double PeakUntil(double time)
        {
            var peak = StateAt(time).Y;
            for (var i = 0; i < _states.Count && _states[i].Time <= time; i++)
            {
                peak = Math.Max(peak, _states[i].Y);
            }

            return peak;
        }

        /// <summary>time보다 뒤에 있는 첫 점의 번호.</summary>
        private int IndexAfter(double time)
        {
            var low = 1;
            var high = _states.Count - 1;
            while (low < high)
            {
                var middle = (low + high) / 2;
                if (_states[middle].Time < time)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            return low;
        }
    }
}
