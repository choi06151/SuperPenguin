using System.Collections.Generic;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 점프대 조각들을 이은 부드러운 곡선. 슬라이드 끝 방향에서 시작해 꺾이는 곳만 둥글게 깎는다.
    /// 마지막 조각의 끝점과 방향은 조각 그대로라 발사 각도와 높이는 바뀌지 않는다.
    /// 360도 루프는 앞 조각 방향으로 곧게 가는 조각의 가운데에 원을 끼운 것이다.
    /// </summary>
    public sealed class RampCurve
    {
        private const int BendSteps = 16;
        private const int LoopSteps = 60;
        private const float BendRatio = 0.45f; // 조각 길이 중 꺾임을 둥글리는 데 쓰는 비율(양쪽 각각)
        private const float FullTurn = 360f;
        private const float LoopBlend = 70f; // 루프에 들어가고 나올 때 띠 두께 방향이 바뀌는 각도 구간
        private const float LoopThickness = 0.62f; // 루프는 안쪽이 답답하지 않게 띠를 얇게 한다

        private readonly float _loopRadius;
        private readonly float _loopDrift;
        private readonly List<Vector2> _points = new List<Vector2>();
        private readonly List<Vector2> _ups = new List<Vector2>();
        private readonly List<int> _middles = new List<int>();
        private readonly List<int> _ends = new List<int>();
        private readonly List<RampLoop> _loops = new List<RampLoop>();

        /// <summary>loopDrift: 루프를 도는 동안 앞으로 나가는 거리. 들어가는 길과 나오는 길이 겹치지 않게 한다.</summary>
        public RampCurve(float loopRadius, float loopDrift)
        {
            _loopRadius = loopRadius;
            _loopDrift = loopDrift;
        }

        public IReadOnlyList<Vector2> Points => _points;

        /// <summary>점마다 띠의 위쪽 방향. 길이가 1보다 작으면 띠가 그만큼 얇다.</summary>
        public IReadOnlyList<Vector2> Ups => _ups;

        /// <summary>조각마다 가운데쯤 되는 점의 번호. 루프는 파츠를 붙일 수 없어 -1이다.</summary>
        public IReadOnlyList<int> Middles => _middles;

        /// <summary>조각마다 그 조각의 장점이 다 붙는 점(루프면 다 돈 점)의 번호.</summary>
        public IReadOnlyList<int> Ends => _ends;

        public IReadOnlyList<RampLoop> Loops => _loops;

        /// <summary>마지막 조각이 시작되는 점의 번호. 미리보기는 여기서부터 그린다.</summary>
        public int LastPieceStart { get; private set; }

        /// <summary>조각이 없으면 점도 없다. 첫 점은 start다.</summary>
        public void Build(Vector2 start, Vector2 startDirection, IReadOnlyList<float> angles, float length)
        {
            _points.Clear();
            _ups.Clear();
            _middles.Clear();
            _ends.Clear();
            _loops.Clear();
            LastPieceStart = 0;
            if (angles.Count == 0)
            {
                return;
            }

            Add(start);
            var bend = length * BendRatio;
            var direction = DirectionOf(angles[0], startDirection);
            // 슬라이드 끝 방향으로 나가서 첫 조각 방향으로 휘어든다.
            // 슬라이드 쪽은 이미 그려진 그림이라 못 깎으므로, 다음 꺾임이 시작되는 곳까지 길게 써서 완만하게 한다.
            var first = length - bend;
            AddBezier(start, start + startDirection * (first * 0.2f), start + direction * (first * 0.65f), start + direction * first);
            var joint = start + AddMiddle(angles[0], direction);
            for (var i = 0; i < angles.Count - 1; i++)
            {
                joint += direction * length;
                var next = DirectionOf(angles[i + 1], direction);
                var from = joint - direction * bend;
                var to = joint + next * bend;
                Add(from);
                LastPieceStart = _points.Count - 1 + BendSteps / 2;
                AddBezier(from, Vector2.Lerp(from, joint, 0.6f), Vector2.Lerp(to, joint, 0.6f), to);
                direction = next;
                Add(joint + direction * (length * 0.5f));
                joint += AddMiddle(angles[i + 1], direction);
            }

            Add(joint + direction * length);
        }

        /// <summary>조각 가운데를 표시한다. 루프면 마지막 점에서 원을 그리고, 그 때문에 앞으로 밀린 거리를 돌려준다.</summary>
        private Vector2 AddMiddle(float angle, Vector2 direction)
        {
            if (angle < FullTurn)
            {
                _middles.Add(_points.Count - 1);
                _ends.Add(_points.Count - 1);
                return Vector2.zero;
            }

            _middles.Add(-1);
            var start = _points.Count - 1;
            var bottom = _points[start];
            var normal = new Vector2(-direction.y, direction.x);
            var shift = direction * _loopDrift;
            for (var i = 1; i <= LoopSteps; i++)
            {
                var progress = (float)i / LoopSteps;
                var turned = progress * FullTurn;
                var sin = Mathf.Sin(turned * Mathf.Deg2Rad);
                var cos = Mathf.Cos(turned * Mathf.Deg2Rad);
                var inward = cos * normal - sin * direction;
                var blend = Mathf.SmoothStep(0, 1, Mathf.Min(turned, FullTurn - turned) / LoopBlend);
                _points.Add(bottom + _loopRadius * (normal - inward) + shift * progress);
                _ups.Add(Vector2.Lerp(Vector2.up, inward * LoopThickness, blend));
            }

            _loops.Add(new RampLoop(start, _points.Count - 1, _loopRadius));
            _ends.Add(_points.Count - 1);
            return shift;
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

        /// <summary>루프는 들어온 방향 그대로 나간다.</summary>
        private static Vector2 DirectionOf(float angle, Vector2 previous) =>
            angle >= FullTurn ? previous : new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
    }
}
