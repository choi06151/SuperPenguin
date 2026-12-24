using System;
using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 한 번의 비행. 날갯짓·제트 분사·구름 튕기기가 일어날 때마다 그 순간부터의 경로를 다시 계산한다.
    /// 날갯짓 한 번의 힘은 이 비행의 크기(평균 전진 속력과 떨어지는 속력)에 비례하므로,
    /// 15m를 날 때나 우주로 날 때나 같은 비율로 도움이 된다.
    /// </summary>
    public sealed class Flight
    {
        private const double MinHeight = 1e-6; // 땅에 닿은 순간에 날갯짓해도 다시 뜰 수 있게 한다
        private static readonly double Diagonal = Math.Sqrt(0.5);

        private readonly double _gravity;
        private readonly FlightPhysics _physics;
        private readonly IReadOnlyList<double> _bounces;
        private readonly FlightTrajectory _first;
        private readonly double _speed; // 발사 속력. 순풍과 제트의 힘은 여기에 비례한다
        private readonly double _wind;
        private readonly double _aim; // 발사한 방향(라디안). 제트가 이쪽으로 민다
        private double _forward;
        private double _upward;
        private double _reached;
        private int _jets;
        private int _bounced;

        /// <summary>bounces: 땅에 닿을 때마다 차례로 쓰는 구름. 떨어진 속력의 몇 배로 튀어 오르는가.</summary>
        public Flight(FlightState launch, double gravity, FlightPhysics physics, IReadOnlyList<double> bounces)
        {
            _gravity = gravity;
            _physics = physics;
            _bounces = bounces;
            _speed = Math.Sqrt(launch.VelocityX * launch.VelocityX + launch.VelocityY * launch.VelocityY);
            _aim = Math.Atan2(launch.VelocityY, launch.VelocityX);
            var calm = FlightSimulator.Simulate(launch, gravity, physics, 0);
            // 실제 체공 시간으로 나누면 낮게 쏠수록(시간이 0에 가까울수록) 바람이 끝없이 세진다. 그래서 45도로 쏘았을 때의 시간을 쓴다.
            var usual = _speed * Diagonal * (1 + Math.Sqrt(physics.Glide)) / (gravity * physics.AirGravityScale);
            // 앞을 향할수록 바람을 잘 받는다(45도에서 1배). 그래서 낮게 쏘면 멀리, 가파르게 쏘면 높이 간다.
            _wind = physics.WindPower * _speed / Math.Max(1e-3, usual) * 2 * Math.Cos(_aim) * Math.Cos(_aim);
            _first = Path = _wind > 0 ? FlightSimulator.Simulate(launch, gravity, physics, _wind) : calm;
            WindShare = Math.Max(0, 1 - calm.Range / Math.Max(1e-9, Path.Range));
            Peak = Path.Peak;
            Measure();
        }

        /// <summary>지금 상태로 땅에 닿을 때까지의 경로. 남은 제트 분사와 구름은 들어 있지 않다.</summary>
        public FlightTrajectory Path { get; private set; }

        /// <summary>날갯짓한 횟수.</summary>
        public int Flaps { get; private set; }

        /// <summary>비행 전체에서 가장 높이 올라가는 높이(m).</summary>
        public double Peak { get; private set; }

        /// <summary>제트 분사로 더 간 거리(m).</summary>
        public double JetMeters { get; private set; }

        /// <summary>구름에 튕겨 더 간 거리(m).</summary>
        public double CloudMeters { get; private set; }

        /// <summary>제트 팩이 아직 불을 뿜을 수 있는가. 땅을 향해 발사했으면 뿜지 않는다. 억지로 다시 띄우지 않는다.</summary>
        public bool HasJet => _aim >= 0 && _physics.JetPower > 0 && _jets < _physics.JetCount;

        /// <summary>시각 time에 날갯짓한다. power는 이 비행의 속력에 대한 비율이다.</summary>
        public void Flap(double time, double power)
        {
            Push(time, power, power);
            Flaps++;
        }

        /// <summary>시각 time에 앞과 위로 민다. 힘은 이 비행의 속력에 대한 비율이다.</summary>
        public void Push(double time, double forward, double upward) => Kick(time, forward * _forward, upward * _upward);

        /// <summary>시각 time에 부딪혀 느려진다. 앞쪽과 위쪽 속력을 ratio만큼 잃고, 내려가던 중이면 그만큼 더 빨리 떨어진다.</summary>
        public void Slow(double time, double ratio)
        {
            var now = Leave(time);
            Restart(new FlightState(now.Time, now.X, Math.Max(MinHeight, now.Y),
                now.VelocityX * (1 - ratio), now.VelocityY - Math.Abs(now.VelocityY) * ratio));
        }

        /// <summary>떨어지기 시작했으면 제트 팩이 불을 뿜는다. 뿜었으면 true이고, 늘어난 거리는 JetMeters에 더해진다.</summary>
        public bool TryJet(double time)
        {
            if (!HasJet || time < Path.ApexTime)
            {
                return false;
            }

            var before = Path.Range;
            var kick = _physics.JetPower * _speed;
            Kick(time, kick * Math.Cos(_aim), kick * Math.Sin(_aim));
            JetMeters += Path.Range - before;
            _jets++;
            Measure();
            return true;
        }

        /// <summary>땅에 닿은 순간 남은 구름이 있으면 튕겨 오른다. 튕겼으면 true이고, 늘어난 거리는 CloudMeters에 더해진다.</summary>
        public bool TryBounce()
        {
            if (_bounced >= _bounces.Count)
            {
                return false;
            }

            var before = Path.Range;
            var now = Leave(Path.EndTime);
            Restart(new FlightState(now.Time, now.X, MinHeight, now.VelocityX, Math.Abs(now.VelocityY) * _bounces[_bounced++]));
            CloudMeters += Path.Range - before;
            Measure();
            return true;
        }

        /// <summary>날갯짓 없이 끝까지 날려 보낸다. 예상 기록을 구할 때 쓴다.</summary>
        public void Finish()
        {
            while (TryJet(Path.ApexTime) || TryBounce())
            {
            }
        }

        /// <summary>순풍이 없었다면 줄었을 거리의 비율(0~1). 발사 직후의 경로로 잰다.</summary>
        public double WindShare { get; }

        /// <summary>활공하지 않았다면 줄었을 거리의 비율(0~1).</summary>
        public double GlideShare => _physics.Glide > 1
            ? Math.Max(0, 1 - FlightSimulator.Simulate(_first.Start, _gravity, _physics.WithoutGlide(), _wind).Range / Math.Max(1e-9, _first.Range))
            : 0;

        /// <summary>날갯짓의 기준이 되는 속력. 제트나 구름으로 비행이 커지면 같이 커진다.</summary>
        private void Measure()
        {
            var start = Path.Start;
            _forward = Math.Max(_forward, (Path.Range - start.X) / Math.Max(1e-3, Path.EndTime - start.Time));
            _upward = Math.Max(_upward, Math.Sqrt(2 * _gravity * _physics.AirGravityScale * Path.Peak));
        }

        private void Kick(double time, double forward, double upward)
        {
            var now = Leave(time);
            Restart(new FlightState(now.Time, now.X, Math.Max(MinHeight, now.Y), now.VelocityX + forward, now.VelocityY + upward));
        }

        private FlightState Leave(double time)
        {
            _reached = Math.Max(_reached, Path.PeakUntil(time));
            return Path.StateAt(time);
        }

        private void Restart(FlightState next)
        {
            Path = FlightSimulator.Simulate(next, _gravity, _physics, _wind);
            Peak = Math.Max(_reached, Path.Peak);
        }
    }
}
