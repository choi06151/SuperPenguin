using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 비행 경로 하나를 화면에 재생하는 필름. 비행 시간과 화면 시간, m와 유닛을 잇는다.
    /// 날갯짓하면 그 순간부터의 경로가 새로 계산되므로, 지금 자리를 새 출발점으로 삼아 이어서 재생한다.
    /// 좌표는 카메라가 제자리일 때의 것이다.
    /// </summary>
    internal sealed class FlightReplay
    {
        private readonly FlightPacing _pacing;
        private readonly float _vigor;
        private readonly float _groundY;
        private readonly float _seconds; // 처음 정한 재생 시간
        private readonly float _kick;
        private FlightTrajectory _path;
        private Vector2 _origin; // 지금 경로가 시작된 화면 자리
        private double _time;
        private double _step;
        private double _scale; // 앞으로 1m가 화면 몇 유닛인가
        private double _rise; // 위로 1m가 화면 몇 유닛인가
        private float _pace; // 화면에서 이 속력으로 움직이면 제시간에 도착한다

        public FlightReplay(FlightPacing pacing, LaunchRun run, FlightTrajectory path, Vector2 start, float groundY)
        {
            _pacing = pacing;
            _path = path;
            _groundY = groundY;
            _origin = start;
            Position = start;
            _vigor = pacing.Vigor(run);
            var range = Math.Max(0.1, path.Range);
            _seconds = pacing.Seconds(path, _vigor);
            Left = _seconds;
            Rate = Math.Max(0.01, path.EndTime) / _seconds;
            Cruise = pacing.Cruise(range) * _vigor;
            _scale = Cruise * _seconds / range;
            _rise = pacing.Rise(_scale, path.Peak, Cruise * _seconds, _vigor);
            _pace = ScreenLength() / _seconds;
            _kick = pacing.LaunchKick(run, _pace);
        }

        /// <summary>지금 비행 시각.</summary>
        public double Time => _time;

        /// <summary>경로의 끝(땅)에 닿았는가.</summary>
        public bool IsOver => _time >= _path.EndTime;

        /// <summary>화면 1초에 흐르는 비행 시간.</summary>
        public double Rate { get; private set; }

        /// <summary>지금까지 보여 준 시간과 땅에 닿기까지 남은 시간(화면 초).</summary>
        public float Played { get; private set; }
        public float Left { get; private set; }

        /// <summary>이 비행의 화면 속력(유닛/초). 속도 단계를 정한다.</summary>
        public float Cruise { get; private set; }

        /// <summary>펭귄의 자리.</summary>
        public Vector2 Position { get; private set; }

        /// <summary>Step으로 옮긴 만큼.</summary>
        public Vector2 Moved { get; private set; }

        /// <summary>지금 비행 상태(m, m/s).</summary>
        public FlightState Now { get; private set; }

        /// <summary>발사 직후의 카메라 움직임이 얼마나 끝났는가(0~1).</summary>
        public float Launched => Mathf.Clamp01(Played * _vigor / (_seconds * 0.15f));

        /// <summary>땅에 꽂히는 x.</summary>
        public float LandingX => _origin.x + (float)(_scale * (_path.Range - _path.Start.X));

        /// <summary>경로의 끝에 정확히 세운다.</summary>
        public void StopAtEnd() => _time = _path.EndTime;

        /// <summary>땅에 닿는 자리로 옮긴다.</summary>
        public void TouchGround() => Position = new Vector2(LandingX, _groundY);

        /// <summary>지금 자리에서 새 경로로 갈아탄다. hold는 새로 난 길을 적어도 보여 줄 시간(초).</summary>
        public void Switch(FlightTrajectory path, float hold)
        {
            _path = path;
            _origin = Position;
            hold = _pacing.Allow(hold, Played);
            var remaining = path.EndTime - _time;
            Rate = Math.Max(Rate, remaining / Math.Max(hold, Left));
            Left = (float)Math.Max(0.05, remaining / Rate);
            Cruise = Mathf.Max(Cruise, _pacing.Cruise(path.Range) * _vigor);
            var run = Cruise * Left;
            _scale = run / Math.Max(0.1, path.Range - path.Start.X);
            _rise = _pacing.Rise(_scale, path.Peak, run, _vigor);
            _pace = ScreenLength() / Left;
        }

        /// <summary>지금 시각의 자리로 옮긴다.</summary>
        public void Step(float deltaTime)
        {
            Now = _path.StateAt(_time);
            var start = _path.Start;
            // 축소해서 그리면 높이도 줄어 땅과 어긋나므로, 그 차이를 땅에 닿을 때까지 고르게 메운다.
            var progress = (float)((_time - start.Time) / Math.Max(1e-9, _path.EndTime - start.Time));
            var gap = (float)(_rise * start.Y) - (_origin.y - _groundY);
            var previous = Position;
            Position = _origin + new Vector2(
                (float)(_scale * (Now.X - start.X)), (float)(_rise * (Now.Y - start.Y)) + gap * progress);
            Moved = Position - previous;
            Played += deltaTime;
        }

        /// <summary>다음 프레임까지 흐를 비행 시간을 정한다. haste는 순풍이 빠르게 하는 배율, speed는 화면에서 얼마나 빠른가(0~1).</summary>
        public void Wind(float deltaTime, float haste, float speed)
        {
            var pace = _pace * haste * _pacing.Burst(_kick, Played) * _pacing.Brake(speed, Left);
            Left = Mathf.Max(0, Left - deltaTime * pace / _pace);
            var flow = Length(_scale * Now.VelocityX, _rise * Now.VelocityY); // 비행 시간 1초에 화면에서 가는 길이. 비행이 길수록 0에 가깝다
            _step = Math.Min(pace / Math.Max(double.Epsilon, flow), Rate * _pacing.MaxHaste) * deltaTime;
        }

        /// <summary>Wind로 정한 만큼 비행 시간을 흘린다.</summary>
        public void Next() => _time += _step;

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);

        /// <summary>경로를 화면에 그렸을 때의 길이(유닛).</summary>
        private float ScreenLength()
        {
            const int Samples = 40;
            var length = 0f;
            var from = _path.Start;
            for (var i = 1; i <= Samples; i++)
            {
                var to = _path.StateAt(_path.Start.Time + (_path.EndTime - _path.Start.Time) * i / Samples);
                length += (float)Length(_scale * (to.X - from.X), _rise * (to.Y - from.Y));
                from = to;
            }

            return Mathf.Max(0.1f, length);
        }
    }
}
