using System.Collections.Generic;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>길을 따라 미끄러지는 자리. 점 사이를 간 거리만큼 나아간다.</summary>
    internal sealed class TrackCursor
    {
        private readonly IReadOnlyList<Vector3> _points;
        private float _along; // 지금 구간 안에서 간 거리

        public TrackCursor(IReadOnlyList<Vector3> points) => _points = points;

        /// <summary>방금 지난 점의 번호.</summary>
        public int Index { get; private set; }

        public bool IsAtEnd => Index >= _points.Count - 1;

        /// <summary>지금 구간의 처음부터 끝까지.</summary>
        public Vector3 Direction => _points[Index + 1] - _points[Index];

        /// <summary>지금 구간의 어디쯤인가(0~1).</summary>
        public float Ratio => Length > 0 ? _along / Length : 0;

        public Vector3 Position => Vector3.Lerp(_points[Index], _points[Index + 1], Ratio);

        private float Length => Vector3.Distance(_points[Index], _points[Index + 1]);

        public void Advance(float distance)
        {
            _along += distance;
            while (!IsAtEnd && _along >= Length)
            {
                _along -= Length;
                Index++;
            }
        }
    }
}
