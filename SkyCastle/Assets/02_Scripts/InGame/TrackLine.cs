using System.Collections.Generic;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>펭귄이 지나는 길을 이은 선. 처음부터 잰 거리로 위치를 찾는다.</summary>
    public sealed class TrackLine
    {
        private const float Sample = 0.15f; // 방향을 잴 때 앞뒤로 보는 거리

        private readonly List<Vector2> _points = new List<Vector2>();
        private readonly List<float> _distances = new List<float>();

        public float Length => _distances.Count > 0 ? _distances[_distances.Count - 1] : 0;

        public void Clear()
        {
            _points.Clear();
            _distances.Clear();
        }

        public void Add(Vector2 point)
        {
            if (_points.Count == 0)
            {
                _points.Add(point);
                _distances.Add(0);
                return;
            }

            var step = Vector2.Distance(_points[_points.Count - 1], point);
            if (step < 1e-4f)
            {
                return; // 겹친 점은 방향을 알 수 없어 뺀다
            }

            _distances.Add(Length + step);
            _points.Add(point);
        }

        /// <summary>distance만큼 간 곳에서 나아가는 방향.</summary>
        public Vector2 DirectionAt(float distance) => (At(distance + Sample) - At(distance - Sample)).normalized;

        /// <summary>distance만큼 간 곳. 양 끝을 넘으면 끝 방향으로 곧게 더 간다.</summary>
        public Vector2 At(float distance)
        {
            var i = 1;
            while (i < _points.Count - 1 && _distances[i] < distance)
            {
                i++;
            }

            var t = (distance - _distances[i - 1]) / (_distances[i] - _distances[i - 1]);
            return Vector2.LerpUnclamped(_points[i - 1], _points[i], t);
        }
    }
}
