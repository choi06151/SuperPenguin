using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 점프대 조각들을 이은 부드러운 곡선. 슬라이드 끝 방향에서 시작해 꺾이는 곳만 둥글게 깎는다.
    /// 마지막 조각의 끝점과 방향은 조각 그대로라 발사 각도와 높이는 바뀌지 않는다.
    /// 길은 바닥(Floor)보다 내려가지 않는다. 바닥에 닿는 내리막은 거기서 짧게 끝나고, 바닥에서 또 내려가려 하면 평평해진다.
    /// 특별한 조각은 가운데에 구간을 끼운 것이다. 루프는 원, 회오리는 내려가며 도는 원, 끊어진 다리는 띠를 그리지 않는 곧은 길, 골짜기는 아래로 볼록한 호, 낙타등은 물결이다.
    /// </summary>
    public sealed class RampCurve
    {
        private const int BendSteps = 16;
        private const int LoopSteps = 60;
        private const int StraightSteps = 8;
        private const int BowlSteps = 24;
        private const int Humps = 2;
        private const int HumpSteps = 12;
        private const float BowlTurn = 2f; // 바닥이 가까울 때 비탈을 이만큼(도)씩 눕혀 본다
        private const float BendRatio = 0.45f; // 짧은 조각은 꺾임을 둥글리는 데 길이의 이 비율까지만 쓴다(양쪽 각각)
        private const float StraightStep = 0.25f; // 곧은 길에 점을 찍는 간격(유닛). 속력이 매끄럽게 바뀌게 한다
        private const float FullTurn = 360f;
        private const float LoopBlend = 70f; // 루프에 들어가고 나올 때 띠 두께 방향이 바뀌는 각도 구간
        private const float ThinRatio = 0.62f; // 루프와 가파른 곳은 안쪽이 접히지 않게 띠를 얇게 한다
        private const float ShortestRatio = 0.4f; // 바닥에 닿아 잘린 조각도 이만큼은 간다
        private const float GapSlope = 0.57f; // 끊어진 다리는 이보다(기울기) 가파르게 이어지지 않는다

        private readonly RampShape _shape;
        private readonly List<Vector2> _points = new List<Vector2>();
        private readonly List<Vector2> _ups = new List<Vector2>();
        private readonly List<int> _middles = new List<int>();
        private readonly List<int> _starts = new List<int>();
        private readonly List<Vector2> _joints = new List<Vector2>();
        private readonly List<int> _ends = new List<int>();
        private readonly List<RampSpan> _spans = new List<RampSpan>();
        private int _gaps;

        public RampCurve(RampShape shape) => _shape = shape;

        public IReadOnlyList<Vector2> Points => _points;

        /// <summary>점마다 띠의 위쪽 방향. 길이가 1보다 작으면 띠가 그만큼 얇다.</summary>
        public IReadOnlyList<Vector2> Ups => _ups;

        /// <summary>조각마다 가운데쯤 되는 점의 번호. 경사가 아니면 파츠를 붙일 수 없어 -1이다.</summary>
        public IReadOnlyList<int> Middles => _middles;

        /// <summary>조각마다 그 조각의 장점이 다 붙는 점(특별한 조각이면 그 구간이 끝나는 점)의 번호.</summary>
        public IReadOnlyList<int> Ends => _ends;

        /// <summary>조각마다 그 조각으로 꺾여 들어가기 시작하는 점의 번호.</summary>
        public IReadOnlyList<int> Starts => _starts;

        /// <summary>조각이 만나는 자리들. i번째 조각은 i번째에서 i+1번째까지다.</summary>
        public IReadOnlyList<Vector2> Joints => _joints;

        /// <summary>길이 이보다 내려가지 않는다.</summary>
        public float Floor { get; set; }

        /// <summary>특별한 조각이 차지하는 구간들. 지나는 순서다.</summary>
        public IReadOnlyList<RampSpan> Spans => _spans;

        /// <summary>index번째 점에서 다음 점까지 띠가 끊겨 있는가.</summary>
        public bool IsBroken(int index)
        {
            foreach (var span in _spans)
            {
                if (span.Kind == PieceKind.Gap && index >= span.Start && index < span.End)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>index번째 점이 루프를 도는 중인가.</summary>
        public bool IsLoop(int index)
        {
            foreach (var span in _spans)
            {
                if (span.IsLoop && index > span.Start && index <= span.End)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>루프를 도는 중인 index번째 점이 앞 점보다 실제로 내려간 높이. 오르내림은 빼고 회오리가 내려간 것만 고르게 나눈다.</summary>
        public float SinkAt(int index)
        {
            foreach (var span in _spans)
            {
                if (span.IsLoop && index > span.Start && index <= span.End)
                {
                    return span.Sink / (span.End - span.Start);
                }
            }

            return 0;
        }

        /// <summary>조각이 없으면 점도 없다. 첫 점은 start다.</summary>
        public void Build(Vector2 start, Vector2 startDirection, IReadOnlyList<RampStep> steps)
        {
            _points.Clear();
            _ups.Clear();
            _middles.Clear();
            _starts.Clear();
            _joints.Clear();
            _ends.Clear();
            _spans.Clear();
            _gaps = 0;
            if (steps.Count == 0)
            {
                return;
            }

            Add(start);
            _joints.Add(start);
            var joint = start;
            var before = startDirection;
            var beforeLength = _shape.PieceLength;
            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                var gap = step.Kind == PieceKind.Gap ? _shape.GapLength * ++_gaps : 0;
                var direction = Aim(step, before, joint, gap, out var length);
                var leave = step.Kind == PieceKind.Bowl ? Direction(_shape.BowlExitAngle) : direction; // 골짜기만 나가는 방향이 다르다
                float along; // 가운데까지의 길이
                if (i == 0)
                {
                    // 슬라이드 끝 방향으로 나가서 첫 조각 방향으로 휘어든다. 슬라이드 쪽은 이미 그려진 그림이라 못 깎는다.
                    _starts.Add(0);
                    along = length - Bend(length);
                    AddBezier(start, start + startDirection * (along * 0.2f), start + direction * (along * 0.65f), start + direction * along);
                }
                else
                {
                    var bend = Bend(Mathf.Min(beforeLength, length));
                    var from = joint - before * bend;
                    var to = joint + direction * bend;
                    AddLine(from);
                    _starts.Add(_points.Count - 1 + BendSteps / 2);
                    AddBezier(from, Vector2.Lerp(from, joint, 0.6f), Vector2.Lerp(to, joint, 0.6f), to);
                    along = length * 0.5f;
                    AddLine(joint + direction * along);
                }

                var shift = AddMiddle(step, direction, gap);
                joint += direction * along + shift + leave * (length - along);
                _joints.Add(joint);
                before = leave;
                beforeLength = length;
            }

            AddLine(joint);
            TiltUps();
        }

        /// <summary>조각에 들어서는 방향과 길이. 경사는 제 각도로, 끊어진 다리는 들어온 방향으로, 골짜기는 내려가는 비탈로, 나머지는 평평하게 들어선다.</summary>
        private Vector2 Aim(RampStep step, Vector2 before, Vector2 joint, float gap, out float length)
        {
            if (step.Kind == PieceKind.Bowl)
            {
                length = _shape.BowlLength;
                return Direction(-BowlEntry(joint.y - Floor));
            }

            length = step.Kind == PieceKind.Slope ? _shape.PieceLength * step.Stretch
                : step.Kind == PieceKind.BigLoop ? _shape.BigLoopLength : _shape.SpecialLength;
            var direction = Vector2.right;
            if (step.Kind == PieceKind.Slope)
            {
                direction = Direction(step.Angle);
            }
            else if (step.Kind == PieceKind.Gap)
            {
                direction = new Vector2(1, Mathf.Clamp(before.y / Mathf.Max(0.01f, before.x), -GapSlope, GapSlope)).normalized;
            }

            var room = joint.y - Floor;
            if (direction.y >= 0 || room >= -direction.y * (length + gap))
            {
                return direction;
            }

            var shortest = length * ShortestRatio;
            var reach = room / -direction.y; // 바닥에 닿을 때까지의 길이
            if (gap > 0 || reach < shortest)
            {
                // 바닥이 코앞이면 남은 만큼만 비스듬히 내려간다
                return new Vector2(length + gap, -Mathf.Max(0, room)).normalized;
            }

            length = reach;
            return direction;
        }

        private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

        /// <summary>바닥까지 room만큼 남았을 때 골짜기로 내려가는 비탈각. 바닥에 닿지 않을 만큼 눕힌다.</summary>
        private float BowlEntry(float room)
        {
            for (var angle = _shape.BowlAngle; angle > 0; angle -= BowlTurn)
            {
                var depth = -Direction(-angle).y * _shape.BowlLength + _shape.BowlRadius * (1 - Direction(angle).x);
                if (depth <= room)
                {
                    return angle;
                }
            }

            return 0;
        }

        /// <summary>조각 가운데를 표시한다. 특별한 조각이면 그 구간을 끼우고, 그 때문에 밀린 거리를 돌려준다.</summary>
        private Vector2 AddMiddle(RampStep step, Vector2 direction, float gap)
        {
            if (step.Kind == PieceKind.Slope)
            {
                _middles.Add(_points.Count - 1);
                _ends.Add(_points.Count - 1);
                return Vector2.zero;
            }

            _middles.Add(-1);
            var start = _points.Count - 1;
            var bottom = _points[start];
            switch (step.Kind)
            {
                case PieceKind.Gap:
                    for (var i = 1; i <= StraightSteps; i++)
                    {
                        Add(bottom + direction * (gap * i / StraightSteps));
                    }

                    _spans.Add(new RampSpan(step.Kind, start, _points.Count - 1, gap));
                    break;
                case PieceKind.Bowl:
                    AddBowl(bottom, direction);
                    break;
                case PieceKind.Hump:
                    AddHumps(bottom);
                    break;
                case PieceKind.BigLoop:
                    AddLoops(step, bottom, direction, _shape.BigLoopRadius, _shape.BigLoopDrift, 0);
                    break;
                case PieceKind.Twist:
                    AddLoops(step, bottom, direction, _shape.TwistRadius, _shape.TwistDrift, Mathf.Clamp(bottom.y - Floor, 0, _shape.TwistSink * step.Loops));
                    break;
                default:
                    AddLoops(step, bottom, direction, _shape.LoopRadius, _shape.LoopDrift, 0);
                    break;
            }

            _ends.Add(_points.Count - 1);
            return _points[_points.Count - 1] - bottom;
        }

        /// <summary>direction으로 내려가다가 둥글게 휘어 솟는 호.</summary>
        private void AddBowl(Vector2 from, Vector2 direction)
        {
            var enter = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var center = from + new Vector2(-direction.y, direction.x) * _shape.BowlRadius;
            for (var i = 1; i <= BowlSteps; i++)
            {
                var heading = Direction(Mathf.Lerp(enter, _shape.BowlExitAngle, (float)i / BowlSteps));
                Add(center + new Vector2(heading.y, -heading.x) * _shape.BowlRadius);
            }
        }

        /// <summary>봉우리들. 구간은 꼭대기에서 시작해 봉우리를 다 내려온 곳에서 끝난다.</summary>
        private void AddHumps(Vector2 from)
        {
            for (var hump = 0; hump < Humps; hump++)
            {
                var start = _points.Count - 1;
                for (var i = 1; i <= HumpSteps; i++)
                {
                    var t = (float)i / HumpSteps;
                    Add(from + new Vector2(_shape.HumpWidth * (hump + t), _shape.HumpHeight * (1 - Mathf.Cos(t * FullTurn * Mathf.Deg2Rad)) / 2));
                }

                _spans.Add(new RampSpan(PieceKind.Hump, start + HumpSteps / 2, _points.Count - 1, _shape.HumpWidth, last: hump == Humps - 1));
            }
        }

        /// <summary>앞으로 나가며 도는 원들. drift는 한 바퀴에 나가는 거리, sink는 다 도는 동안 내려가는 높이.</summary>
        private void AddLoops(RampStep step, Vector2 bottom, Vector2 direction, float radius, float drift, float sink)
        {
            var start = _points.Count - 1;
            var steps = LoopSteps * step.Loops;
            var whole = FullTurn * step.Loops;
            var normal = new Vector2(-direction.y, direction.x);
            for (var i = 1; i <= steps; i++)
            {
                var progress = (float)i / steps;
                var turned = progress * whole;
                var sin = Mathf.Sin(turned * Mathf.Deg2Rad);
                var cos = Mathf.Cos(turned * Mathf.Deg2Rad);
                var inward = cos * normal - sin * direction;
                var blend = Mathf.SmoothStep(0, 1, Mathf.Min(turned, whole - turned) / LoopBlend);
                var shift = direction * (drift * step.Loops * progress) + Vector2.down * (sink * Mathf.SmoothStep(0, 1, progress));
                _points.Add(bottom + radius * (normal - inward) + shift);
                _ups.Add(Vector2.Lerp(Vector2.up, inward * ThinRatio, blend));
            }

            _spans.Add(new RampSpan(step.Kind, start, _points.Count - 1, radius, sink));
        }

        /// <summary>루프가 아닌 곳의 띠를 가파른 만큼 눕힌다. 맨 앞은 슬라이드 그림과 이어지게 그대로 둔다.</summary>
        private void TiltUps()
        {
            for (var i = 1; i < _points.Count; i++)
            {
                if (!IsLoop(i))
                {
                    _ups[i] = TrackUp.At(_points[Mathf.Min(i + 1, _points.Count - 1)] - _points[i - 1], ThinRatio);
                }
            }
        }

        private float Bend(float length) => Mathf.Min(_shape.BendLength, BendRatio * length);

        /// <summary>마지막 점에서 to까지 곧게 잇는다.</summary>
        private void AddLine(Vector2 to)
        {
            var from = _points[_points.Count - 1];
            var count = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / StraightStep));
            for (var i = 1; i <= count; i++)
            {
                Add(Vector2.Lerp(from, to, (float)i / count));
            }
        }

        private void AddBezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            for (var i = 1; i <= BendSteps; i++)
            {
                var t = (float)i / BendSteps;
                var s = 1 - t;
                Add(s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d);
            }
        }

        private void Add(Vector2 point)
        {
            _points.Add(point);
            _ups.Add(Vector2.up);
        }
    }
}
