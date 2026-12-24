using System;
using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 길의 점마다의 속력과, 길을 타는 동안 얻는 것. 슬라이드에서는 내려온 만큼 에너지 보존으로 빨라지고 올라가면 느려지며, 마찰은 에너지를 깎는다.
    /// 점프대에서는 높이와 가파르기가 속력에 곱해진다(RampRide).
    /// 파츠는 지나가는 자리에서 작동하므로 붙인 순서와 자리에 따라 결과가 달라진다.
    /// </summary>
    [Serializable]
    public sealed class LaunchRun
    {
        [Tooltip("슬라이드 중력 가속도 (유닛/초²)")]
        [SerializeField] private float _gravity = 9.8f;
        [Tooltip("슬라이드 마찰 (0~1). 클수록 느리다")]
        [Range(0, 0.9f)] [SerializeField] private float _friction = 0.2f;
        [Tooltip("오르막에서 이 속력 밑으로는 떨어지지 않고 기어 올라간다")]
        [SerializeField] private float _minSpeed = 0.5f;
        [Tooltip("끊어진 다리를 건너는 동안 이보다 많이 가라앉으면 못 건넌다(유닛)")]
        [SerializeField] private float _gapDrop = 0.35f;
        [Tooltip("점프대 끝이 이 각도(도) 이상 위를 향해야 스프링이 다 듣는다. 평평하거나 아래를 향하면 듣지 않는다")]
        [SerializeField] private float _springAngle = 30f;
        [Tooltip("화면에서 슬라이드를 타는 속력은 이 값까지는 그대로, 넘으면 로그로 눌러 보여 준다. 실제 속력은 몇만 m/s까지 커져서 그대로는 안 보인다")]
        [SerializeField] private float _visualKnee = 7f;
        [SerializeField] private float _visualLog = 3.4f;
        [Tooltip("점프대를 타는 빠르기")]
        [SerializeField] private RampRide _ride = new RampRide();

        private readonly List<double> _speeds = new List<double>();
        private readonly List<double> _bounces = new List<double>();
        private double _lift; // 스프링이 위로 더하는 속력의 비율
        private double _float; // 풍선이 덜어 주는 중력

        /// <summary>점프대를 타는 속력.</summary>
        public RampRide Ride => _ride;

        /// <summary>무사히 돈 루프 수와, 특별한 조각들이 기본 돈에 더하는 비율.</summary>
        public int Loops { get; private set; }
        public double LoopGain { get; private set; }

        /// <summary>속력이 모자라 떨어진 조각. 끝까지 갔으면 null.</summary>
        public PieceKind? FellFrom { get; private set; }

        /// <summary>회전 문이 준 초당 바퀴 수.</summary>
        public double SpinRate { get; private set; }

        /// <summary>자석이 하늘의 좋은 것을 끄는 세기.</summary>
        public double Magnet { get; private set; }

        /// <summary>달고 나는 풍선의 수.</summary>
        public int Balloons { get; private set; }

        /// <summary>길의 점마다 속력을 구한다. 중간에 떨어지면 길을 그 자리에서 자른다.</summary>
        public void Build(LaunchTrack track, RampView ramp, IReadOnlyList<RampStep> steps, ILaunchStats stats)
        {
            var points = track.Points;
            _ride.Build(ramp, points[track.SlideEnd], stats);
            Clear();
            var energy = Squared(stats.PushSpeed);
            var lift = 1.0;
            var nextPass = 0;
            var nextPiece = 0;
            for (var i = 0; i < points.Count; i++)
            {
                var point = track.RampPoint(i);
                if (i > 0)
                {
                    energy = Move(energy, points[i - 1].y - points[i].y, point, ramp, stats);
                }

                while (nextPass < track.Passes.Count && track.Passes[nextPass].Index == i)
                {
                    energy = Math.Max(energy, Squared(_minSpeed));
                    Take(track.Passes[nextPass++], ref energy, ref lift);
                }

                _speeds.Add(Math.Max(_minSpeed, Math.Sqrt(Math.Max(0, energy))));
                FellFrom = FallsFrom(points, i, point, ramp.Spans, energy);
                if (FellFrom != null)
                {
                    track.CutAfter(i);
                    break;
                }

                for (; nextPiece < steps.Count && ramp.PieceEnd(nextPiece) == point; nextPiece++)
                {
                    var step = steps[nextPiece];
                    LoopGain += step.MoneyGain;
                    Loops += step.Loops;
                    energy *= Math.Pow(1 - stats.LoopLoss, step.Loops);
                }
            }

            _lift = lift - 1;
            _ride.Pace(_speeds, points, track.SlideEnd, VisualSpeed(Shown(_speeds[Math.Min(track.SlideEnd, _speeds.Count - 1)])));
        }

        /// <summary>길 끝에서 날아오른다. 루프나 끊어진 다리에서 떨어지면 그 자리에서 힘없이 떨어진다. exitAngle은 도, height는 땅에서의 높이.</summary>
        public Flight CreateFlight(float exitAngle, double height, IStageStats stats)
        {
            var angle = FellFrom != null ? 0 : exitAngle * Mathf.Deg2Rad;
            var speed = FellFrom != null ? _minSpeed : _speeds[_speeds.Count - 1] * stats.LaunchMultiplier;
            var lift = FellFrom != null ? 0 : speed * _lift * Mathf.Clamp01(exitAngle / _springAngle); // 끝이 위를 향한 만큼만 뛰어오른다
            var launch = new FlightState(0, 0, height, speed * Math.Cos(angle), speed * Math.Sin(angle) + lift);
            return new Flight(launch, _gravity, stats.Physics.Lighter(_float), _bounces);
        }

        /// <summary>슬라이드의 index번째 점에서 다음 점으로 ratio(0~1)만큼 갔을 때 화면에 보이는 속력(유닛/초).</summary>
        public float SlideScreenSpeed(int index, float ratio) =>
            VisualSpeed(Mathf.Lerp(Shown(_speeds[index]), Shown(_speeds[index + 1]), ratio));

        /// <summary>끝없이 커지는 속력을 연출에 쓸 때는 float이 담을 수 있는 데까지만 본다.</summary>
        public static float Shown(double speed) => (float)Math.Min(speed, 1e30);

        private static double Squared(double value) => value * value;

        private void Clear()
        {
            _speeds.Clear();
            _bounces.Clear();
            SpinRate = 0;
            Magnet = 0;
            _float = 0;
            Balloons = 0;
            Loops = 0;
            LoopGain = 0;
            FellFrom = null;
        }

        /// <summary>앞 점에서 drop유닛 내려온 뒤의 에너지. point는 점프대에서의 점 번호이고 슬라이드 위면 음수다.</summary>
        private double Move(double energy, float drop, int point, RampView ramp, ILaunchStats stats)
        {
            if (point < 0)
            {
                return energy + 2 * _gravity * (1 - _friction) * stats.SlidePull * drop; // 슬라이드 높이기는 슬라이드에서만 듣는다
            }

            if (ramp.IsLoop(point))
            {
                energy += 2 * _gravity * (1 - _friction) * (double)drop;
                return energy * Squared(_ride.Gain(point)); // 회오리는 돌면서 내려간다
            }

            return Math.Max(energy, Squared(_minSpeed)) * _ride.Gain(point) * _ride.Gain(point);
        }

        /// <summary>파츠를 지나가며 얻는다.</summary>
        private void Take(PartPass pass, ref double energy, ref double lift)
        {
            switch (pass.Kind)
            {
                case PartKind.Speed:
                case PartKind.Tunnel:
                case PartKind.Cannon:
                    energy *= Squared(1 + pass.Effect);
                    break;
                case PartKind.Spring:
                    lift *= 1 + pass.Effect;
                    break;
                case PartKind.Spin:
                    SpinRate += pass.Effect * Math.Sqrt(energy);
                    break;
                case PartKind.Magnet:
                    Magnet += pass.Effect;
                    break;
                case PartKind.Balloon:
                    _float += pass.Effect;
                    Balloons += pass.View.Level;
                    break;
                case PartKind.Cloud:
                    _bounces.Add(pass.Effect);
                    break;
            }
        }

        /// <summary>
        /// 루프를 도는 동안 원심력이 중력을 못 이기면 길에서 떨어진다: v² + g × r × (원 안쪽 방향의 위쪽 성분) 이 0보다 작을 때.
        /// 꼭대기에서는 v²이 g × r보다 커야 한다.
        /// 끊어진 다리는 건너는 동안(너비 ÷ 속력) 가라앉는 깊이 g × t² ÷ 2가 _gapDrop보다 크면 떨어진다.
        /// </summary>
        private PieceKind? FallsFrom(IReadOnlyList<Vector3> points, int index, int point, IReadOnlyList<RampSpan> spans, double energy)
        {
            foreach (var span in spans)
            {
                if (point <= span.Start || point > span.End)
                {
                    continue;
                }

                if (span.Kind == PieceKind.Gap && point == span.Middle
                    && _gravity * span.Size * span.Size > 2 * _gapDrop * Math.Max(energy, Squared(_minSpeed)))
                {
                    return PieceKind.Gap;
                }

                if (!span.IsLoop)
                {
                    continue;
                }

                var direction = (points[index] - points[index - 1]).normalized;
                if (energy < Squared(_minSpeed) || energy + _gravity * span.Size * direction.x < 0)
                {
                    return span.Kind;
                }
            }

            return null;
        }

        /// <summary>실제 속력(m/s)을 화면에서 보이는 속력으로. 낮은 속력은 그대로, 높은 속력은 로그로 눌러 슬라이드가 순식간에 끝나지 않게 한다.</summary>
        private float VisualSpeed(float speed) =>
            speed <= _visualKnee ? speed : _visualKnee + _visualLog * Mathf.Log(1 + (speed - _visualKnee) / _visualKnee);
    }
}
